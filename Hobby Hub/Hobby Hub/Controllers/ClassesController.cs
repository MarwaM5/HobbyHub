using Microsoft.AspNetCore.Mvc;

namespace Hobby_Hub.Controllers;

public class ClassesController : Controller
{
    [HttpGet("/pages/classes/classesBrowse/classesBrowse.html")]
    public IActionResult Browse() => View();

    [HttpGet("/pages/classes/classesDetails/classesDetails.html")]
    public IActionResult Details() => View();

    [HttpGet("/pages/classes/checkout/checkout.html")]
    public IActionResult Checkout() => View();

    [HttpGet("/pages/liveSession/liveSession.html")]
    public IActionResult LiveSession() => View();
}
