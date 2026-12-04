using Microsoft.AspNetCore.Mvc;

namespace Hobby_Hub.Controllers;

public class JourneyController : Controller
{
    [HttpGet("/pages/journey/myJourney/myJourney.html")]
    public IActionResult Index() => View();

    [HttpGet("/pages/journey/journeyNewGoal/journeyNewGoal.html")]
    public IActionResult NewGoal() => View();

    [HttpGet("/pages/journey/journeyGoal/journeyGoal.html")]
    public IActionResult Goal() => View();

    [HttpGet("/pages/ai/aiGenerator/aiGenerator.html")]
    public IActionResult IdeaGenerator() => View();
}
