# Backend coverage matrix

Baseline: 35 product routes, grouped below. Website controls run in the browser. Account, Admin, payment, catalog edits and other data mutations are mocks. Backend status is **not started** for every row. Phase 0 verified route loading and selected demo flows. The remaining control-by-control runtime checks are pending.

| Phase / role | Pages and current controls or handoffs | Backend data, behavior and ownership | Acceptance and open decisions |
| --- | --- | --- | --- |
| 4, 11 / public | Home: hero/section links, featured cards → Details, category cards, community links, FAQ and CTA | Read published featured activities and content; Admin owns publication/content | Active featured cards only, correct links, expired cards absent, FAQ/animations preserved |
| 4 / public | Category: category/hobby exploration and navigation to classes | Read category → hobbies and published activities with separate activity category | Unknown category, empty listing, valid detail links |
| 4 / public | Classes intro: browse and account CTAs | Read public listing destinations and keep access rules | Confirm visitor versus member browse visibility |
| 5 / public | Discover intro: entry to Discovery/account paths | Read eligible catalog where shown; preserve guest path | Guest/member handoffs; confirm quiz access |
| 9 / public | Communities intro: browse and account CTAs | Read public community information as allowed | Guest access and empty list |
| 10 / public | Journey intro; AI intro: CTAs into respective member flows | Resolve access using Identity | Guest sign-in return paths |
| 11 / public | About, Privacy, Terms: content, shared navigation/footer | Public read; content updates only if approved | Route and text preservation; confirm which content is editable |
| 11 / public | Contact Us: validation, submit, contact links | Create inquiry with optional authenticated owner; Admin reads and tracks status | Invalid inputs, duplicate submit, saved inbox entry; agree notification triggers |
| 6 / public | Submit an activity: organizer/contact, fee estimate, schedule, delivery mode, image, payout fields and submission | Organizer → requests; validate dates and input; private review; reference negotiated terms and activity | Invalid dates/contact, upload, duplicate, wrong payout method, no public listing on submit |
| 3 / guest | Login: validation, visibility toggle, forgot-password dialog, dashboard handoff; Signup: strength/confirmation, terms, submit and login link | Identity credentials/roles/status and profile link; SMTP tokens for agreed email flows | Confirmation, invalid/locked account, expired reset, antiforgery; agree signup and email behavior |
| 3–4 / member | Dashboard: Discovery, Classes, Journey, recent activity and account menu | Owner-scoped activity and navigation; logout through Identity | Correct destinations, empty history, cross-user access denied |
| 4, 8 / member | Profile: edit name/email/photo, saved hobbies and enrollments → Details/Live Session | Owner profile, saved-hobby join and enrollment history; authorized media | Invalid edits, duplicate save, private access; agree email change flow |
| 5 / member | Discovery flow and quiz: start, answer, back, continue, results, save, review, restart, Profile and Explore classes | Scoped quiz session if approved; validated eligible hobby IDs; saving belongs to member; activity lookup from database | Empty/weak evidence, invalid IDs, timeout, changed eligibility; decide history and limits |
| 4 / public and member | Classes browse: category filters, search, clear, activity cards → Details | Read listings eligible for viewer; preserve activity category and publication rules | Match/empty results, expired/unpublished rows, correct filters |
| 4, 7–8 / public and member | Classes Details: booking/checkout, venue or online info, existing enrollment handoffs | Read activity/session; check window, capacity and member enrollment | Free/paid, sold-out, closed, already enrolled, missing venue; decide late payment policy |
| 7B / member | Checkout: summary, demo form, confirm, Profile/Details links | Enrollment → payment attempts, price agreement, reservation, provider status | Duplicate checkout, pending/fail/expiry, amount mismatch, last-seat concurrency |
| 8 / member | Live Session: eligible Join link and Contact Us fallback | Read participant-owned enrollment and protected organizer link | Unauthorized viewer, missing link, retained enrollment after listing closes |
| 9 / member | Communities browse and Community Feed: search/filter, open, join/leave, compose, reactions | Hobby → communities → posts; member-owned membership/posts/reactions | Duplicate reactions, invalid post, unauthorized edits, moderated posts |
| 10 / member | My Journey: goal list/open/create and generator handoff; New Goal: hobby picker, fields and milestones | Member-owned goals → milestones; validate catalog ID and save together | Unknown hobby, invalid duration, partial save, another member’s goal |
| 10 / member | Goal Details: milestones, notes, session timer/start/pause/extend/end, edit remaining plan | Member-owned notes/sessions; derive progress and preserve completed work | Empty goal, timer expiry, duplicate save, completion and plan changes |
| 10 / member | AI Generator: hobby, experience, time/materials, generate/try another/save → Journey | Server-side provider, validated idea; persist only explicit Save in goal transaction | Invalid/timeout output, double-click, ownership; decide provider/fallback |
| 6, 11 / Admin | Dashboard: overview, requests and messages, review and communication actions; Local demo time controls | Authorized reporting and inbox, request decisions and communication history | Correct totals, unauthorized access, pending/declined requests; demo clock limited to development |
| 3 / Admin | Users: listing/filter/detail, create/edit and account status/role controls | Identity authoritative for roles/status; profile linked separately | Prevent unauthorized role changes; decide invitation and account state transitions |
| 4–5 / Admin | Catalog: category/hobby management and Discovery question/options/interest editor | Authoritative category/hobby records; editor compatibility based on Discovery decision | Rename/reclassify/disable reflected in recommendations; preserve references |
| 6–7A / Admin | Activities & Organizers: records, review, offers and acceptance, fees, schedule, publish and feature | Organizer → activity → sessions; request approval/terms and verified invoice collection | Invalid windows, duplicate organizer, revised terms, no bypass of approvals |
| 9 / Admin | Communities: records and moderation | Authorized catalog/membership and post moderation | Invalid/deleted targets, ownership, public visibility after moderation |
| 7 / Admin | Bookings & Money: student bookings, organizer publication fees, organizer payouts and transfer preview/recording | Enrollment/payment attempts, invoices and payouts separate; integer fils and saved agreement terms | Paid/free, verified amount, duplicate transfer/settlement, final session eligibility |
| 11 / Admin | Settings: platform configuration, managed content and fee controls | Authorized settings and content changes; historical agreements retain snapshotted values | Invalid fees, approved content updates, unchanged historical totals |

