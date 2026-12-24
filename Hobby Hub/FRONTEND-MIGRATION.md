# HobbyHub frontend migration

Open the solution in Visual Studio and run the **Hobby Hub** web project, or run the following command from the solution folder with the .NET 10 SDK.

~~~powershell
dotnet run --project '.\Hobby Hub\Hobby Hub.csproj'
~~~

The app redirects its root to the original Home URL and preserves query parameters. Each former HTML product URL is now served by the corresponding GET action and Razor view. The original URL depth keeps relative links and assets working. Product views retain their complete document markup and use the existing JavaScript shell. CSS, JavaScript, and media keep their original directories in wwwroot. The three standalone animation prototypes are outside the product routes. Their runtime assets are included.

| Pages | Controller and view folder |
| --- | --- |
| Home, About, Contact, Submit an activity, Privacy, Terms, introductory Discover, Classes, Communities, Journey and Ideas, Category | Public |
| Login, Signup | AccountDemo |
| Dashboard, Profile | Member |
| Discovery flow and quiz | Discovery |
| Classes browse, details, checkout and live session | Classes |
| Communities browse and community feed | Communities |
| My Journey, new goal, goal details and idea generator | Journey |
| Dashboard, Users, Catalog, Activities, Communities, Payments and Settings | Areas/Admin, Pages |

The supplied Individual Accounts configuration, LocalDB template setting and Identity migration files remain in place. The development migration endpoint is disabled for this phase. The product forms, account screens, admin routes, and payment UI still use the frontend demo. Their query parameters and browser state do not provide real authentication, authorization, booking, or payment. Database integration, real Identity flows, live payment, and AI are pending.

The destination uses the local feature branch Marwa-CodeFirstMigration, based on origin/main of the existing HobbyHub repository. Sparse checkout leaves the legacy repository tree outside the destination working folder while preserving its history. The original checkout was read in place, including its local changes. The solution and migration files are local and have not been committed or pushed.

## Verification

- Built and started locally on .NET 10. The supplied dependency graph reported two NuGet advisory warnings for System.Security.Cryptography.Pkcs 9.0.11.
- Opened all 35 product routes in Edge. Their initial HTML matched the source after UTF-8 decoding. The route smoke pass captured no failed asset responses or uncaught JavaScript exceptions.
- Compared source and MVC screenshots for Home, Login, and Signup at 1440 and 390 CSS pixels. The visible layout, art, and typography matched on inspection. Animations were running during capture, so the screenshots show different frames.
- Exercised demo login, the forgot-password modal, member navigation, classes search, the Discovery quiz and answer review, simulated checkout, organizer form validation, admin tabs, and Journey notes and timer. Other scenarios received route and load checks.
- Verified 141 copied asset hashes against the source and confirmed that all 199 original file hashes were unchanged.

## Decision recorded on 2026-12-02

When the hobby activity catalog moves to the database, use the existing JavaScript demo classes, events, and training records as development seed data, including activity types, images, featured flags, and publication and booking windows. Include a reproducible demo date or development schedule so the Featured section can be tested with active listings. Switch Home and Classes to read the catalog from the database, then remove the duplicate activity records from JavaScript after verifying both pages and the booking demo. This is pending database integration.

## Backend implementation instructions

When backend work starts, organize Admin by feature responsibility. Give Users, Activities, and Payments their own controllers and feature-specific view models. Put substantial or shared business logic in services grouped by feature. The existing Admin PagesController serves the migrated frontend views. Keep backend business logic in the corresponding feature.

Apply the same approach throughout HobbyHub. Keep controllers focused on request handling, use view models shaped for each feature, and add services where there is a clear responsibility for them. Preserve the existing design and user flows. Keep related code together and avoid unnecessary splitting or abstraction.

## Backend plan and catalog decision

