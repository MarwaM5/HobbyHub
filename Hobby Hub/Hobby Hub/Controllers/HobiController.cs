using Hobby_Hub.Services.Hobi;
using Hobby_Hub.ViewModels.Hobi;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Hobby_Hub.Controllers;

// The address of the chat window. Visitors may ask too, so there is no [Authorize]: HobiService reads the role from the login.
public class HobiController(HobiService hobi) : Controller
{
    [HttpPost("/hobi/messages")]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("Hobi")]
    [RequestSizeLimit(64_000)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Ask([FromBody] HobiQuestion? question, CancellationToken token)
    {
        var message = question?.Message?.Trim();
        var history = question?.History ?? [];
        if (message is not { Length: >= 1 and <= 500 } || question!.Language is not ("en" or "ar") || history.Count > 8 ||
            history.Any(line => line?.Text is not { Length: >= 1 and <= 1500 } || line.About is { Length: > 200 }))
            return BadRequest();

        // He answers in the language of the question. The language of the page decides only when there are no letters.
        var arabic = message.Any(letter => letter is >= 'ء' and <= 'ي') ||
            question.Language == "ar" && !message.Any(char.IsAsciiLetter);
        var answer = await hobi.AnswerAsync(User, message, history, arabic, token);
        return answer is null ? StatusCode(StatusCodes.Status503ServiceUnavailable) : Ok(answer);
    }
}
