using Hobby_Hub.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace Hobby_Hub.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return LocalRedirect("~/pages/home/home.html" + Request.QueryString);
        }

        public IActionResult Privacy()
        {
            return LocalRedirect("~/pages/privacy/privacy.html" + Request.QueryString);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = System.Diagnostics.Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