Use the dependency order in the backend planning handoff. Close the frontend baseline and inventory, agree product and provider decisions starting with Discovery, then audit the supplied SQL/ERD and Identity and agree Code First. Build account/SMTP and authorization foundations, then the catalog, profile and activity read model. Follow with Discovery, organizer intake/publication and the three financial flows, then booking history and attendance. Communities and Journey may proceed once accounts and catalog are ready. Build feature-specific Admin controls alongside each feature, then complete cross-feature reporting and end-to-end verification.

Adopt the existing 6 categories and 31 hobbies as the authoritative initial catalog. Preserve current names and hobby-category relationships. Hobby category and activity category are separate. The server builds the eligible list from the current Admin-managed catalog and validates the returned hobby IDs against it. Display names and categories come from that catalog. Explore classes uses real, currently eligible activity records and their publication/booking rules. The AI must not invent hobbies, categories, classes, availability or match percentages.

Phase 0 is verified for all route responses, copied assets, original hashes and the sampled browser checks above. The full control-by-control interaction review remains open. Phase 1 design decisions are sufficient to start the Phase 2 review. See the latest phase status below. See BACKEND-COVERAGE.md and FRONTEND-CONTROLS.md for the working inventory. Do not start backend implementation or run SQL/migrations before the applicable design review.

### Earlier Discovery design proposal (superseded by latest phase status)

Use approved fixed opening questions and at most two adaptive follow-ups within the same screen flow. Preserve Back, editing, Review and Restart. Treat Skip/Not sure as unknown. On editing, revalidate later branches. Recommend up to three eligible hobbies, with fewer or none when evidence is weak. Use the catalog for names and categories, and resolve activity availability through the real listing service. Start with session-scoped answers and no permanent history. On timeout, keep answers and offer a retry. Keep the current Admin editor for fixed questions and interest mappings pending review of the final flow. Journey AI stays in its own phase and produces practice ideas for a selected hobby. Provider and persistence decisions remain open.

### Current review status

Marwa supplied the reviewed SQL and ERD in Desktop/EVERYTHING/HobbyHub-Reviewed for the Phase 2 audit. Begin with HobbyHub.sql, Relationships.csv, and the relevant ERD diagrams. The shipped frontend configuration sets maxFollowups to 0, although the engine supports up to two. The latest phase status records the approved backend direction.

## Step-by-step implementation with Marwa

Split each phase into small, individually verifiable steps. Before editing, explain the existing behavior, expected outcome, files involved and why the proposed code belongs there. Give Marwa the option to type selected steps herself and review them together. Run a focused check after each change and record what passed and what remains. Use English phase titles and product labels, with explanations in Arabic.

## Verification and review before advancing

At the end of each implementation step or phase, run a build, run relevant unit tests, and exercise the behavior through its real entry point, such as a browser flow or an API request. Report each result and explain any check that does not apply or could not run. Include unit tests for new or changed business logic. Show Marwa the result and review it together before advancing. For design-only steps, review the proposal and use the current app to verify claims about existing behavior.

The remaining Phase 0 demo and visual checks are deferred and remain tracked in BACKEND-COVERAGE.md. Phase 1 can begin with Discovery design while those checks are open.

## Discovery results acceptance criteria

Preserve the existing result cards and controls in Phase 5. Each recommended catalog hobby shows its description and category, Why this suggestion? tied to actual answers, existing preference-fit and budget guidance where applicable, and the expandable A possible first step with What you may need. Show Before a no-spend first try on result cards only when the member chose the no-spend budget option. Explain access to equipment, a place or other people without implying the hobby always costs nothing. Preserve Save hobby / Saved including toggling and reflecting the change in Profile, View my profile, Explore classes, Review my answers, Start again and Back to discovery. In the backend, Save hobby persists the change for the signed-in member. Retain the existing uncertainty and empty-result states. The question sequence and AI provider remain open.

### Updated Discovery direction

