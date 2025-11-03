using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Threading.Tasks;
using Assignment_3.Models;
using System.Data.Entity;
using System.IO;

namespace Assignment_3.Controllers
{
    public class ReportsController : Controller
    {
        private BikeStoresEntities db = new BikeStoresEntities();

        // GET: Reports
        public async Task<ActionResult> Index()
        {
            // total sales
            var storeSales = await db.order_items
                .GroupBy(o => o.orders.stores.store_name)
                .Select(g => new
                {
                    Store = g.Key,
                    TotalSales = g.Sum(i => i.quantity * i.list_price)
                })
                .ToListAsync();

            ViewBag.StoreNames = storeSales.Select(s => s.Store).ToArray();
            ViewBag.SalesTotals = storeSales.Select(s => s.TotalSales).ToArray();

            // error check
            if (!storeSales.Any())
            {
                ViewBag.TopStore = "No Data";
                ViewBag.TopStoreDates = new string[] { };
                ViewBag.TopStoreSales = new decimal[] { };
                ViewBag.TopProductNames = new string[] { };
                ViewBag.TopProductSales = new int[] { };
                ViewBag.Files = new List<ReportFileViewModel>();
                return View();
            }

            // top 5
            var topProducts = await db.order_items
                .GroupBy(o => o.products.product_name)
                .Select(g => new
                {
                    Product = g.Key,
                    TotalSold = g.Sum(i => i.quantity)
                })
                .OrderByDescending(g => g.TotalSold)
                .Take(5)
                .ToListAsync();

            ViewBag.TopProductNames = topProducts.Select(p => p.Product).ToArray();
            ViewBag.TopProductSales = topProducts.Select(p => p.TotalSold).ToArray();

            // top store
            var topStore = storeSales.OrderByDescending(s => s.TotalSales).First();
            ViewBag.TopStore = topStore.Store;

            var salesTrend = await db.order_items
                .Where(o => o.orders.stores.store_name == topStore.Store)
                .GroupBy(o => o.orders.order_date)
                .Select(g => new
                {
                    Date = g.Key,
                    Total = g.Sum(i => i.quantity * i.list_price)
                })
                .OrderBy(g => g.Date)
                .ToListAsync();

            // cumulative sales
            var cumulative = new List<decimal>();
            decimal total = 0;
            foreach (var s in salesTrend)
            {
                total += s.Total;
                cumulative.Add(total);
            }

            ViewBag.TopStoreDates = salesTrend.Select(s => s.Date.ToString("yyyy-MM-dd")).ToArray();
            ViewBag.TopStoreSales = cumulative.ToArray();

            // load files
            string path = Server.MapPath("~/App_Data/Reports/");
            var reportFiles = new List<ReportFileViewModel>();

            if (Directory.Exists(path))
            {
                var files = Directory.GetFiles(path);
                foreach (var file in files)
                {
                    var info = new FileInfo(file);
                    reportFiles.Add(new ReportFileViewModel
                    {
                        FileName = info.Name,
                        DateCreated = info.CreationTime
                    });
                }
            }

            ViewBag.Files = reportFiles.OrderByDescending(f => f.DateCreated).ToList();

            return View();
        }

        // save
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ValidateInput(false)]
        public async Task<ActionResult> SaveReport(string fileName, string fileType, string description)
        {
            string path = Server.MapPath("~/App_Data/Reports/");
            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);

            string fullPath = Path.Combine(path, $"{fileName}.{fileType.ToLower()}");

            string reportContent = $"Report: Total Sales per Store\nGenerated: {DateTime.Now}\n\nDescription:\n{description}\n";

            using (var writer = new StreamWriter(fullPath, false))
            {
                await writer.WriteAsync(reportContent);
            }

            TempData["Message"] = "Report saved successfully!";
            return RedirectToAction("Index");
        }

        // download
        public FileResult Download(string fileName)
        {
            string path = Server.MapPath("~/App_Data/Reports/" + fileName);
            byte[] fileBytes = System.IO.File.ReadAllBytes(path);
            return File(fileBytes, System.Net.Mime.MediaTypeNames.Application.Octet, fileName);
        }

        // delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Delete(string fileName)
        {
            await Task.Run(() =>
            {
                string path = Server.MapPath("~/App_Data/Reports/" + fileName);
                if (System.IO.File.Exists(path))
                    System.IO.File.Delete(path);
            });

            TempData["Message"] = "File deleted successfully.";
            return RedirectToAction("Index");
        }

    }
}