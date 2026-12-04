using Microsoft.AspNetCore.Mvc;

namespace Hobby_Hub.Controllers;

public class DiscoveryController : Controller
{
    [HttpGet("/pages/hobbyDiscovery/discoveryFlow/discoveryFlow.html")]
    public IActionResult Flow() => View();

    [HttpGet("/pages/hobbyDiscovery/discoveryFlow/quiz/quiz.html")]
    public IActionResult Quiz() => View();
}
