using System.Net;

namespace Hobby_Hub.Services.Email;

// The look of every HobbyHub email: a picture, the words, one button and a row of tatreez.
// "cid:welcome.gif" means the picture travels inside the email. SmtpEmailSender adds the file.
// Mail programs read only simple HTML, so the layout uses tables and styles written on each element.
public static class EmailLayout
{
    public const string WelcomePicture = "welcome.gif";
    public const string NightPicture = "reset.gif";
    public const string IslandsPicture = "message.jpg";

    // title, content and footer are HTML: the caller encodes everything a person wrote.
    public static string Page(string picture, string pictureText, string title, string content, string footer) => $"""
        <!doctype html>
        <html lang="en">
        <head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><meta name="color-scheme" content="light"></head>
        <body style="margin:0;padding:0;background:#f3e6d0;color:#35302b;font-family:Arial,Helvetica,sans-serif;">
          <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="background:#f3e6d0;">
            <tr><td align="center" style="padding:28px 12px;">
              <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="max-width:560px;background:#fffdf8;border-radius:22px;overflow:hidden;text-align:left;">
                <tr><td align="center" style="padding:20px 24px 16px;font:bold 25px Georgia,serif;color:#35302b;">Hobby<span style="color:#1f6b50;">Hub</span></td></tr>
                <tr><td><img src="cid:{picture}" width="560" alt="{WebUtility.HtmlEncode(pictureText)}" style="display:block;width:100%;height:auto;border:0;"></td></tr>
                <tr><td style="padding:30px 28px 26px;">
                  <h1 style="margin:0 0 12px;font:bold 31px/1.18 Georgia,serif;color:#35302b;overflow-wrap:anywhere;">{title}</h1>
                  {content}
                </td></tr>
                <tr><td><img src="cid:tatreez.png" width="560" alt="" style="display:block;width:100%;height:auto;border:0;"></td></tr>
                <tr><td align="center" style="padding:14px 28px 24px;color:#75665a;font-size:13px;line-height:1.6;">{footer}<br>HobbyHub · Every hobby starts with one small try.</td></tr>
              </table>
            </td></tr>
          </table>
        </body>
        </html>
        """;

    public static string Text(string html) =>
        $"""<p style="margin:0 0 20px;font-size:16px;line-height:1.6;color:#5b5047;overflow-wrap:anywhere;">{html}</p>""";

    public static string Button(string link, string words) => $"""
        <table role="presentation" cellspacing="0" cellpadding="0" style="margin:4px 0 8px;"><tr><td style="background:#1f6b50;border-radius:999px;">
          <a href="{WebUtility.HtmlEncode(link)}" style="display:inline-block;padding:15px 30px;color:#ffffff;font-size:16px;font-weight:bold;text-decoration:none;">{words}&nbsp; &rarr;</a>
        </td></tr></table>
        """;

    public static string Arabic(string words) =>
        $"""<p dir="rtl" lang="ar" style="margin:18px 0 0;padding:16px 0 0;border-top:1px solid #ecdcc3;text-align:right;font-size:16px;line-height:1.8;color:#5b5047;">{words}</p>""";
}