The AI generates all question wording, answer options, and recommendation explanations. Use the 6-category, 31-hobby catalog and preserve the knowledge behind the existing 17 interest prompts and 6 practical-fit dimensions as reference inputs. Follow a consistent opening and adapt later questions to answers and plausible catalog hobbies. Each question should have a traceable purpose tied to interest, a distinction between plausible hobbies, or a practical constraint. Ground factual distinctions in reviewed catalog profiles with credible source links where available. A six-question cap was rejected. Determine stopping criteria and a sensible upper limit after testing representative and ambiguous profiles. Hosted API is the chosen direction; NVIDIA is the first provider candidate to verify. These decisions supersede the earlier fixed-question proposal.

### Discovery coverage and request budget

Marwa clarified that coverage belongs across the interest section, not inside one oversized opening question. The quiz must cover all 31 hobbies across the six-category catalog and use a defined question and API request budget. Results can include hobbies from different categories, according to the same ranking rules for all candidates. Keep the practical-fit dimensions for time, schedule, budget, location, social participation and competition. The current browser baseline has 17 interest prompts and 6 practical-fit questions, with 0/2/4/null interest scoring and a shared cross-category ranking.

Proposed for the next controlled test: generate and review the shared question set with AI ahead of sessions, retain coverage mappings and scoring rules, and reserve live generation for up to two useful follow-ups plus one batch of result explanations. The exact shared question count and follow-up limit are provisional. No runtime code changed.

### Discovery flow clarification

Start with a shared, AI-generated and reviewed interest section that covers all 31 hobbies across the section. Preserve multiple candidate interests across categories. If interest evidence is insufficient, use an early AI-generated follow-up with several concrete activities from different parts of the catalog. Offer “None of these appeal to me” as an exclusive choice in this discovery follow-up. Treat it as rejection of the displayed examples only, then use the remaining follow-up budget to try different examples or a different question. Keep this flow within Discovery. Do not redirect to Browse hobbies when evidence is insufficient. If the budget is exhausted and evidence is still insufficient, show an honest in-quiz outcome with answer review or restart. Select relevant Practical Fit questions from a reviewed bank based on answers and plausible hobbies. After Practical Fit, allow a brief AI-generated follow-up only if an unresolved difference could change the result. The provisional budget is two live follow-ups total across both stages and one batched result-generation request. The model produces recommendation explanations, first steps, requirements and conditional no-spend guidance grounded in validated answers and eligible catalog data. The server owns eligibility, evidence and verification, and actual activity availability comes from HobbyHub. Starting question count and exact scoring are still pending testing.

### NVIDIA API prototype verification (2026-12-03)

A standalone .NET 10 console probe successfully called NVIDIA Hosted API (Nemotron 3 Ultra, reasoning_effort none) with synthetic Discovery answers. Build and local validation self-checks passed. Marwa ran the authenticated request and shared the output: HTTP 200, 24.79 seconds, 176 prompt tokens, 481 completion tokens, 657 total tokens. The returned JSON passed validation and included photography, coffeeBrewing, and tennis from the four-ID test catalog. These figures are for one result call using the miniature test catalog. No key was added to the repository.

Technical spike passed. Before Phase 5 integration, tighten output quality: unconfirmed camera access and coffee supplies must remain conditional in every section, first steps must work with a beginner's confirmed equipment, and a paid booking or an unconfirmed practice wall must not be implied. Measure latency and tokens with the real catalog and task prompts. The live AI call remains separate from the existing website and database work.

### Phase 5 API fallback

Configure a primary and a backup hosted AI endpoint with separate server-side credentials and the same validated Discovery response contract. Prefer an independent provider for coverage of NVIDIA-wide outages. A second key on the same provider can help with credential-specific failures, but can share quota and availability limits. Respect provider retry and quota rules. Set a bounded timeout and allow at most one automatic fallback per eligible failure, within the session request budget. If both fail, preserve the answers and show a retry state. Verify primary success, fallback success, and dual failure without exposing credentials. Backup provider and model remain to be selected.

### Accounts and email decisions

