using Hobby_Hub.Models;

namespace Hobby_Hub.Services.Hobi;

// One subject that Hobi can explain. About = when the model should choose it. Text = the true facts, which the model puts in its own words.
// Pages = the page that goes with it; the first one that this account has is shown. English and Arabic = the answer when the model cannot write one.
public record HobiSubject(string Key, string About, string Text, string[] Pages, string English, string Arabic, string? Role = null);

// What Hobi knows about HobbyHub. Everything here is public: how the website works, never what is inside an account.
// The privacy and terms sentences are the sentences of those two pages. Tests/Hobi checks that they are still the same.
public static class HobiGuide
{
    public static IReadOnlyList<HobiSubject> For(string role) =>
        // The administrator never sends a class, and an organizer cancels a class and not a booking. Those subjects would only confuse the answer.
        Subjects.Where(subject => (subject.Role is null || subject.Role == role) && !(role == AccountRoles.Admin && subject.Key == "publish_a_class") &&
            !(role == AccountRoles.Organizer && subject.Key == "cancel_or_refund")).ToList();

    public static readonly HobiSubject[] Subjects =
    [
        new("about_hobbyhub", "what HobbyHub is, its idea, who it is for, what somebody can do here, how to start",
            """
            HobbyHub is a website in Jordan that helps people find a hobby, try it and keep going.
            Members find a hobby with a short quiz, book a class, an event or a training, join the community of a hobby, and follow small goals.
            Organizers are studios and people who offer the classes. An administrator reviews each class before it is published.
            A good way to start: create a free account, take the hobby quiz, save a hobby you like, then book a class or add a small goal.
            HobbyHub works in English and Arabic, and has light and dark colours. Both buttons are at the top of the page. It works on a phone, a tablet and a computer, in the browser. There is no app to install.
            HobbyHub is a capstone project. Payments run in test mode, so no real money moves.
            """, ["about", "dashboard"],
            "HobbyHub helps you find a hobby, try it in a class, meet people who share it, and follow small goals. Start with the short quiz, then save a hobby you like.",
            "يساعدك HobbyHub على إيجاد هواية وتجربتها في دورة، والتعرّف إلى أشخاص يحبونها، ومتابعة أهداف صغيرة. ابدأ بالاختبار القصير ثم احفظ هواية تعجبك."),

        new("account", "how to sign up or log in, member or organizer account, the confirmation email, account types, closing an account",
            """
            An account is free. On the Sign up page the person chooses Member or Organizer, and writes a name, an email address and a password.
            An organizer also gives a business name and a mobile number.
            A password needs at least 8 characters, capital and small letters, one number and one symbol such as ! @ #.
            HobbyHub sends an email with a confirmation button. The email address must be confirmed before the first login. If it is not there, look in the spam folder.
            Without an account, a visitor can look around and see the classes that are on the home page. Booking, the quiz, communities and goals need an account.
            To close an account, the person writes to the team from the Contact page.
            """, ["sign_up", "my_profile", "profile", "accounts"],
            "An account is free. Choose Member or Organizer, write your name, email and a password, then open the email we send you and confirm your address. After that you can log in.",
            "الحساب مجاني. اختر عضوًا أو منظّمًا، واكتب اسمك وبريدك وكلمة مرور، ثم افتح الرسالة التي نرسلها وأكّد بريدك. بعدها يمكنك تسجيل الدخول."),

        new("password", "a forgotten or new password, changing the email address",
            """
            Forgotten password: on the Log in page choose "Forgot password" and write the email address. HobbyHub sends an email with a button to choose a new one.
            A member who is logged in uses the same way: log out, then "Forgot password" on the Log in page.
            Organizers and the administrator can also change the password on their Profile page.
            A password needs at least 8 characters, capital and small letters, one number and one symbol.
            The login email cannot be changed on the website. For that, write to the team from the Contact page.
            """, ["log_in", "profile", "contact"],
            "On the Log in page choose “Forgot password” and write your email. We send you a button to choose a new one. The login email itself can’t be changed on the website.",
            "في صفحة تسجيل الدخول اختر «نسيت كلمة المرور» واكتب بريدك، فنرسل لك زرًا لاختيار كلمة جديدة. أما بريد الدخول نفسه فلا يمكن تغييره من الموقع."),

        new("hobby_quiz", "how the hobby quiz works, what it asks, what the result is, taking it again",
            """
            The quiz helps somebody who does not know which hobby to try. It needs a member account.
            It asks short questions about what the person enjoys, their free time, and how they like to start. When the answers point in several directions, it may ask one more question.
            Then an AI service compares the answers with the hobbies of HobbyHub and shows up to three hobbies. Each one has a reason, a first step to try and what is needed.
            HobbyHub does not send the name or the email address with the answers.
            From a result the person can save the hobby, look for a class, open its community or start a goal.
            There are no wrong answers, and the person can change them and take the quiz again.
            """, ["hobby_quiz"],
            "The quiz asks short questions about what you enjoy, your time and how you like to start. Then it shows up to three hobbies, each with a reason and a first step. You can change your answers any time.",
            "يسألك الاختبار أسئلة قصيرة عمّا تحب ووقتك وطريقتك في البداية. ثم يعرض حتى ثلاث هوايات، ومع كل واحدة سبب وخطوة أولى. ويمكنك تغيير إجاباتك في أي وقت."),

        new("class_kinds", "the difference between a class, an event and a training",
            """
            Everything that can be booked is a Class, an Event or a Training. The organizer chooses the kind.
            A class teaches something new, often over several sessions. An event is an occasion to join and enjoy, such as a workshop day or a meetup. A training is regular practice to get better at a skill.
            All three are booked in the same way, and any of them can have one session or several. The page of each one shows its dates, price, place, level and seats.
            """, ["classes", "add_class"],
            "A class teaches you something new, an event is an occasion to join and enjoy, and a training is regular practice to get better. You book all three in the same way.",
            "الدورة تعلّمك شيئًا جديدًا، والفعالية مناسبة تشارك فيها وتستمتع، والتدريب ممارسة منتظمة لتتحسّن. والحجز بالطريقة نفسها للثلاثة."),

        new("booking", "how to book a class, what happens after booking, the held seat, booking for a friend, being too late",
            """
            To book: open Classes & Events, choose a class, read its dates, place, price and seats, then press the booking button. Booking needs a member account.
            A free class is booked at once. For a paid class the payment page opens, and the seat is held for a short time while the person pays. The seat is confirmed when the payment succeeds.
            One booking is one seat for the person who is logged in.
            After booking, the class is in the profile under My bookings and on the dashboard. A paid booking has a receipt that can be printed.
            Before booking everybody sees the place on a map, with directions. The Zoom link of an online class is only for people who booked.
            Bookings close at the first session or earlier. A full class cannot be booked.
            """, ["classes", "bookings"],
            "Open a class, check its dates, place and price, then press the booking button. A free class is booked at once. A paid one is confirmed when the payment succeeds, and your seat is held while you pay.",
            "افتح الدورة وراجع مواعيدها ومكانها وسعرها، ثم اضغط زر الحجز. المجانية تُحجز فورًا، والمدفوعة تتأكد عند نجاح الدفع، ومقعدك محجوز أثناء الدفع."),

        new("payment", "how members pay, CliQ, PayPal, cards, whether real money moves, a payment that failed",
            """
            A paid class can be paid with CliQ or PayPal. Both run in test mode, so no real money moves.
            CliQ goes through the JoPACC test system. PayPal opens its own window, and it charges in dollars because PayPal does not take Jordanian dinars.
            The seat is held for a short time while the person pays, and it is confirmed only when the payment succeeds.
            If a payment does not finish, open the checkout page of the class again. It continues the same payment, so nobody pays twice.
            HobbyHub does not keep card numbers. Never write card details in this chat.
            """, ["classes", "payments"],
            "You pay with CliQ or PayPal. Both run in test mode, so no real money moves. Your seat is held while you pay, and it is confirmed when the payment succeeds.",
            "تدفع بـCliQ أو PayPal، وكلاهما في وضع الاختبار فلا تتحرك أموال حقيقية. مقعدك محجوز أثناء الدفع، ويتأكد عند نجاحه."),

        new("cancel_or_refund", "cancelling or changing a booking, getting money back",
            """
            A booking cannot be cancelled or moved on the website. The person writes to the HobbyHub team from the Contact page, with the name of the class and what they need. The team reads the message and can answer by email.
            The website has no automatic refund, and payments are in test mode, so no real money was taken.
            """, ["contact", "payments"],
            "A booking can’t be cancelled on the website. Write to the team from the Contact page with the name of the class, and they answer you by email.",
            "لا يمكن إلغاء الحجز من الموقع. اكتب للفريق من صفحة التواصل مع اسم الدورة، وسيجيبك بالبريد."),

        new("online_class", "joining an online class, the Zoom link, when the button opens",
            """
            An online class has its own page for people who booked it. Open the class from My bookings to reach it.
            The Zoom button works only while a session is running. Before that, the page shows when the next session starts.
            The Zoom link stays private: only people who booked can use it.
            """, ["my_bookings", "classes", "my_classes"],
            "Open the class from My bookings. Its page has the Zoom button, which works while the session is running. Only people who booked can use it.",
            "افتح الدورة من حجوزاتي. في صفحتها زر Zoom الذي يعمل أثناء الجلسة، وهو فقط لمن حجز."),

        new("communities", "what the communities are, how to join, post, reply, react, share a photo, leave, who sees the posts",
            """
            Every hobby has one community. Members join it to ask questions, share tips and meet people who like the same thing. Joining is free, and a member can join as many as they like.
            Inside, members write posts and replies, add a photo to a post, and react to what others write. New messages appear by themselves.
            Only members of the community see its posts and photos. They see the name and profile photo of the writer.
            Members can delete their own posts and replies, and leave a community at any time. The administrator can hide a post that breaks the rules.
            """, ["communities"],
            "Every hobby has a community. Join it for free to ask questions, share photos and meet people who like the same thing. Only its members see the posts, and you can leave any time.",
            "لكل هواية مجتمع. انضم مجانًا لتسأل وتشارك الصور وتتعرّف إلى من يحبون الشيء نفسه. المنشورات يراها الأعضاء المنضمون فقط، ويمكنك المغادرة في أي وقت."),

        new("goals", "what goals and My Journey are, steps or milestones, practice time, notes, how to add or finish a goal",
            """
            My Journey is where a member follows personal goals. A goal belongs to one hobby, such as "Play my first song", and is split into small steps.
            To add one: open Add a goal, choose the hobby, write the goal and its steps. The "Suggest with AI" button can propose a goal.
            On the page of the goal the member marks each finished step, starts a practice timer, and writes notes about each practice. The page shows how much is done.
            Unfinished steps can be changed later. Completed steps stay as they are. A goal can have up to 30 steps.
            Goals and notes are private. Only the member sees them.
            """, ["my_journey", "journey"],
            "In My Journey you set a goal for a hobby and split it into small steps. You mark each step when it is done, time your practice and keep notes. Only you see it.",
            "في رحلتي تضع هدفًا لهواية وتقسمه إلى خطوات صغيرة. تعلّم على كل خطوة عند إنهائها، وتقيس وقت تدريبك وتكتب ملاحظاتك. وأنت فقط من يراها."),

        new("practice_ideas", "the AI idea generator, practice ideas for home",
            """
            Practice ideas is an AI generator for one small project at home. It needs a member account.
            The member chooses a hobby, their level, how much time they have and which tools they have at home. The AI writes one idea with a few steps that fit in that time.
            If the idea does not fit, the member can ask for another one. Nothing is saved until the member presses "Save to My Journey". Then it becomes a goal with steps.
            """, ["practice_ideas", "journey"],
            "Choose a hobby, your level, your time and what you have at home. The AI writes one small project with steps that fit. If you like it, save it to My Journey as a goal.",
            "اختر هواية ومستواك ووقتك وما لديك في البيت، فيكتب الذكاء الاصطناعي مشروعًا صغيرًا بخطوات تناسبك. وإن أعجبك فاحفظه في رحلتي كهدف."),

        new("dashboard_and_profile", "what the member dashboard and profile show, the islands, saved hobbies, changing name, phone or photo, notifications, receipts",
            """
            The dashboard shows a member the next sessions, the goal to continue, new posts from their communities, and classes they may like. Each saved hobby is an island in the sky; open it to see its classes, community and goal.
            The profile has the name, mobile number and photo, the saved hobbies, and My bookings with a receipt for each paid booking. "Edit profile" changes the name, the mobile number and the photo (JPG or PNG, up to 2 MB).
            To save a hobby, open Discover, choose a category and press save on the hobby.
            The bell at the top shows the notifications of the last 30 days, such as a confirmed booking or a reply.
            """, ["my_profile", "dashboard"],
            "Your dashboard shows your next sessions, the goal to continue and news from your communities. Your profile has your details, saved hobbies, bookings and receipts.",
            "لوحتك تعرض جلساتك القادمة والهدف الذي تتابعه وجديد مجتمعاتك. وملفك فيه معلوماتك وهواياتك المحفوظة وحجوزاتك وإيصالاتك."),

        new("privacy", "the privacy policy, what HobbyHub keeps, who sees it, whether data is sold or sent to an AI",
            """
            HobbyHub is a capstone project. Accounts, bookings and messages are saved in our database. Payments run in test mode, so no real money moves.
            To open an account, we ask for your name, email address and password. Organizers also give a business name, a mobile number and the account we pay them to.
            While you use HobbyHub, we save your bookings, the hobbies you like, your goals and notes, what you write and the photos you share in communities, and what you send to us.
            Your password is saved only in a protected form that nobody can read. HobbyHub does not keep card numbers.
            We use your information to run your account, confirm your bookings, show your goals, answer your messages and keep the site safe.
            The hobby quiz and the idea generator send your answers to an AI service, which writes the suggestions. We do not send your name or email address with them.
            Your bookings, goals and notes appear only in your own account pages. In a community, other members see your name, your profile photo, what you write and the photos you share.
            Organizers see how many seats are booked. The HobbyHub administrator manages accounts, bookings, messages and community posts.
            Other services help us run the site: an email service, an AI service, CliQ through JoPACC, PayPal and Google Fonts. We do not sell your information.
            You can change your name, mobile number and photo on your profile page. You can leave a community at any time. You can also delete your own posts and replies, and then nobody sees them on the site.
            To close your account, or to ask what we keep about you, write to us from the Contact page.
            If you are under 18, ask a parent or guardian before you sign up, book or pay.
            """, ["privacy"],
            "We keep your name, email, bookings, saved hobbies, goals, and what you write or send us. Your password is protected, and we don’t keep card numbers or sell your information. Bookings, goals and notes show only in your own account. In a community, members see your name, photo and posts.",
            "نحفظ اسمك وبريدك وحجوزاتك وهواياتك وأهدافك وما تكتبه أو ترسله لنا. كلمة مرورك محمية، ولا نحفظ أرقام البطاقات ولا نبيع معلوماتك. حجوزاتك وأهدافك وملاحظاتك تظهر في حسابك فقط، وفي المجتمع يرى الأعضاء اسمك وصورتك ومنشوراتك."),

        new("terms", "the terms and conditions, the rules, what is not allowed, age",
            """
            When you use HobbyHub, you agree to these terms and to our Privacy Policy.
            You need an account to book, take the quiz, join a community or keep goals. Give correct information and keep your password private. You are responsible for what happens in your account.
            If you are under 18, ask a parent or guardian before you sign up.
            Users are expected to act respectfully and lawfully. They must not harass others, post unlawful or harmful material, impersonate another person, interfere with platform security, or misuse the service.
            An administrator can hide a post or a reply, and can deactivate an account that breaks these rules. To report something, write to us from the Contact page.
            Share only what you have the right to share, and leave out private details.
            Organizers offer the activities, and HobbyHub reviews each one before it is published. The organizer is responsible for the details, the place and what happens in the session.
            You see the price before you book. A paid seat is confirmed when the payment succeeds, and a free seat is confirmed at once. You cannot cancel a booking on the site.
            HobbyHub is a capstone project. We cannot promise that it is always available or free of errors.
            """, ["terms"],
            "Be respectful, give correct information and keep your password private. Don’t harass others, post harmful things or pretend to be someone else. Organizers are responsible for their sessions, and HobbyHub reviews each one first. If you are under 18, ask a parent before you sign up.",
            "كن محترمًا وأعطِ معلومات صحيحة واحفظ كلمة مرورك. لا تضايق أحدًا ولا تنشر ما يؤذي ولا تنتحل شخصية غيرك. المنظّم مسؤول عن جلساته، وHobbyHub يراجع كل نشاط قبل نشره. وإن كنت دون 18 عامًا فاستأذن أحد والديك قبل التسجيل."),

        new("children_and_age", "classes for a child, kids, teenagers, the minimum age",
            """
            HobbyHub does not save an age for its classes, so nobody can see here which class is right for a child.
            HobbyHub is not made for young children. Somebody under 18 asks a parent or guardian before they sign up, book or pay.
            Before booking for a child, write to the HobbyHub team from the Contact page with the name of the class and the age of the child, and ask if it fits. One booking is one seat for the person who is logged in.
            """, ["contact", "messages"],
            "HobbyHub does not save an age for its classes, so I can’t say which one is right for a child. Before you book, write to the team with the name of the class and the age. Anyone under 18 needs a parent’s permission.",
            "لا يحفظ HobbyHub عمرًا للدورات، فلا أستطيع أن أقول أيّها يناسب طفلًا. قبل الحجز اكتب للفريق اسم الدورة والعمر. ومن هو دون 18 عامًا يحتاج إذن أحد والديه."),

        new("contact_team", "how to reach the HobbyHub team, report a problem, get help from a person",
            """
            Write to the team from the Contact page. An administrator reads the message and can answer by email.
            Organizers write from their own Messages page, and find the answer there too.
            For a problem with a class, a booking or a post, give the name of the class or community and say what happened. Leave out passwords and card details.
            """, ["contact", "messages"],
            "Write to the team from the Contact page and say what happened. An administrator reads it and can answer you by email.",
            "اكتب للفريق من صفحة التواصل واشرح ما حدث. يقرأ المسؤول رسالتك ويمكنه الرد عليك بالبريد."),

        new("ai_and_hobi", "who Hobi is, what Hobi can do, how HobbyHub uses AI, whether answers are made by AI",
            """
            Hobi is the small guide in the corner. He explains how HobbyHub works, suggests hobbies, finds classes, and answers questions about the account that is logged in. He understands English and Arabic.
            For a member he can also do things when told to: save a hobby, join or leave a community, write a post, book a free class, add a goal, finish a step, start a practice, or send a message to the team.
            HobbyHub uses AI in three places: the hobby quiz, the practice ideas and Hobi. The AI understands the question and helps with the words. Bookings, prices, dates and amounts are read by the website from its own database, for the account that is logged in.
            The AI service does not receive names, email addresses, phone numbers or payment details from the account.
            Hobi can make mistakes, so important details are on the pages too.
            """, ["about", "dashboard"],
            "I explain how HobbyHub works, suggest hobbies, find classes and answer questions about your own account. The AI understands your question, and the website reads the real dates, prices and amounts.",
            "أشرح لك كيف يعمل HobbyHub، وأقترح هوايات، وأجد الدورات، وأجيب عن حسابك. الذكاء الاصطناعي يفهم سؤالك، والموقع يقرأ المواعيد والأسعار والمبالغ الحقيقية."),

        new("publish_a_class", "becoming an organizer, offering or publishing a class, the review, the offer, what the statuses mean",
            """
            To offer classes, sign up as an Organizer with a business name and a mobile number.
            Step 1: the organizer fills in "Add a class or event": what it is, the dates and place, the price and seats, and where to send the earnings.
            Step 2: HobbyHub reviews it. The administrator may ask a question or change something together with the organizer.
            Step 3: HobbyHub sends an offer with the publishing dates and the fee. The organizer accepts it, declines it or asks for a change.
            Step 4: if there is a publishing fee, the organizer pays it on the Payments page.
            Step 5: HobbyHub publishes the class, and members can book it.
            An offer ends when its publishing date passes, so answer before that. The bell and the dashboard say when it is the organizer's turn.
            """, ["add_class", "sign_up", "requests", "contact"],
            "First you send the class with its dates, place and price. HobbyHub reviews it and sends you an offer. You accept it, pay the publishing fee if there is one, and then HobbyHub publishes it.",
            "ترسل الدورة أولًا بمواعيدها ومكانها وسعرها. يراجعها HobbyHub ويرسل لك عرضًا. توافق عليه وتدفع رسوم النشر إن وُجدت، ثم ينشرها HobbyHub."),

        new("fees_and_earnings", "what an organizer pays and earns, commission, publishing fee, home page fee, when the money arrives",
            """
            HobbyHub keeps {commission}% of each paid booking, unless the offer of that class says otherwise. The organizer gets the other {share}%.
            Example with {commission}%: a member pays 50 JOD, HobbyHub keeps {kept} JOD and the organizer gets {rest} JOD.
            A free class pays {listing} JOD for each day that it is listed. A paid class has no listing fee.
            A place on the home page is optional and costs {homepage} JOD for each day.
            The publishing fee is paid once, before the class is published. The offer shows the final amount.
            HobbyHub sends the organizer's part once, after the last session, to the bank or wallet account that the organizer gave.
            "How fees work" has a calculator to try other numbers. Payments run in test mode.
            """, ["how_fees_work", "prices", "sign_up"],
            "HobbyHub keeps {commission}% of each paid booking and you get the rest, once, after the last session. A free class pays {listing} JOD for each listed day, and a place on the home page costs {homepage} JOD a day.",
            "يحتفظ HobbyHub بـ{commission}% من كل حجز مدفوع والباقي لك، ويصلك مرة واحدة بعد آخر جلسة. الدورة المجانية تدفع {listing} دينار عن كل يوم عرض، والمكان على الصفحة الرئيسية {homepage} دينار في اليوم."),

        new("review_requests", "how the administrator reviews, changes, offers, declines or publishes a request of an organizer",
            """
            Open Organizer requests and choose one that needs you. Check the details, the place, the dates and the price.
            You can edit the request, write a message to the organizer, or prepare an offer with the publishing dates and the fee, then send it.
            The organizer accepts, declines or asks for a change. When there is a fee, wait until it is paid. Then press publish.
            A request whose first session has passed can be closed with a reason. A paid request cannot be closed this way.
            """, ["requests"],
            "Open the request, check it, then prepare an offer and send it. When the organizer accepts and any fee is paid, you publish it.",
            "افتح الطلب وراجعه، ثم جهّز عرضًا وأرسله. وعندما يوافق المنظّم وتُدفع الرسوم إن وُجدت، تنشره.", AccountRoles.Admin),

        new("pay_organizers", "how the administrator pays organizers, receipts, when a payout is ready",
            """
            Open Payments, then "Money for organizers". Each class or event is paid once, after its last session.
            Choose one that is ready and press pay. The page shows what members paid, what HobbyHub keeps and what the organizer gets.
            After the payment the organizer gets a notification, and both sides have a receipt. The amounts include test payments.
            The other two tabs show the publishing fees and the bookings of members.
            """, ["payments"],
            "Open Payments, then “Money for organizers”. After the last session a class is ready: open it, check the amounts and pay. The organizer gets a notification and a receipt.",
            "افتح المدفوعات ثم «أموال المنظّمين». بعد آخر جلسة تصبح الدورة جاهزة: افتحها وراجع المبالغ وادفع. يصل المنظّم إشعار وإيصال.", AccountRoles.Admin),

        new("change_or_cancel_class", "an organizer changes the price, date or place of a class that was sent or published, or cancels a class",
            """
            After sending a class, the organizer cannot edit or cancel it on the website, before or after it is published.
            For another price, date or place, or to cancel the class, the organizer writes to HobbyHub from the Messages page with the name of the class. People may have booked already, so HobbyHub looks at it first.
            While an offer is waiting, the organizer can also ask for a change in the answer to the offer.
            Members who booked keep the price they paid. A member cannot cancel a booking on the website either. They write to the team from the Contact page.
            """, ["messages", "my_classes"],
            "Not on the website itself. Write to HobbyHub from Messages with the name of the class and what you want to change or cancel. Members who booked keep the price they paid.",
            "ليس من الموقع مباشرة. اكتب لـHobbyHub من صفحة الرسائل اسم الدورة وما تريد تغييره أو إلغاءه. ومن حجز يبقى له السعر الذي دفعه.", AccountRoles.Organizer),

        new("payout_account", "an organizer's bank account, wallet or IBAN that receives the earnings, and how to change it",
            """
            The organizer can change the bank or wallet account that receives the earnings.
            For new classes: open the Profile page and change the payout account there: the name on the account, the bank or wallet, and a Jordanian IBAN. New classes start with it.
            For a class that was sent already: open that class in My classes & events and change its receiving account there. This works until HobbyHub pays that class.
            Never write an IBAN in this chat.
            """, ["profile", "my_classes"],
            "Open your Profile and change the payout account: the name, the bank or wallet, and your Jordanian IBAN. New classes use it. For a class you already sent, change it on the page of that class before HobbyHub pays it.",
            "افتح ملفك الشخصي وغيّر حساب استلام الأرباح: الاسم والبنك أو المحفظة ورقم الآيبان الأردني. تستخدمه الدورات الجديدة. أما الدورة المرسلة فغيّر حسابها من صفحتها قبل أن يدفع لك HobbyHub.", AccountRoles.Organizer),

        new("manage_accounts", "how the administrator adds a member or organizer, deactivates, activates or deletes an account",
            """
            Open Members & organizers and find the person.
            To deactivate an account, press the button beside it. The person cannot log in until the account is activated again with the same button.
            To add a member, press add and write the name and email. The new member gets a temporary password by email.
            An account cannot be deleted. Nobody can see a password.
            """, ["accounts"],
            "Open Members & organizers, find the person and use the button beside the account. It can be activated again later. An account can’t be deleted.",
            "افتح صفحة الأعضاء والمنظّمين وابحث عن الشخص واستخدم الزر بجانب حسابه. يمكن تفعيله من جديد لاحقًا، ولا يمكن حذف الحساب.", AccountRoles.Admin),

        new("manage_prices", "how the administrator changes the commission, the publishing fees or the home page price",
            """
            Open Fees & commission. There the administrator changes the part that HobbyHub keeps, the daily price of a free class and the daily price of a place on the home page, then saves.
            Now HobbyHub keeps {commission}%, a free class pays {listing} JOD a day, and the home page costs {homepage} JOD a day.
            A new commission does not change old bookings.
            """, ["prices"],
            "Open Fees & commission, write the new value and save. Old bookings keep the commission they had.",
            "افتح صفحة الرسوم والعمولة واكتب القيمة الجديدة ثم احفظ. الحجوزات القديمة تبقى على عمولتها.", AccountRoles.Admin),

        new("manage_hobbies", "how the administrator adds, edits or hides a hobby, a category or a quiz question",
            """
            Open the Hobbies page. There the administrator adds a new hobby with its name, category and description, and edits or hides one that exists. Categories and quiz questions are on the same page.
            Members see the hobbies in Discover, and the quiz and the AI read them too.
            """, ["hobbies"],
            "Open the Hobbies page. Add the hobby with its name, category and description, or edit or hide one that exists. Quiz questions are there too.",
            "افتح صفحة الهوايات وأضف الهواية باسمها وفئتها ووصفها، أو عدّل هواية موجودة أو أخفها. وأسئلة الاختبار هناك أيضًا.", AccountRoles.Admin),

        new("manage_website", "how the administrator changes page texts, pictures, colours, common questions, contact details, communities, or answers messages",
            """
            Page texts & colours: change texts, pictures, colours, the common questions and the contact details, beside a preview. Nothing changes on the site until the administrator saves.
            Communities: open one to edit it or to hide a post.
            Messages: read and answer what visitors, members and organizers send.
            """, ["website", "communities", "messages"],
            "Texts, pictures and colours are on Page texts & colours, beside a preview. Nothing changes until you save. Posts are on Communities, and letters on Messages.",
            "النصوص والصور والألوان في صفحة نصوص الصفحات والألوان، بجانب معاينة، ولا يتغيّر شيء قبل الحفظ. المنشورات في صفحة المجتمعات والرسائل في صفحة الرسائل.", AccountRoles.Admin)
    ];
}
