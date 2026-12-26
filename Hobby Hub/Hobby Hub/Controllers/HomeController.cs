using Hobby_Hub.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace Hobby_Hub.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return LocalRedirect("~/" + Request.QueryString);
        }

        public IActionResult Privacy()
        {
            return LocalRedirect("~/Privacy" + Request.QueryString);
        }

        // Program.cs shows this page when an address has no page.
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult PageNotFound()
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = System.Diagnostics.Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