The delivery scope includes real self-registration with email confirmation, sign-in, sign-out, and forgot/reset password using ASP.NET Core Identity and SMTP. Keep development-only seeded Member and Admin identities with separate test credentials, so the live signup demonstration can use Marwa's own inbox and existing accounts can cover the remaining demo flows. Never send email to seed addresses. A seeded user can use the app independently of the demo clock.

Marwa requests Admin-provisioned accounts with an emailed temporary password and a forced password change on first sign-in before access to protected pages. Review the previous tender project as a read-only reference. Marwa approved the temporary-password flow. Enforce the password-change gate server-side. Gmail SMTP with MailKit is approved for development and the evaluation demo. Credential setup and actual delivery verification are pending.

### Tender reference review

Reviewed Desktop/Cosmetics-Management-System/Project/TenderSystem read-only. Supplier registration sets EmailConfirmed directly, so HobbyHub self-registration needs its own confirmation-link flow. Reusable references include Identity-based login and lockout, reset links, SMTP email delivery, and Identity role/account seeding. Admin creation calls PasswordService to generate a temporary password, assign a role, send a welcome email, and mark MustChangePassword. Login redirects to onboarding. For HobbyHub, generate the temporary password on the server, send it through SMTP, and enforce MustChangePassword at protected server entry points as well as redirecting after login. Keep the full flow in Phase 3 and verify that direct navigation to a protected route cannot bypass it. No reference project code or credentials were imported.


### Phase 3 implementation and acceptance

- Use ASP.NET Core Identity for self-service Sign up, email confirmation, Login, Logout, and Forgot/Reset Password.
- Use Gmail SMTP with MailKit (smtp.gmail.com, port 587 with STARTTLS). Generate a separate HobbyHub App Password for the authorized sender account, where supported, and store it in .NET User Secrets for local development. Keep credentials out of source control and chat. Use the tender project as a read-only implementation reference.
- For Admin Add User, generate a temporary password on the server and send it in the welcome email. Set MustChangePassword and enforce it before access to protected routes, including direct navigation. After a successful password change, allow normal member access.
- Seed development-only Member and Admin accounts for the live demonstration. These can be used alongside self-registration with Marwa's real inbox. Seed setup sends no external emails. The demo clock remains independent of account setup.
- Verify successful signup/email confirmation, login/logout, reset link and password change, Admin-created temporary password, direct protected route blocking, and delivery failure handling. Run a build, relevant unit tests, and browser/real-inbox checks before advancing. Report what passed and what remains.
### Phase 3 acceptance results (2026-12-04)

- Applied all nine migrations on a fresh isolated SQL Server database. Verified six categories, 31 hobbies and 43 trusted business foreign keys. Repeated the database update after a catalog edit and verified the edit remained. EF Core reported no pending model changes.
- Verified signup validation, retry after simulated SMTP failure, email confirmation and invalid-token rejection, login/logout, password reset and rejection of a used reset link, Admin role checks, and member data isolation with distinct accounts. A separate account could not select another member's profile data through the URL.
- The acceptance run found a direct navigation gap for accounts with a temporary password and an alternate registration route from the Identity template. Updated the change-password gate to cover MVC routes while keeping assets and logout usable. Removed the template account routes after wiring the HobbyHub routes. Reran direct-route tests successfully.
- Marwa separately verified SMTP delivery and the real browser flows, including confirmation and login from a phone through a temporary Cloudflare HTTPS address. The post-fix regression suite used an isolated database and did not send external email.
- Admin Dashboard metrics and the write flows for Discovery, booking, Communities, and Journey belong to later feature work. The Quick Tunnel hostname is temporary. Future email links must use the current public base URL or a stable deployment URL.

### Organizer lifecycle browser verification (2026-12-04)

