using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Data.Entity;
using System.Threading.Tasks;
using Assignment_3.Models;

namespace Assignment_3.Controllers
{
    public class HomeController : Controller
    {
        private readonly BikeStoresEntities db = new BikeStoresEntities();

        public async Task<ActionResult> Index(int? brandId, int? categoryId, int staffPage = 1, int customerPage = 1, int productPage = 1)
        {
            // dropdown
            var brandsList = await db.brands.ToListAsync();
            ViewBag.Brands = new SelectList(brandsList, "brand_id", "brand_name", brandId);

            // filter
            List<categories> categoriesList;
            if (brandId.HasValue)
            {
                categoriesList = await db.products
                    .Where(p => p.brand_id == brandId.Value)
                    .Select(p => p.categories)
                    .Distinct()
                    .ToListAsync();
            }
            else
            {
                categoriesList = await db.categories.ToListAsync();
            }
            ViewBag.Categories = new SelectList(categoriesList, "category_id", "category_name", categoryId);

            // products
            var productsQuery = db.products.Include("brands").Include("categories").AsQueryable();

            if (brandId.HasValue)
                productsQuery = productsQuery.Where(p => p.brand_id == brandId.Value);

            if (categoryId.HasValue)
                productsQuery = productsQuery.Where(p => p.category_id == categoryId.Value);

            // product pages
            int pageSize = 10;

            var products = await productsQuery
                .OrderBy(p => p.product_name)
                .Skip((productPage - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            int totalProducts = await productsQuery.CountAsync();
            ViewBag.ProductPage = productPage;
            ViewBag.ProductPages = (int)Math.Ceiling((double)totalProducts / pageSize);

            // staff pages
            var staffQuery = db.staffs.OrderBy(s => s.first_name);
            var staffs = await staffQuery.Skip((staffPage - 1) * pageSize).Take(pageSize).ToListAsync();
            int totalStaff = await staffQuery.CountAsync();
            ViewBag.StaffPage = staffPage;
            ViewBag.StaffPages = (int)Math.Ceiling((double)totalStaff / pageSize);

            // customer pages
            var customerQuery = db.customers.OrderBy(c => c.first_name);
            var customers = await customerQuery.Skip((customerPage - 1) * pageSize).Take(pageSize).ToListAsync();
            int totalCustomers = await customerQuery.CountAsync();
            ViewBag.CustomerPage = customerPage;
            ViewBag.CustomerPages = (int)Math.Ceiling((double)totalCustomers / pageSize);

            ViewBag.Staffs = staffs;
            ViewBag.Customers = customers;
            ViewBag.Products = products;

            return View();
        }
    }
}