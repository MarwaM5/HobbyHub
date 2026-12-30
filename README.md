<p align="center">
  <picture>
    <source media="(prefers-reduced-motion: reduce)" srcset="docs/readme/home-still.webp">
    <img src="docs/readme/home.webp" alt="The HobbyHub home page: two clouds open and show a hill beside the sea, full of hobbies, with a tatreez door in the middle, first by day and then by night" width="100%">
  </picture>
  <br><sub>The real home page, recorded from the running website.</sub>
</p>

<h1 align="center">Find your next hobby adventure</h1>

<h3 align="center">
  <a href="docs/HobbyHub-Documentation.pdf">📘 Documentation</a> &nbsp;·&nbsp;
  <a href="docs/HobbyHub-Presentation.pdf">🎬 Presentation</a> &nbsp;·&nbsp;
  <a href="#-open-the-door">🚀 Run it</a> &nbsp;·&nbsp;
  <a href="#-behind-the-scenes">🔧 Behind the scenes</a>
</h3>

You know that sentence, *"I should really find a hobby"*? **HobbyHub is what comes after it.** It helps you find something you would enjoy, book a real class for it, meet people who love it too, and keep going when the first excitement fades. It is a web app for Jordan, in English and Arabic.

<img src="docs/readme/stitch.svg" alt="" width="100%">

## 🧭 The idea in five steps

<img src="docs/readme/story.svg" alt="1. Tell us what you like. 2. See up to three matches. 3. Book a real class. 4. Meet your people. 5. Watch it grow." width="100%">

## 👀 Take the tour

<img src="docs/readme/tour.svg" alt="Animated tour of the member pages: quiz, suggestions, activity details, checkout, map, online session, community, goal, practice idea and dashboard" width="100%">

- **Discover:** a 23-question quiz about real activities. Each suggestion comes with a reason. Choose one and see how to start: a class, the community or a small goal.
- **Book:** in person or online. Your seat is held while you pay, so nobody takes it from under you.
- **Get there:** see the exact place before you book, with directions in one click. No more "it is next to the bakery".
- **Or stay home:** online classes have their own page. The Zoom button wakes up when the session starts.
- **Belong:** every hobby has its own community. New messages appear by themselves, and photos stay inside it.
- **Grow:** follow your goal along a red thread, one step at a time. Time your practice, or let AI plan one small project for the time you have.
- **Come back:** every hobby you save becomes an island in your sky. Open it and get its ticket: your next class, your people and your goal.

## 📱 From morning to night, in two languages

<img src="docs/readme/phones.webp" alt="Five phones above the sea as day turns into night: the home page, the dashboard and the map in English, then discovery and My Journey in Arabic with dark colours" width="100%">

<p align="center"><sub>Names, classes and bookings in the pictures are sample data.</sub></p>

## 🏝️ Six worlds, 31 hobbies

<img src="docs/readme/worlds.svg" alt="Creative, Food and Home, Games and Mind, Music and Dance, Outdoor and Adventure, Sports and Fitness" width="100%">

## 🎭 Who is it for?

| | Who | What they do here |
|:-:|---|---|
| 🙋 | **Member** | Takes the quiz, books activities, follows the map to class, joins communities, sets goals and practises |
| 🎨 | **Organizer** | Submits activities with a pin on the map, answers the offer, writes to HobbyHub, tries prices in the fee calculator, follows bookings and payouts, prints invoices |
| 🛡️ | **Admin** | Reviews and publishes activities, answers messages, pays organizers, edits hobbies and quiz questions, changes the site’s texts, colours and prices |

## 🎬 One class, two people

<picture>
  <source media="(prefers-reduced-motion: reduce)" srcset="docs/readme/together-still.webp">
  <img src="docs/readme/together.webp" alt="A short film. An organizer describes a pottery class, and its card flies over the clouds to the admin, who checks the place, dates and price. They talk it over and agree. The class goes live, members fill the seats, and the organizer's share is on its way" width="100%">
</picture>

<table>
<tr>
<td width="50%" valign="top"><h3>🎨 For organizers</h3>One page says what to do next and where the money is. Questions and answers with HobbyHub stay beside the activity, fees are explained before anything is sent, and every invoice prints on one clean page.</td>
<td width="50%" valign="top"><h3>🛡️ For admins</h3>Edit the website beside a preview, reorder the quiz, set prices and pay organizers. No code needed, and unsafe values are refused.</td>
</tr>
</table>

Every activity earns its place on the site:

```mermaid
flowchart LR
    A["🎨 Organizer<br/>submits"] --> B["🛡️ Admin<br/>reviews"]
    B -->|needs changes| A
    B -->|offer| C["🎨 Organizer accepts<br/>and pays any fee"]
    C --> D["🛡️ Admin<br/>publishes"]
    D --> E["🙋 Members<br/>book"]
    E -->|after the last session| F["💸 Organizer<br/>gets paid"]
```

## 🤖 AI that knows its place

The AI suggests. **The app checks, and you decide.** HobbyHub uses existing AI providers; it does not train its own model.

| | Discovery | Practice ideas |
|---|---|---|
| **Job** | Match your answers to hobbies | Plan one small project for one session |
| **First choice** | NVIDIA · `nemotron-3.5-super-vl-120b-a12b` | Groq · `gpt-oss-20b` |
| **If it fails** | Groq · `gpt-oss-20b` | OpenRouter · `nemotron-3.5-super-vl` |
| **What we check** | Every hobby is in our catalog, no repeats, nothing you said no to | 2 to 5 steps that fit inside your session time |
| **If both fail** | Your answers stay saved and you can try again | You can try again or write your own goal |

API keys stay on the server and never reach the browser.

**Hobi** is the small guide in the corner of the pages. Ask in English or Arabic: "What is my next class?", "What is waiting for me?", "How much did I earn?". The AI only chooses *which* question you asked. The website reads the answer from the same services as the pages, for the account that is signed in, so nobody sees another person's data and the AI provider never receives it. Questions about HobbyHub itself ("How do I book?", "Tell me about the privacy policy") get a real explanation first and the page after it: `HobiGuide` has the true facts, the AI puts them in simple words, and an answer with a number that is not in the facts is refused. For a member, Hobi also does things right away: save a hobby, join a community, write a post, book a free class, add a goal, finish a step, run a practice session, or write to the team. For an organizer he writes to HobbyHub about any class or subject, answers, asks for a change in an offer, and changes the business name, contact name or phone. For the administrator he reads, answers and archives messages, shows a request and its next step, prepares and sends the offer, publishes, changes the commission and the daily prices, changes the colours and texts of the website, adds a member by email, and adds, renames, archives or restores hobbies, categories and communities. After a change, a button brings the old value back. Everybody can ask for one exact receipt and save it as a PDF. He asks when it is not clear what you mean. For a payment and for accepting or declining an offer he opens the right page, and the person confirms it there. He uses NVIDIA first (with a second model when the first is busy), then Groq, then a model on this computer through Ollama. The ready buttons need no AI at all.

## 💰 Follow the money

<img src="docs/readme/money.svg" alt="A member pays 50 JOD. HobbyHub keeps 7.500 JOD, a 15% commission. The organizer receives 42.500 JOD after the last session." width="100%">

HobbyHub earns in three ways: a **commission** on paid bookings (15% by default), a **listing fee** for free activities, and an optional **homepage feature** fee. The commission is saved with each booking, so changing the rate later never changes an old one.

> [!IMPORTANT]
> Payments use the **JoPACC CliQ Sandbox** or **PayPal Sandbox**, both test environments. PayPal takes dollars, so JOD 1 is charged as USD 1.41. For CliQ, an `Accepted` reply means the request was received, not that money moved. The final confirmation is a demo step that runs only in Development.

<details>
<summary><b>🧯 What if something goes wrong at checkout?</b></summary>
<br>

| When this happens | HobbyHub does this |
|---|---|
| Two people want the last seat | One gets the hold, the other sees that it is full |
| You click Pay twice | The same payment is reused, not a second one |
| CliQ does not answer | The attempt is kept and can be resumed with the same key, or the payer chooses PayPal and the old attempt is closed |
| The hold expires before confirmation | The seat is checked again before anything is confirmed |
| The offer expires during a publication payment | An admin checks that no money arrived before closing it |

</details>

<img src="docs/readme/stitch.svg" alt="" width="100%">

## 🔧 Behind the scenes

```mermaid
flowchart LR
    B["🌐 Browser<br/>Razor pages, CSS, JavaScript"] --> W["🏛️ HobbyHub<br/>ASP.NET Core MVC, .NET 10"]
    W --> D[("🗄️ SQL Server<br/>39 tables")]
    W --> I["🤖 AI providers<br/>NVIDIA, Groq, OpenRouter"]
    W --> P["💳 JoPACC<br/>CliQ Sandbox"]
    W --> PP["💳 PayPal<br/>Sandbox"]
    W --> M["✉️ Email<br/>SMTP"]
    B --> O["🗺️ OpenFreeMap<br/>maps"]
    W --> G["📍 Nominatim<br/>more places"]
```