In an isolated Edge browser context on the local MVC site, submitted a synthetic paid featured Event through Submit an activity, reviewed it in Admin, recorded an accepted offer and a simulated JOD 3.000 publication receipt, then scheduled publication. Used Admin's Demo time (Amman) to verify visibility before and at publication, simulated a JOD 20.000 enrollment, and verified it in Profile and Admin Student bookings. At the configured booking deadline, Classes and Home Featured hid the event while its Profile booking and details remained accessible. Pay organizers was locked before the final session ended and then offered review with JOD 3.000 commission and JOD 17.000 net. Verified the saved wallet method and payout preview. No external email, financial provider or actual transfer was used.

The frontend already permits organizers to set a Booking deadline before the first session, and defaults it to the start of that session. It enforces publication start < booking deadline <= first session start. In the reviewed request flow, Home placement uses the same period when selected. Marwa approved this policy for the backend.


### Approved organizer and publication workflow

- Organizer submits through the existing public Submit an activity form. No organizer account or self-service dashboard is in the current delivery scope. Keep the Organizer record separate from Identity so account linking remains possible later. Submission creates a request for Admin review.
- Admin reviews organizer and activity details, clarifies missing or incorrect information through the organizer's preferred channel (Email, WhatsApp, or Phone), and sends the final offer for confirmation even when the original submission was correct. The current demo supports preparing and copying the offer and updating HobbyHub receiving-account details. Communication remains manual for this scope.
- Include the activity, dates, placement, applicable fees and HobbyHub receiving details in the offer when payment is due. Record the organizer's actual reply (Accepted, Requested changes, or Declined) with channel and a dated reference. Keep acceptance tied to the version of the offer that was sent.
- Changes to agreed publication dates, booking deadline, fees, or Home placement require renewed organizer acceptance before publication. A spelling correction alone does not restart approval.
- For delivery, the organizer pays publication or Home placement fees outside the site. Admin verifies actual receipt and records amount, date, and transfer reference. Zero-fee requests can proceed after acceptance. Schedule only after required acceptance and fee receipt. Keep organizer fees separate from student enrollment payments and organizer payouts.
- The booking deadline defaults to the first session start and can be earlier. Enforce publication start < booking deadline <= first session start. Approved Featured placement uses the same active window as the listing. At the deadline, remove the public Classes and Home cards while keeping existing bookings and details accessible through Profile. The end of the final session is a separate condition for payout eligibility. Use Amman time.
### Updated paid checkout direction

Marwa clarified that JoPACC gave the academy an implementation example for a simulated CliQ payment. Use CliQ as the sole payment method in HobbyHub paid member checkout for this delivery. Remove the existing mock Visa and other payment choices when implementing the CliQ checkout. Keep free enrollment separate. Review the exact academy-provided files before deciding how to integrate the provider code and adapt only the necessary HobbyHub connection points. Do not claim that academy simulation moves actual money. Additional payment simulations may be considered later. Organizer publication fee collection and organizer payout remain separate flows and are not assumed to be covered by this example.

### JoPACC archive verification (2026-12-04)

Reviewed Downloads/Jopacc (2).zip directly without executing its code or invoking the gateway. The academy sample targets a JoPACC development payment-initiation endpoint and shows a JOD DOMESTIC.CLIQ request, a message ID status lookup, and a separate instruction confirmation action. The included checkout UI starts the payment and checks status; it does not call confirmation itself. No API-key authentication was found in the sample outbound service. It uses demo subscription plans, test payment-party details, development-only proxy controllers, and generates a new idempotency key for each request. Preserve the provider protocol and verified test setup. Adapt inputs to HobbyHub-owned enrollments and server-side prices, validate the final status and correlation before confirming a booking, and persist a stable key per logical attempt. Remove the card demo inputs from paid member checkout when connecting CliQ Sandbox. Free enrollment bypasses payment.

The archive does not demonstrate end-to-end organization invoice payments or organizer payouts for HobbyHub. Maintain the approved manually recorded publication-fee flow and existing settlement preview pending separate capability verification and explicit decisions. The reviewed SQL distinguishes EnrollmentPayment, PublicationPayment and OrganizerPayout and relates each transaction to one target. Reconcile method values, provider message and instruction identifiers, and payment-attempt states during Phase 2. No site code was changed.

