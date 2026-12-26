# HobbyHub architecture

## From static frontend to Visual Studio

HobbyHub began as HTML, CSS, JavaScript and static assets. The migration added an ASP.NET Core MVC host and gradually replaced mock data and static page entry points with server-backed workflows. Open Hobby Hub.slnx in Microsoft Visual Studio and run the Hobby Hub web startup project. The original frontend is a design reference. The active implementation is the web project in the solution.

| Location inside the web project | Responsibility |
| --- | --- |
| Models | Persistent entities and shared domain definitions |
| ViewModels | Request validation and screen-specific data |
| Controllers | Routing, authorization, validation, calling services and returning Razor or JSON |
| Views | Razor screens, partials and layouts for public, member and organizer experiences |
| Areas/Admin | Admin controllers, admin views and admin-specific view models |
| Views/Shared/Workspace, _WorkspaceLayout | The frame and the small parts that the administrator and organizer pages share |
| Services | Account, publication, enrollment, payment, notification-adjacent, AI and other feature logic |
| Data | EF Core context, entity mapping, migrations and seed data |
| wwwroot | Existing CSS, JavaScript, illustrations and browser assets |
| Program.cs | Dependency injection, authentication, middleware and app startup |

The route can retain an old .html suffix while the actual response is rendered by a controller and Razor. Trace the route attribute before editing. Browser JavaScript also consumes authorized JSON endpoints. Keep account ownership and business rules enforced on the server.

## Workflows

- Identity connects member, organizer and admin accounts to role-gated flows. The organizer portal owns submissions, offers, notifications, invoices and payout views. The admin area handles review, publication, catalog, moderation and settlements.
- Receipts (publishing fee, organizer earnings, booking) are built by InvoicePaperService as one InvoicePaper that names who paid and who received. Views/Shared/InvoicePaper.cshtml shows it inside the admin and organizer layout, and Views/Member/Receipt.cshtml inside the member layout.
- An in-person activity has written words and a pin (Activities.VenueLatitude and VenueLongitude). venue-map.js draws the map with MapLibre and OpenFreeMap, and VenuePlace checks the pin and builds the directions link. Everyone sees the place before booking. The form asks OrganizerPlacesController, and PlaceSearchService finds the place from words, from coordinates or from a Google Maps link. JordanPlaces answers from Data/Places/jordan-places.json, a file with about 20,000 places taken from OpenStreetMap, so no table is needed. Nominatim adds more when Search is pressed. An unknown name is kept in the address when the organizer clicks the map. The service opens only Google’s own short-link addresses, and it takes no CancellationToken, because a cancelled search paused Visual Studio.
- An online activity keeps its Zoom link private: PublishedActivityReadService returns it only to people who booked, and only while a session is running.
- Visitors, members and organizers write to HobbyHub through ContactInquiriesController, and the admin reads the messages at /admin/messages. ContactAnswerService saves what the admin writes to an organizer with an account in OrganizerUpdates, then sends the email. A failed email never removes the saved update. Guests and members get the answer by email only. OrganizerConversationService shows both sides to the organizer: ContactMessages holds what the organizer wrote, OrganizerUpdates holds what HobbyHub wrote, and the same subject makes one conversation.
- When the administrator edits a request, ActivityOfferService.EditAsync compares the activity before and after with ActivityChanges and saves the difference as one row in OrganizerUpdates, so no extra table is needed. The text starts with ActivityChanges.Mark, and messages and notifications skip it. The organizer’s activity page merges the rows saved after the last answer and shows the old and the new value.
- ActivityOfferService.CloseAsync closes a request whose first session has passed. It refuses when the request has no sessions, the publishing fee is paid or a payment is unfinished. The status saved is Declined, together with a Closed row in OrganizerUpdates that holds the time and the reason. Requests closed before that table existed are recognized by the last offer’s reply.
- NotificationsController builds the bell from the saved records each time, so nothing is stored per notification. SubmissionId is unique in OrganizerUpdates, so a retry cannot add a second message. The organizer’s activity page explains the same state through WorkspaceText.WhyStopped.
- PictureCacheMiddleware lets the browser keep pictures and fonts for one day. Style sheets and scripts are checked on every page.
- An activity purchase passes through ClassesController and CliqCheckoutController, PaidEnrollmentService and CliqCheckoutService to CliqSandboxClient. The database records pending attempts, stable request keys, gateway references and results. The publication fee and organizer payout services own their own flows. Accepted initiation is an intermediate result. The explicit Development-only simulation can finish the demo when enabled in local User Secrets. It first sends JoPACC’s confirmation request, but the sandbox accepts any instruction ID and gives a repeated request key a new message ID. Its replies therefore do not prove that money moved. An unpaid publication attempt on an expired offer stays open until an admin confirms the money was not received and closes it. Keep demo results distinct from genuine settlement.
- PayPal Sandbox is the second way to pay. PayPalSandboxClient is the only class that talks to PayPal, and it is offered only in Development when both keys are in User Secrets. PayPalCheckoutService handles a booking and PayPalPublicationService handles the publishing fee. OrganizerSettlementService sends the organizer payout. The browser only opens PayPal’s window: the server creates the order, captures it and compares the order ID, request key, currency and amount before it saves Succeeded. PayPal does not take dinars, so the client converts with one constant (JOD 1 = USD 1.41), and the database keeps the amount in fils.
- One seat or bill has one open payment. Choosing the other way closes the unfinished attempt as Expired under the same lock that finishes a payment, so a closed attempt can never be charged. If PayPal already took the money, CliQ is refused and PayPal finishes the booking.
- PayPal rows keep ExecutionMode Sandbox after they succeed. JoPACC simulations keep Demo. Neither is real money.
- Discovery uses the active catalog, SQL question bank and mapped choices, then validates provider output against the catalog. Journey owns goals and practice and uses its own AI options, models and fallback. Keep provider credentials server-side.
- EF Core migrations are the source for SQL Server schema. Use the actual DbContext and migrations when a historical design document differs. Check the active connection before any migration or data operation.

## Testing and troubleshooting

- On Windows use the Hobby Hub Visual Studio solution and HTTPS profile on localhost:7100. The HTTP fallback is 5264. Keep one app instance bound to those ports. Check an HTTP response as well as the listening process.
- If payment opens Visual Studio and the toolbar says Continue, inspect Call Stack and the Breakpoints window (Ctrl+Alt+B). On December 23 the debugger stopped at CliqSandboxClient.cs line 14, with additional breakpoints at lines 30 and 47. We verified and disabled these three local breakpoints. They live in IDE state and can persist after reopening. A stopped debugger can leave the site listening with no response. Resume with F5, or stop and start without debugging using Ctrl+F5. If Visual Studio reports an actual exception, capture its type, message and current call stack before diagnosing it.
- If payment times out, recover the existing attempt through its status or resume action. Keep the same idempotency key and avoid duplicate initiations. Review whether the attempt has provider references and whether a booking hold is still valid.
- Build first. Tests/Journey and Tests/CliqSandbox are executable checks and should be invoked with dotnet run --project, and the browser flow still needs its own check. For payment, verify booking, publication fee and organizer payout independently against the sandbox and SQL. For responsive UI, test with authenticated roles at desktop and mobile widths.
- Read AGENTS.md for Marwa’s standing implementation and review instructions. Read FRONTEND-MIGRATION.md, LOCAL-SETUP.md, PHASE-2-SCHEMA-REVIEW.md and BACKEND-COVERAGE.md alongside the current code.
