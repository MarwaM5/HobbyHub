using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AccountRoles.Admin)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class DashboardController(ApplicationDbContext database) : Controller
{
    [HttpGet("/admin/dashboard/messages")]
    public async Task<IActionResult> Messages(CancellationToken token)
    {
        var messages = await database.ContactMessages.AsNoTracking()
            .Where(message => message.Status != "Archived").OrderByDescending(message => message.MessageId)
            .Select(message => new
            {
                Id = message.MessageId, Name = message.SenderName, Email = message.SenderEmail,
                Message = message.Body, IsNew = message.Status == "New"
            }).ToListAsync(token);
        return Json(messages);
    }

    [HttpPost("/admin/dashboard/messages/read")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRead([FromBody] ReadContactMessages? input, CancellationToken token)
    {
        if (!ModelState.IsValid || input is not { ThroughId: > 0 }) return BadRequest();
        await database.ContactMessages.Where(message => message.Status == "New" && message.MessageId <= input.ThroughId)
            .ExecuteUpdateAsync(update => update.SetProperty(message => message.Status, "Read"), token);
        var unread = await database.ContactMessages.CountAsync(message => message.Status == "New", token);
        return Json(new { unread });
    }
}

public record ReadContactMessages(int ThroughId);