### JoPACC sandbox connectivity probe

Ran the academy checkout sample in an isolated temp copy against its configured development gateway, omitting optional Swagger dependencies from that temp copy to start the sample. The bundled synthetic checkout POST was sent. The sample HttpClient hit its 30-second timeout and returned local HTTP 500 without a message ID or final payment status. Gateway reachability alone is not payment confirmation. End-to-end CliQ and the three directions remain unverified. Keep the local demo states distinct from sandbox-confirmed transactions. The original ZIP and HobbyHub app code were unchanged.

### Member booking and CliQ demo fallback

For free enrollment, confirm only when an authenticated member is eligible, has no duplicate booking, and a seat is available. Check and allocate capacity atomically on the server. For paid enrollment, reserve a seat atomically when the member submits payment, then show Pending until there is a verified final result. Confirm the enrollment once on sandbox success. Release the hold on definitive failure or according to the agreed expiry policy. After an ambiguous timeout, reconcile the original attempt before retrying or confirming. The hold duration and late-success policy remain open. Test two concurrent requests for the last seat across free and paid paths.

Verify the academy JoPACC CliQ flow via Postman and HobbyHub using sanitized sample data. Marwa reports that a colleague succeeded in Postman. Capture initiation, status and final confirmation evidence. Keep an explicitly labeled CliQ Demo fallback for the evaluation, selectable in a controlled mode. Its outcomes are generated by HobbyHub and never show as provider-confirmed. Do not use demo success to replace an unresolved in-flight sandbox payment. Cancellation and refunds are deferred and remain tracked.

### Required integration for evaluation

Marwa confirmed that using the academy-provided JoPACC CliQ integration is an evaluation requirement. Phase 7 must incorporate the supplied integration and demonstrate a verified end-to-end Sandbox payment for the paid member checkout. The local CliQ Demo is a separately labeled presentation fallback and does not satisfy the JoPACC requirement. Reproduce the academy's working Postman request with test data, verify the final provider state, and verify the same flow through HobbyHub. Use the Sandbox only.

The Phase 7 Sandbox client now builds the academy's JOD initiation request, preserves the same idempotency and end-to-end IDs when retrying a logical attempt, and URL-encodes the provider message ID for a status query. Transport tests passed against a controlled response. A December 6 direct request with synthetic data to the academy's configured development gateway timed out without a provider message ID. No final provider status was observed. Verify the provider's response and correlation fields before confirming enrollments.

On December 6, also built and ran the unmodified academy sample in a temporary directory. Its checkout page returned HTTP 200. Submitting the sample Basic plan through its own checkout endpoint reached the outbound JoPACC call, then returned local HTTP 500 after its configured 30-second HttpClient timeout. No separate API key is used in the academy sample.

The development Checkout now initiates a CliQ Sandbox attempt from its Pay button. Its ten-minute hold is for Sandbox testing only. The request and response references are persisted, repeated clicks reuse the attempt, and an uncorrelated or missing provider response never confirms the enrollment. Late booking confirmation now succeeds only while booking is open and a seat is free. The production hold policy remains open.

Development checkout now defaults to the labeled CliQ Local Demo while testing locally. It records the attempt as Demo, waits about four seconds, and confirms the simulated payment and enrollment together under the activity seat lock. Set CliqSandbox:UseLocalDemo to false in the development configuration to test the academy gateway. An unresolved academy attempt still requires separate verification. The local test does not satisfy the academy gateway acceptance criterion.

### Journey AI scope and browser verification (2026-12-04)

Marwa confirmed that the generated idea should be realistically achievable during the chosen session, based on experience and available tools. The session time defines project scope. Preserve the supportive timer check-in at expiry, optional time extension, and the ability to keep unfinished milestones for a later session.