Shared dependency across product routes: navigation and footer, route/query preservation, responsive menus, focus/keyboard behavior, asset paths and animation lifecycle. Login and Signup preserve their distinct shell. Static and dynamically generated controls are indexed in FRONTEND-CONTROLS.md. The index is a code inventory and needs runtime reconciliation before claiming exhaustive control coverage.

## Follow-up after Phase 6 acceptance

- Audit phone fields across the site. Agree on consistent validation, input behavior and error messages for the same kind of phone number on both the client and server. Review existing saved values and preserve the separate formats accepted for CliQ aliases, email addresses and IBANs.
- Review Admin's **Edit activity details** against the original frontend. Clarify where it is available, which fields it edits, and that saving a draft does not contact the organizer. Verify that changes to agreed terms require a newly shared offer and a recorded reply to that version.
- Reproduce the Admin **Save draft** button that appears to do nothing in the Phase 6 workflow. Verify submission, visible feedback, and that the draft persists and reopens correctly.

## Follow-up: Visual Studio Debug exits during profile photo save

Marwa reproduced a connection refusal after saving a profile photo while running under the Visual Studio debugger. The Debug output ends with completed EF Core profile queries followed by `Hobby Hub.exe` exiting with `4294967295 (0xffffffff)`. The supplied log contains no exception. Running without debugging succeeded with the same image. The Visual Studio build also saved and served that image over HTTPS in the isolated test database. After Phase 4, reproduce under the debugger and capture the first exception or the process termination event before choosing a fix.

## Follow-up after Phase 8 acceptance

- Decide how completed activities appear in the member profile after the final scheduled session ends. Review keeping them in My Enrollments, hiding them from the default view, or showing them in a separate History section. Preserve confirmed enrollment records and their payment links. No profile change is approved yet.
