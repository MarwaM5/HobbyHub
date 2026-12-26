using System.Net;

namespace Hobby_Hub.Services.Email;

public static class AccountEmailTemplates
{
    public static string ConfirmEmail(string link) => Render(link, "Confirm your email",
        "Welcome to HobbyHub! Confirm your email to finish setting up your account.",
        "Confirm my email", "If you didn’t create a HobbyHub account, you can ignore this email.");

    public static string ResetPassword(string link) => Render(link, "Reset your password",
        "Use the link below to choose a new password for your HobbyHub account.",
        "Reset my password", "If you didn’t request a password reset, you can ignore this email.");

    public static string Welcome(string link, string temporaryPassword) => Render(link, "Welcome to HobbyHub",
        "An administrator created your account. Sign in with the temporary password below to choose a new one.",
        "Log in to HobbyHub", "If you weren't expecting this email, you can ignore it.", temporaryPassword);

    // name and text are already encoded.
    public static string Message(string link, string name, string text) => Render(link, $"Hello {name},", text,
        "Open HobbyHub", "To answer, log in and choose “Write to HobbyHub”, or use the Contact page.");

    private static string Render(string link, string title, string description, string button, string footer,
        string? temporaryPassword = null)
    {
        var safeLink = WebUtility.HtmlEncode(link);
        var passwordLine = temporaryPassword is null
            ? string.Empty
            : $"<p style=\"margin:0 0 24px;\"><strong>Temporary password:</strong> {WebUtility.HtmlEncode(temporaryPassword)}</p>";

        return $"""
            <!doctype html>
            <html lang="en">
            <body style="margin:0;background:#f6efe2;color:#3a342e;font-family:Arial,sans-serif;">
              <table role="presentation" width="100%" cellspacing="0" cellpadding="0">
                <tr><td align="center" style="padding:24px 12px;">
                  <table role="presentation" width="100%" cellspacing="0" cellpadding="0"
                         style="max-width:540px;background:#ffffff;border:1px solid #ead9cb;border-radius:16px;text-align:left;">
                    <tr><td style="padding:32px;">
                      <p style="margin:0 0 20px;color:#3a342e;font:bold 22px Georgia,serif;">Hobby<span style="color:#1f6b50;">Hub</span></p>
                      <h1 style="margin:0 0 12px;font-size:26px;">{title}</h1>
                      <p style="margin:0 0 24px;line-height:1.5;">{description}</p>
                      {passwordLine}
                      <a href="{safeLink}" style="display:inline-block;background:#1f6b50;color:#ffffff;border-radius:999px;padding:14px 22px;font-weight:bold;text-decoration:none;">{button}</a>
                      <p style="margin:24px 0 0;font-size:14px;line-height:1.5;">{footer}</p>
                    </td></tr>
                  </table>
                </td></tr>
              </table>
            </body>
            </html>
            """;
    }
}
