using System.Net;

namespace Hobby_Hub.Services.Email;

public static class AccountEmailTemplates
{
    public static string ConfirmEmail(string link, string name) => EmailLayout.Page(EmailLayout.WelcomePicture,
        "An orange door opens and hobbies fly out of it", $"The door is open, {WebUtility.HtmlEncode(name)}",
        EmailLayout.Text("Welcome to HobbyHub! Confirm your email and step in. Your next hobby may be right behind this door.") +
        EmailLayout.Button(link, "Confirm my email") +
        EmailLayout.Arabic("أهلًا بك في HobbyHub. اضغط الزر لتأكيد بريدك والدخول إلى حسابك."),
        "If you didn’t create a HobbyHub account, you can ignore this email.");

    public static string ResetPassword(string link) => EmailLayout.Page(EmailLayout.NightPicture,
        "The HobbyHub gate at night, under the stars", "Forgot it? It happens.",
        EmailLayout.Text("The lights are still on for you. Choose a new password and come back in. This button works once, for one day.") +
        EmailLayout.Button(link, "Choose a new password") +
        EmailLayout.Arabic("نسيت كلمة المرور؟ بسيطة. اضغط الزر واختر كلمة جديدة. الرابط يعمل مرة واحدة ولمدة يوم."),
        "If you didn’t ask for this, you can ignore this email. Your password stays the same.");

    // The account that an administrator made. The two things needed for the first login look like a ticket.
    public static string Welcome(string link, string name, string email, string temporaryPassword) => EmailLayout.Page(
        EmailLayout.WelcomePicture, "An orange door opens and hobbies fly out of it", $"Welcome, {WebUtility.HtmlEncode(name)}!",
        EmailLayout.Text("HobbyHub made an account for you. Here is your ticket in:") + $"""
        <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="margin:0 0 22px;background:#fff3dc;border:2px dashed #d9a441;border-radius:16px;">
          <tr><td style="padding:18px 20px 14px;border-bottom:2px dashed #ecd3a0;">
            <span style="font-size:12px;font-weight:bold;letter-spacing:1px;color:#94591c;">YOUR EMAIL</span><br>
            <span style="font-size:17px;font-weight:bold;color:#35302b;overflow-wrap:anywhere;word-break:break-word;">{WebUtility.HtmlEncode(email)}</span>
          </td></tr>
          <tr><td style="padding:14px 20px 18px;">
            <span style="font-size:12px;font-weight:bold;letter-spacing:1px;color:#94591c;">TEMPORARY PASSWORD</span><br>
            <span style="font:bold 18px/1.6 'Courier New',monospace;color:#a8322d;white-space:nowrap;">{WebUtility.HtmlEncode(temporaryPassword)}</span>
          </td></tr>
        </table>
        """ +
        EmailLayout.Text("<b>1.</b> Log in with this ticket.<br><b>2.</b> Choose a password that only you know.<br><b>3.</b> Find the hobby that feels like you.") +
        EmailLayout.Button(link, "Log in to HobbyHub") +
        EmailLayout.Arabic("أهلًا بك في HobbyHub. سجّل الدخول بالبريد وكلمة المرور المؤقتة أعلاه، ثم اختر كلمة مرور خاصة بك."),
        "If you weren’t expecting this email, you can ignore it.");

    // name and text are already encoded.
    public static string Message(string link, string name, string text) => EmailLayout.Page(EmailLayout.IslandsPicture,
        "Hobby islands above the clouds", $"Hello {name},", EmailLayout.Text(text) + EmailLayout.Button(link, "Open HobbyHub"),
        "To answer, log in, open Messages and choose “Write to HobbyHub”, or use the Contact page.");
}
