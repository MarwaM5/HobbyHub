namespace Hobby_Hub.Services.Hobi;

// The reasons that the services give in English, for an Arabic chat.
public static class HobiErrors
{
    private static readonly Dictionary<string, string> Texts = new()
    {
        ["This request is no longer available."] = "هذا الطلب لم يعد متاحًا.",
        ["This request is already finished."] = "هذا الطلب منتهٍ من قبل.",
        ["The organizer already accepted an offer for this request."] = "المنظّم قبل عرضًا لهذا الطلب، فلا يمكن تغييره الآن.",
        ["Set a future listing start before preparing the offer."] = "تاريخ بدء العرض على الموقع مرّ. اختر تاريخًا جديدًا أولًا، ثم جهّز العرض.",
        ["Change the account details or save the organizer’s answer."] = "العرض جاهز من قبل، وهو بانتظار رد المنظّم.",
        ["The offer has changed or the reply was already recorded. Reopen the request to continue."] = "تغيّر العرض أو تم الرد عليه. افتح الطلب من جديد.",
        ["This offer expired because its publishing date passed. Choose new dates first."] = "انتهى هذا العرض لأن تاريخ نشره مرّ. اختر تواريخ جديدة أولًا.",
        ["The publishing fee is already paid. Agree with the organizer before you change this offer."] = "رسوم النشر مدفوعة. اتفق مع المنظّم قبل تغيير هذا العرض.",
        ["Save HobbyHub’s account details before you send this offer."] = "احفظ حساب HobbyHub أولًا من صفحة الرسوم، ثم أرسل العرض.",
        ["Send this offer to the organizer’s account."] = "أرسل هذا العرض إلى حساب المنظّم.",
        ["This organizer has no HobbyHub account."] = "هذا المنظّم ليس له حساب على HobbyHub.",
        ["The organizer asked to be contacted in another way."] = "طلب المنظّم التواصل بطريقة أخرى. افتح الطلب لترى كيف.",
        ["The offer email could not be sent. Check email delivery and try again."] = "لم يُرسل بريد العرض. تأكد من إعداد البريد وحاول مرة أخرى.",
        ["Check the ticket price and the dates."] = "تأكد من السعر والتواريخ.",
        ["A payment for this offer is not finished. Close it first."] = "توجد دفعة لهذا العرض لم تكتمل. أغلقها أولًا.",
        ["Set a future listing start and a booking deadline after it, at or before the first session."] = "تاريخ بدء العرض على الموقع مرّ. اختر تواريخ جديدة من صفحة الطلب.",
        ["This request has no sessions, so it can’t be closed. Write to the organizer instead."] = "هذا الطلب بلا جلسات، فلا يمكن إغلاقه. اكتب للمنظّم بدلًا من ذلك.",
        ["The first session hasn’t started. Choose new dates instead."] = "الجلسة الأولى لم تبدأ بعد. اختر تواريخ جديدة بدل الإغلاق.",
        ["The organizer has to accept the offer and pay the fee before you publish."] = "يجب أن يقبل المنظّم العرض ويدفع الرسوم قبل النشر.",
        ["Check the payment of the publishing fee before you publish."] = "تأكد من دفعة رسوم النشر قبل النشر.",
        ["The accepted publication window is no longer valid."] = "تواريخ النشر المتفق عليها لم تعد صالحة.",
        ["Check the organizer and the place or the online meeting."] = "تأكد من المنظّم والمكان أو رابط اللقاء.",
        ["The activity’s hobby and categories must be active before publishing."] = "يجب أن تكون الهواية وفئتها ظاهرتين على الموقع قبل النشر.",
        ["Write up to 5000 characters."] = "اكتب 5000 حرف كحد أقصى.",
        ["Enter a percentage from 0 to 100."] = "النسبة من 0 إلى 100، وبمنزلتين عشريتين كحد أقصى.",
        ["Enter a daily price between JOD 0 and JOD 1000."] = "السعر اليومي من 0 إلى 1000 دينار.",
        ["It is already used, so it can’t be deleted. Hide it instead."] = "هي مستخدمة، فلا يمكن حذفها. يمكنني إخفاؤها بدلًا من ذلك.",
        ["A category already uses that name."] = "توجد فئة بهذا الاسم.",
        ["A hobby already uses that name."] = "توجد هواية بهذا الاسم.",
        ["Choose an active category."] = "اختر فئة ظاهرة على الموقع.",
        ["Restore this hobby’s category first."] = "أعد فئة هذه الهواية أولًا.",
        ["An account already uses that email address."] = "يوجد حساب بهذا البريد.",
        ["The account is pending, but the email could not be sent. Submit Add user again to issue a new temporary password."] = "أُنشئ الحساب، لكن البريد لم يُرسل. اطلب مني إضافته مرة أخرى لتصله كلمة مرور جديدة."
    };

    public static string Arabic(string error) => Texts.GetValueOrDefault(error, "لم ينجح ذلك، ولم يتغيّر شيء. افتح الصفحة لترى السبب.");
}