Verified in the local MVC demo with Photography and a custom 20-minute session: Generate ideas, Try another, Save idea, My Journey card, and View goal produced three checklist milestones and a 20-minute timer. Used browser clock simulation to verify expiry at 00:00, adding five minutes, retaining the checked milestone, ending the session, session summary, and opening the edit form for unfinished milestones only. Progress carried through the in-app Journey back link. Refreshing Goal Details discarded the generated goal and showed a default demo goal because the current handoff is URL/memory-based. In Phase 10, persist the goal, milestone checks, notes and session history per authenticated member. Save the generated goal and ordered milestones together only on Save idea. AI output should give one small concrete outcome and feasible steps for the selected time; follow-up sessions accommodate real progress. The timer and validation belong to HobbyHub.

### Manual Journey goal and notes

Browser-tested Create New Goal for Photography. Suggest with AI currently shows a hardcoded suggested title inline. Use this fills the title field only. Milestones remain user-entered, and Create Goal performs the demo handoff. Verified adding a goal note and seeing it after returning through My Journey. In Phase 10, persist member-owned goals, notes, milestones and session history. Defer deciding exactly how work and notes are presented across views until the Journey UI review. Remove runtime demo data only after replacing and verifying its consumers. Keep approved development seed data separate.

Recommended integration for review: preserve the inline Suggest with AI / Use this interaction and use the same Journey AI service as the full generator, requesting a concise title for the inline form. Apply it only after explicit Use this. Keep manual milestones and the existing Create Goal action. The full generator produces a project and steps. This is a proposed Phase 10 behavior, not an implemented change.

### Journey AI provider decision deferred to Phase 10

Use separate server-side provider configuration and credentials for Journey AI and Discovery. The inline Suggest with AI and full Project Idea Generator are two entry points to the Journey AI feature and may share its service and configuration. Do not reuse the Discovery key for Journey by default. At Phase 10, review quotas and test a suitable hosted API with a separate credential or independently budgeted provider, or benchmark an appropriate local Ollama model. Separate keys do not guarantee separate quotas.

Both Discovery and Journey AI must have a configured and tested fallback. Prefer an independent backup for shared provider outages or quotas. If hosted, store backup credentials server-side. If local, verify availability and performance as a separate endpoint. Keep the member's draft, answers or existing suggestion on failure. The Journey notes/history presentation and exact provider settings remain Phase 10 decisions.


## Phase status and handoff to database review (2026-12-04)

Phase 0 frontend migration is complete. The 35-route and asset baseline, representative responsive comparisons, and browser verification of organizer publication/booking and Journey save/timer/notes are recorded above. Keep remaining full control coverage, responsive/animation comparisons beyond Home/Login/Signup, and unverified Communities and Live Session handoffs in the backlog. Do not report exhaustive Phase 0 acceptance.

Phase 1 decisions are sufficient to enter Phase 2. Discovery uses the existing six categories and 31 hobbies and the reviewed 17-question draft as the starting shared interest bank. Practical Fit uses relevant prepared questions. A shared budget allows up to two live AI follow-ups before or after Practical Fit. The early recovery UI may offer None of these appeal to me and stays inside the quiz. The model, not the MVC ranking code, analyzes answers and selects/orders up to three eligible catalog hobbies. It generates explanations and actionable guidance, with conditional no-spend guidance. Names, categories and descriptions come from the catalog. The server owns checks, availability, budgets and validation. NVIDIA Hosted API was proven for a miniature recommendation request with reasoning_effort none. Full catalog quality, stable persistence policies and the backup provider remain implementation checks/decisions.

Accounts/SMTP, seeded development Member/Admin, organizer review and offer, publication timing and receipts, separate booking/fees/payouts, required CliQ Sandbox checkout with labeled fallback, and Journey goal generation and notes/timer persistence are recorded in the corresponding sections above. Journey has independent provider configuration; final provider, fallback and notes/history presentation are deferred to Phase 10. Payment hold duration, late successes, and proof of JoPACC final statuses remain Phase 7 decisions. Cancellation and refunds are deferred.

