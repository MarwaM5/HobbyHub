using System.Text.RegularExpressions;
using Hobby_Hub.Models;
using Hobby_Hub.ViewModels.Hobi;
using static Hobby_Hub.Services.Hobi.HobiText;

namespace Hobby_Hub.Services.Hobi;

// "What can you do?" has one true answer for each account, with examples as buttons. No model writes it.
public static class HobiAbilities
{
    public static bool IsAsked(string message) => HobiActions.Has(message,
        @"^\s*(hobi,? )?(what (can|could) you (do|help)|what do you do|how can you help|what else can you do|help( me)?\W*$)|^\s*(هوبي،? |طيب )?(شو|ماذا|ايش|إيش) (بتقدر|تقدر|فيك|بتعرف|تستطيع|يمكنك|ممكن) \S*(تعمل|تساعد|تسوي|أن تفعل|تفعل)|^\s*كيف (بتقدر |ممكن |تستطيع )?(أن )?تساعد");

    public static HobiAnswer Answer(string role, bool arabic) => role switch
    {
        AccountRoles.Admin => new(Say(arabic, """
            I can do these for you. Just write it in your own words:
            Requests: show the details, prepare and send the offer, publish, open the payment.
            Messages: read them, answer them, write to an organizer.
            Receipts: find any one and save it as a PDF.
            Website: change texts, colours, the commission and the prices.
            People and hobbies: add a member by email, add or hide hobbies, categories and communities.
            """, """
            أستطيع فعل هذه الأشياء لك. اكتبها بكلماتك:
            الطلبات: أعرض التفاصيل، وأجهّز العرض وأرسله، وأنشر، وأفتح صفحة الدفع.
            الرسائل: أقرؤها لك، وأرد عليها، وأكتب للمنظّمين.
            الفواتير: أجد أي فاتورة وأحفظها PDF.
            الموقع: أغيّر النصوص والألوان والعمولة والأسعار.
            الأعضاء والهوايات: أضيف عضوًا ببريده، وأضيف أو أخفي الهوايات والفئات والمجتمعات.
            """), true, [], arabic ? ["ما الذي ينتظرني؟", "اقرأ آخر رسالة", "غيّر العمولة"] : ["What is waiting for me?", "Read the last message", "Change the commission"]),
        AccountRoles.Organizer => new(Say(arabic, """
            I can do these for you. Just write it in your own words:
            Your classes: bookings, seats, dates and what you earned.
            Messages: write to HobbyHub about a class or any subject, and read the answers.
            Offers: open an offer, or ask HobbyHub for a change in it.
            Receipts: find one and save it as a PDF, or open the page to pay a fee.
            Your profile: change the business name, the contact name or the phone.
            """, """
            أستطيع فعل هذه الأشياء لك. اكتبها بكلماتك:
            دوراتك: الحجوزات والمقاعد والمواعيد وأرباحك.
            الرسائل: أكتب إلى HobbyHub عن دورة أو أي موضوع، وأقرأ لك الردود.
            العروض: أفتح العرض، أو أطلب تعديلًا عليه.
            الفواتير: أجدها وأحفظها PDF، أو أفتح لك صفحة دفع الرسوم.
            ملفك: أغيّر اسم النشاط أو اسم المسؤول أو رقم الهاتف.
            """), true, [], arabic ? ["ما الذي ينتظرني؟", "كم ربحت؟", "اقرأ آخر رسالة"] : ["What is waiting for me?", "How much did I earn?", "Read the last message"]),
        AccountRoles.User => new(Say(arabic, """
            I can do these for you. Just write it in your own words:
            Classes: find one, book a free one, or open the payment of a paid one.
            Your account: show your bookings, find a receipt and save it as a PDF, change your name or phone.
            Hobbies and goals: suggest and save a hobby, add a goal, finish a step.
            Communities: join one, write a post or a reply.
            HobbyHub team: send them a message about any subject.
            """, """
            أستطيع فعل هذه الأشياء لك. اكتبها بكلماتك:
            الدورات: أبحث لك، وأحجز المجاني، وأفتح صفحة الدفع للمدفوع.
            حسابك: أعرض حجوزاتك، وأجد إيصالك وأحفظه PDF، وأغيّر اسمك أو رقمك.
            الهوايات والأهداف: أقترح هواية وأحفظها، وأضيف هدفًا، وأنهي خطوة.
            المجتمعات: أضمّك إلى مجتمع، وأنشر منشورًا أو ردًا.
            فريق HobbyHub: أرسل لهم رسالة عن أي موضوع.
            """), true, [], arabic ? ["ما هي دورتي القادمة؟", "ابحث لي عن دورة", "أرني أهدافي"] : ["What is my next class?", "Find a class for me", "Show my goals"]),
        _ => new(Say(arabic, "I explain how HobbyHub works, help you find a hobby, and show you the open classes. After you log in, I can also do things in your account.",
            "أشرح لك كيف يعمل HobbyHub، وأساعدك في إيجاد هواية، وأعرض لك الدورات المتاحة. وبعد أن تسجّل الدخول أستطيع أيضًا تنفيذ أشياء في حسابك."), true, [],
            arabic ? ["كيف يعمل HobbyHub؟", "ساعدني في إيجاد هواية", "ماذا يمكنني أن أجرّب هذا الأسبوع؟"] : ["How does HobbyHub work?", "Help me find a hobby", "What can I try this week?"])
    };

    // The model only writes words. When they say that something was changed, sent or added, that is not true, so they are never shown.
    public static bool ClaimsDone(string text) => Regex.IsMatch(text,
        @"^\W*(done|changed|added|sent|updated|archived|published|removed|deleted|booked|saved|created|renamed)\b|\b(i|i.ve|i have|we|we.ve|we have)( just| now| already)? (changed|added|sent|updated|archived|published|removed|deleted|booked|saved|created|renamed|set|hid|restored|replied|answered)\b|\b(has|have) been (changed|added|sent|updated|archived|published|removed|deleted|booked|saved|created|renamed|set)\b|" +
        @"(^|\s)(تم|تمّ|غيّرت|غيرت|أضفت|اضفت|أرسلت|ارسلت|بعثت|حذفت|أرشفت|نشرت|حجزت|حفظت|عدّلت|عدلت|رددت)(\s|$)", RegexOptions.IgnoreCase);
}
