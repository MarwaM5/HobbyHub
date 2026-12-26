using System.Text.RegularExpressions;

namespace Hobby_Hub.Services.Communities;

// Photos of community posts and replies. The files are outside wwwroot, so nobody can open one without the
// membership check in CommunitiesController. The database keeps only the file name.
internal static class CommunityPhotoStorage
{
    private static string DirectoryPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HobbyHub", "CommunityPhotos");

    public static string? ExistingPath(string? fileName)
    {
        if (fileName is null || !Regex.IsMatch(fileName, @"\A[a-f0-9]{32}\.(png|jpg)\z")) return null;
        var path = Path.Combine(DirectoryPath, fileName);
        return File.Exists(path) ? path : null;
    }

    public static async Task<string> SaveAsync(IFormFile photo, string extension, CancellationToken token)
    {
        Directory.CreateDirectory(DirectoryPath);
        var fileName = Guid.NewGuid().ToString("N") + extension;
        await using var output = File.Create(Path.Combine(DirectoryPath, fileName));
        await photo.CopyToAsync(output, token);
        return fileName;
    }

    public static void Delete(string? fileName)
    {
        if (ExistingPath(fileName) is { } path) File.Delete(path);
    }
}
