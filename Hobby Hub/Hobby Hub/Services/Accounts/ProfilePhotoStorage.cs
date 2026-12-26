using System.Text.RegularExpressions;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace Hobby_Hub.Services.Accounts;

internal static class ProfilePhotoStorage
{
    private static string DirectoryPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "HobbyHub", "ProfilePhotos");

    public static string? ExistingPath(string? fileName)
    {
        if (fileName is null || !Regex.IsMatch(fileName, @"\A[a-f0-9]{32}\.(png|jpg)\z")) return null;
        var path = Path.Combine(DirectoryPath, fileName);
        return File.Exists(path) ? path : null;
    }

    // Every upload has a new file name, so the name tells the browser whether its copy is still the right one.
    public static IActionResult Send(ControllerBase controller, string path)
    {
        controller.Response.Headers["X-Content-Type-Options"] = "nosniff";
        var version = new EntityTagHeaderValue($"\"{Path.GetFileNameWithoutExtension(path)}\"");
        return controller.PhysicalFile(path, path.EndsWith(".png") ? "image/png" : "image/jpeg", null, version);
    }

    // The address where the administrator sees the photo of an account, or null when there is no photo.
    public static string? AdminUrl(string? accountId, string? fileName) =>
        accountId is not null && ExistingPath(fileName) is not null ? $"/admin/users/photos/{accountId}" : null;

    public static async Task<string?> GetExtensionAsync(IFormFile photo, CancellationToken token)
    {
        if (photo.Length is < 8 or > 2 * 1024 * 1024) return null;

        var header = new byte[8];
        await using var input = photo.OpenReadStream();
        await input.ReadExactlyAsync(header, token);
        if (header.SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })) return ".png";
        return header[0] == 255 && header[1] == 216 && header[2] == 255 ? ".jpg" : null;
    }

    public static async Task SaveChangesAsync(ApplicationDbContext database, UserProfile profile, IFormFile? photo,
        string? extension, CancellationToken token)
    {
        string? newPath = null;
        try
        {
            if (photo is not null && extension is not null)
            {
                Directory.CreateDirectory(DirectoryPath);
                var fileName = Guid.NewGuid().ToString("N") + extension;
                newPath = Path.Combine(DirectoryPath, fileName);
                await using var output = File.Create(newPath);
                await photo.CopyToAsync(output, token);
                profile.ProfileImage = fileName;
            }
            await database.SaveChangesAsync(token);
        }
        catch
        {
            if (newPath is not null) File.Delete(newPath);
            throw;
        }
    }
}
