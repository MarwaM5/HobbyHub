using System.Text.RegularExpressions;

namespace Hobby_Hub.Models;

public static class JordanianMobile
{
    public const string Pattern = "07[789][0-9]{7}";
    public const string ErrorMessage = "Use 10 digits starting with 077, 078 or 079.";

    public static bool IsValid(string number) => Regex.IsMatch(number, @"\A" + Pattern + @"\z");
}
