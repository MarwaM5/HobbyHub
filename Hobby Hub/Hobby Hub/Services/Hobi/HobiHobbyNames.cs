using System.Text.RegularExpressions;
using Hobby_Hub.ViewModels.Catalog;

namespace Hobby_Hub.Services.Hobi;

// Finds a hobby in a message, in English or Arabic. The Arabic names are the ones the website shows (shared/lang/ar.js).
public class HobiHobbyNames(IWebHostEnvironment environment)
{
    private Dictionary<string, string>? arabic;

    public string? Find(string message, IReadOnlyList<CatalogCategoryViewModel> categories) => FindAll(message, categories).FirstOrDefault();

    // The Arabic name of a hobby on the website, or the English one when there is none.
    public string NameIn(string name, bool inArabic) => inArabic ? Arabic.GetValueOrDefault(name, name) : name;

    // The longest name first. "Digital drawing" does not count as "drawing" too.
    public List<string> FindAll(string message, IReadOnlyList<CatalogCategoryViewModel> categories)
    {
        var words = $" {Simple(message)} ";
        var found = categories.SelectMany(category => category.Hobbies)
            .SelectMany(hobby => new[] { hobby.Name, Arabic.GetValueOrDefault(hobby.Name, "") }.Select(name => (hobby.Id, Name: Simple(name))))
            .Where(item => item.Name.Length > 1 && words.Contains($" {item.Name} "))
            .OrderByDescending(item => item.Name.Length).ToList();
        return found.Where(item => !found.Any(other => other.Id != item.Id && other.Name != item.Name && $" {other.Name} ".Contains($" {item.Name} ")))
            .Select(item => item.Id).Distinct().ToList();
    }

    private Dictionary<string, string> Arabic => arabic ??= Read();

    private Dictionary<string, string> Read()
    {
        var file = Path.Combine(environment.WebRootPath, "shared", "lang", "ar.js");
        var names = new Dictionary<string, string>();
        if (!File.Exists(file)) return names;
        foreach (Match match in Regex.Matches(File.ReadAllText(file), "\"([^\"\\\\]{2,60})\": \"([^\"\\\\]{2,60})\"")) names[match.Groups[1].Value] = match.Groups[2].Value;
        return names;
    }

    // "بالعود", "للعود" and "العود" are the same word for a search.
    private static string Simple(string text) => string.Join(' ', HobiDetails.Plain(text).Split(' ').Select(HobiDetails.WithoutArticle));
}