Next: Phase 2, using Desktop/EVERYTHING/HobbyHub-Reviewed as the read-only database reference. Produce a keep/change/add/remove audit, a relationship and authorization review, and an Identity/EF Core migration plan. Resolve design issues before changing the schema. Phase 3 starts backend coding. No SQL script or migrations were run.
## Git and local configuration for backend implementation

Use the existing MarwaM5/HobbyHub repository. New working branches begin with Marwa- followed by the task, for example Marwa-CodeFirstMigration. Preserve the frontend migration as a reviewable baseline. Push the feature branch before merging through review. Do not push or merge until explicitly proceeding with that step.

Keep appsettings.json for shareable non-secret settings and a portable development connection default. Use the existing .NET User Secrets support for developer-specific connection strings, SMTP App Passwords, and hosted AI credentials. Use managed secrets or environment variables when deployed. Local .env files remain ignored; no .env loader is needed for the initial ASP.NET Core configuration. Document setup keys and instructions without values. A fresh clone can run non-AI flows after local database setup, and live AI and email require developer-provided credentials or the configured demo environment.

The .NET 10 project already has EF Core SqlServer, Design and Tools 10.0.14, and Program.cs already registers ApplicationDbContext with DefaultConnection. Start with ApplicationUser, UserProfile and EF relationship configuration. Review the transitive PKCS warning before changing package references. Marwa will run Add-Migration and Update-Database in Visual Studio Package Manager Console after review and verification of the development database target.


Local implementation setup: branch renamed to Marwa-CodeFirstMigration. Neither the old nor new branch was present on origin when checked. SQL Server on localhost accepted a read-only Windows-authenticated connection. Choose and verify a named development database before Marwa runs Update-Database.

### Admin payments and settlement

Bookings & Money reads SQL for student bookings and organizer payouts. New receiving accounts use CliQ. HobbyHub requires the account holder, bank or wallet provider, and registered CliQ identifier. Publication fees are recorded from the verified offer receipt and the public listing stays hidden until its Amman publication window. Organizer settlement uses the booked commission and links the included enrollments after the final session. Local simulated payouts have their own Demo receipt and cannot be recorded as actual transfers. The academy provider remains a test sandbox.

### Phase 9 community setup

The existing community tables store the directory, memberships, posts, replies, and Helpful reactions. For a database initialized from a fresh clone, run the MVC project with the --seed-communities argument after applying migrations. The command adds only missing hobby communities and preserves existing edits. New hobbies provision their community in the same catalog save. The optional --seed-community-test-members argument is Development-only and requires Communities:TestMemberPassword in local configuration. The normal signup confirmation flow remains in use.


### Phase 10 Journey runtime

My Journey uses the active SQL catalog for new goals and shows existing goals to their owners. Goal steps, notes, and practice sessions survive refresh. The session clock uses server time, counts active practice only, and never completes a milestone automatically. The original forms and cards use the same CSS.

The full Idea Generator and inline title suggestion read the independent JourneyAi configuration. Default endpoints and models are Groq GPT-OSS 20B and OpenRouter ERNIE 5.5 Flash Preview free. Set JourneyAi:Primary:ApiKey and JourneyAi:Backup:ApiKey in local User Secrets or the deployment secret store. The endpoint and model can also be overridden in configuration. Optional UseJsonObjectMode and ReasoningEffort settings match the selected provider. The endpoint expects HTTPS and an OpenAI-compatible chat-completions response. JourneyAi:RequestsPerMinute defaults to four generation requests per member, counting the full and inline forms together. Each request makes at most one backup call. No Journey AI credential is inherited from Discovery. A generated draft remains in memory for 30 minutes and enters SQL only after Save idea.

The Admin idea templates panel still uses its original demo data. It has no effect on Journey AI. Its retirement is tracked with the Admin settings work.