| Layer | Built with |
|---|---|
| 🏛️ Web | ASP.NET Core MVC on .NET 10, Razor views, an Admin area, JSON endpoints |
| 🗄️ Data | Entity Framework Core (Code First, 21 migrations), SQL Server |
| 🔐 Accounts | ASP.NET Core Identity with Member, Organizer and Admin roles, email confirmation, lockout |
| 🎨 Interface | HTML, CSS and plain JavaScript, light and dark themes, English and Arabic |
| 🗺️ Maps | MapLibre with OpenFreeMap, a file of 20,000 places in Jordan from OpenStreetMap, no API key |
| ✉️ Email | MailKit |

| Where to look | What is there |
|---|---|
| [`Controllers`](Hobby%20Hub/Hobby%20Hub/Controllers) | Public, member and organizer pages and endpoints |
| [`Areas/Admin`](Hobby%20Hub/Hobby%20Hub/Areas/Admin) | Everything only an admin can do |
| [`Views/Shared/Workspace`](Hobby%20Hub/Hobby%20Hub/Views/Shared/Workspace) | The parts that organizer and admin pages share |
| [`Services`](Hobby%20Hub/Hobby%20Hub/Services) | The rules: booking, payments, publishing, AI, accounts |
| [`Data`](Hobby%20Hub/Hobby%20Hub/Data) | Database context, mapping and migrations |
| [`Tests`](Hobby%20Hub/Tests) | Checks for submissions, payments and practice goals |
| [`ARCHITECTURE.md`](Hobby%20Hub/ARCHITECTURE.md) | How the parts work together |

## 🚀 Open the door

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), SQL Server, and Visual Studio with the ASP.NET and web development workload.

<details>
<summary><b>🧰 First time only</b></summary>

1. Clone the project and open `Hobby Hub/Hobby Hub.slnx` in Visual Studio.

   ```powershell
   git clone https://github.com/MarwaM5/HobbyHub.git
   ```

2. Right-click the **Hobby Hub** web project, choose **Manage User Secrets**, and add your own values. These stay on your computer, outside Git.

   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Server=localhost;Database=HobbyHub;Trusted_Connection=True;TrustServerCertificate=True"
     },
     "AdminBootstrap": {
       "Email": "admin@example.test",
       "Password": "<choose a strong password>"
     },
     "CliqSandbox": {
       "UseLocalDemo": true
     }
   }
   ```

   `UseLocalDemo` lets you try checkout without JoPACC credentials. PayPal appears after you add `PayPalSandbox:ClientId` and `PayPalSandbox:ClientSecret`.

3. In **Package Manager Console**, with **Hobby Hub** as the default project, create the database:

   ```powershell
   Update-Database
   ```

4. From the solution folder (`HobbyHub/Hobby Hub`), create the admin account and the hobby communities:

   ```powershell
   dotnet run --project "Hobby Hub/Hobby Hub.csproj" -- --seed-admin
   dotnet run --project "Hobby Hub/Hobby Hub.csproj" -- --seed-communities
   ```

New accounts confirm their email first, so sign-up needs the `Smtp` settings. Discovery and practice ideas need the `DiscoveryAi` and `JourneyAi` API keys, and Hobi needs `HobiAi:Primary:ApiKey` or Ollama. More in [LOCAL-SETUP.md](Hobby%20Hub/LOCAL-SETUP.md).

</details>

<details>
<summary><b>▶️ Every time</b></summary>

Run the `https` profile in Visual Studio with **Ctrl+F5**, or from the solution folder:

```powershell
dotnet run --project "Hobby Hub/Hobby Hub.csproj" --launch-profile https
```

Then open **https://localhost:7100**.

</details>

<details>
<summary><b>🧪 Run the checks</b></summary>

From the solution folder:

```powershell
dotnet run --project Tests/ActivitySubmission
dotnet run --project Tests/CliqSandbox
dotnet run --project Tests/Journey
dotnet run --project Tests/Hobi
```

They cover submission rules, CliQ requests, amounts and retries, and practice goals. The payment checks that need a database run only when you point them at a separate test database. The [documentation](docs/HobbyHub-Documentation.pdf) lists all 49 test cases with their results.

</details>

<img src="docs/readme/sewn.svg" alt="Every hobby starts with one small try" width="100%">

<p align="center">
  Made in Jordan 🇯🇴 by <b>Marwa Waleed Albadarneh</b><br>as a graduation project at <b>Orange Coding Academy</b>, Cohort 6<br>
  <sub>With thanks to my coaches, Batool Aldalki and Anfal Dherat, and the academy manager, Mohammad Freihat.</sub>
</p>
