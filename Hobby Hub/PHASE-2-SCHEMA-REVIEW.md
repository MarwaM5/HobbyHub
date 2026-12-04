# Phase 2 — SQL, ERD & Identity Review

Reference: Desktop/EVERYTHING/HobbyHub-Reviewed (HobbyHub.sql, Relational-Schema.md, Relationships.csv, schema-model.json, and ERD). Compare against the actual MVC project. Update the agreed design artifacts after review, before creating or applying the business migrations. EF Core migrations will own schema creation for the application.

## 2.1 Identity and profile — first review

The coursework Users table mixes profile fields, credentials, role and account state. Eleven tables refer to its integer UserId, covering saved hobbies, communities, goals, bookings, messages and Admin actions. The MVC template already uses ASP.NET Core Identity with a string AspNetUsers.Id and requires a confirmed account.

Approved by Marwa on 2026-12-04:

| Item | Decision | Reason |
| --- | --- | --- |
| Login email, password hash, email confirmation, Member/Admin role, and lockout | Keep in ASP.NET Core Identity | Use a single source for authentication and authorization. Map coursework User to Member. |
| Full name and profile image | Keep in a UserProfiles table | Preserve business profile information and the current profile screen. |
| Integer business user ID | Keep as UserProfiles.UserId | Preserve existing FK shape. Update references and diagrams to point to the profile. |
| Identity link | Add required unique IdentityUserId FK to AspNetUsers.Id | Each profile belongs to exactly one Identity account, including Admin profiles used for audit references. Create both together. |
| Temporary-password requirement and Admin suspension | Track account controls with Identity user | Enforce protected-route access consistently. Treat pending email confirmation as a derived state. |
| Custom Users.Email, PasswordHash and Role | Remove from profile design after approval | Avoid competing credential, email and role sources. |
| Account/profile deletion | Pending review | Check history and audit references before defining delete behavior. |

Existing SQL and the ERD have not been modified yet. No SQL or migrations were run.


## 2.2 Catalog and Discovery — initial findings

- Keep Categories, Hobbies and SavedHobbies. Seed the approved six categories and 31 hobbies from the current frontend catalog while preserving names and category assignments. Use stable catalog identifiers when sending and validating AI results. Review how internal numeric keys and stable slugs are mapped.
- Keep the shared question and option records editable by Admin. The current DiscoveryInterestLinks table links an entire question to a hobby. The approved multi-select draft needs option-level mappings so selecting one activity cannot imply interest in every hobby on the screen. Preserve genuinely shared signals, such as racket play for Tennis and Padel.
- Review legacy numeric score constraints against Yes, No and unknown. The model selects and orders eligible recommendations; historic rules are useful reference evidence. Define the exact option semantics and versioning before revising the SQL.
- Marwa approved keeping quiz answers and recommendations within the active attempt, with separately persisted saved hobbies. Past quiz history is deferred.

Marwa will write the Code First changes and run the migrations herself with step-by-step assistance. Update the agreed SQL, ERD, and related design files in EVERYTHING before that step. No SQL or migrations were run.
### Identity roles and tender reference

HobbyHub defines Member and Admin and enables Identity role services. Seed the role definitions idempotently, assign Member on public registration on the server, and restrict Admin provisioning and Admin routes. Keep organizer records separate. An Organizer role can be introduced later if organizer accounts are approved. Enforce ownership checks separately from roles. The tender project uses ApplicationUser, IdentityRole, an IdentitySeeder, role-protected controllers, and separate linked profiles. Reuse the pattern while keeping HobbyHub's profile relationship and role names.

### 2.2 Proposed catalog and question model

Keep Categories, Hobbies and SavedHobbies. Use numeric foreign keys in SQL and a unique, stable hobby slug for AI requests/results. Populate the approved catalog from the frontend rather than the coursework sample of one category and two hobbies. Deactivation removes eligibility for new recommendations while preserving saved and historical references.

Keep Admin-managed DiscoveryQuestions and DiscoveryOptions. Replace question-level interest links with option-to-hobby links for positive interest evidence. A single option can map to one hobby or to several hobbies with a shared signal. Interpret radio No as explicit rejection of the displayed activity, checkbox nonselection as unknown, and exclusive None as rejection of the displayed options only. Keep practical preference values structured and treat legacy 0/2/4 scores as reference behavior pending exact model review. Review the existing DiscoveryRevision as a way to identify the bank version used in an active attempt. Generated follow-ups are scoped to an attempt.

Approved for launch: keep answers and generated follow-ups during the active quiz so Back and Review work. Persist explicitly saved hobbies in SavedHobbies. Defer permanent quiz history, past answers and past recommendations. No schema changes or migrations have been run.

### 2.2 Baseline and seed decision

Marwa approved the initial catalog and question-bank approach. Seed the six approved categories, 31 hobbies and new approved shared Discovery questions into the database. Do not seed the replaced question bank alongside the new one. Keep development demo records separate from baseline application data. Baseline seeding must be repeatable and preserve Admin edits. Verify fresh setup and a second run against an already updated catalog. Replace the old JavaScript bank after the database-backed Quiz and Admin editor are verified. Discovery answers and generated follow-ups stay scoped to the active attempt. Only explicitly saved hobbies persist for the member. Question wording, option mappings and exact scoring/semantic checks remain Phase 5 verification items.

## 2.3 Activities, booking and payments

Reviewed HobbyHub.sql and Relationships.csv against the verified organizer submission, offer, receipt, publication, checkout, Profile and settlement demos. Proposed changes for review:

| Area | Keep | Change or add |
| --- | --- | --- |
| Organizers and activities | Organizers, Activities, ActivitySessions and private draft/request relationship | Add required Activities.CategoryId FK independent of HobbyId. Keep Featured within the listing period. Use consistent UTC timestamps and Amman presentation. Validate publication start before booking deadline and booking deadline at or before the earliest session in the application transaction. |
| Request and agreement | Preferred contact, response reference, timing, fee snapshots and receiving details | Add versioned offers owned by the request. Keep each issued offer and its reply tied together. Revisions to material terms require fresh acceptance. Link any issued invoice to the accepted offer. |
| Enrollments | Unique UserId/ActivityId, price and commission snapshots, status and hold expiry | Change user FK to UserProfiles. Serialize seat allocation per activity in a short database transaction and count confirmed plus valid held seats. Commit first, then call CliQ. Confirm free bookings directly and paid bookings only after verified success. |
| PaymentTransactions | Separate enrollment/invoice/payout purposes, one linked target per row, unique request key and one successful attempt per target | Add execution mode (Sandbox, LocalDemo or ExternalRecorded), currency, provider message/instruction IDs and status-check timestamp. Reuse request key for the same logical attempt. Keep Unknown for ambiguous results. Sandbox, local demo and external receipt must remain distinguishable. |
| Invoices and organizer settlements | Separate publication charges, one settlement per activity for the initial scope, integer fils, recipient snapshots and approved financial terms | Verify whether one invoice is sufficient after an issued offer revision. Calculate organizer net from confirmed paid enrollments after the last session, retain references/snapshots for the bookings included in the settlement and enforce successful recording once. |

Do not run payment calls inside database transactions. Test two simultaneous requests for the last seat on both the free and paid paths. Hold duration and late success policy remain Phase 7 decisions. Reproduce CliQ Sandbox using the academy sample and Postman. Cancellation/refund and partial settlements are outside the initial scope. No SQL or migrations have been run and the design files under EVERYTHING have not been changed.

### 2.3 approved direction

Marwa approved the proposed activities and payment model, including versioned organizer offers and approval tied to the issued version. The member checkout will use the academy JoPACC CliQ Sandbox as the primary, required integration. Keep the separately labeled local Demo mode as a presentation fallback only. Preserve the payment records and execution-mode distinction for verification and reporting. Remove mock card inputs and options from the member checkout when the CliQ path replaces them. Review related SQL method constraints and demo rows during schema updates. Preserve organizer publication-fee and payout method fields as separate from the member checkout. No schema changes have been applied.

## 2.4 Communities and Journey

| Area | Proposed decision |
| --- | --- |
| Communities | Keep Communities, CommunityMemberships, CommunityPosts and PostReactions. Preserve the initial one-community-per-hobby rule and unique joins/reactions. Use UserProfiles foreign keys. Enforce active membership to post and the current signed-in policy for Helpful. Allow Admin to hide and restore posts without deleting their records. The current feed displays mock reply counts without a reply composer. Marwa confirmed that members must be able to reply to posts, so add persistent CommunityPostReplies and a reply entry point in Phase 9. |
| Journey | Keep Goals, GoalMilestones, GoalNotes and PracticeSessions. Scope every operation to the goal owner. Keep milestone order, completion and timestamps. Derive progress from completed milestones. Keep manual goals possible and preserve completed steps during plan edits. |
| Generator | Remove IdeaTemplates, IdeaTemplateSteps and Goals.SourceTemplateId from the application schema if the confirmed approach is AI-based generation with an independent provider fallback. Existing SQL template and goal insert statements reference those tables and must be revised together. Store only the accepted idea in Goals and GoalMilestones on Save. Keep Source (Manual/Generator). Keep an inline AI-assisted goal Manual if it still follows the manual Create Goal flow. |
| Timer and notes | Keep notes linked to their goal. Persist session duration, active time and state. The demo shows milestone counts at session end. If the delivered history shows those counts for each previous session, snapshot completed/total counts on the session record. Leave the exact notes/history presentation to Phase 10. |

The template tables are distinct from DiscoveryQuestions and DiscoveryOptions. The frontend's current JavaScript templates remain in place until the Generator integration is verified. No SQL scripts or migrations were run.


### Communities replies and retention

Marwa confirmed one community for each approved hobby and permanent threaded discussion. Provision a community for each of the initial 31 hobbies and ensure there is at most one per hobby. Plan community provisioning when Admin creates a hobby. Joined members may ask questions and reply within that community. Add CommunityPostReplies with PostId, AuthorUserId referencing UserProfiles, body, created timestamp, and visibility for moderation. Model direct replies to the original post for the initial scope. Derive visible reply counts from stored records. Leaving a community does not delete prior posts or replies. Admin moderation hides content while keeping its history. Validate that the post is visible, the community is active, and the author is a joined member before posting or replying.
### Community feed visibility and use cases

Posts and replies are shared, persistent discussion in the community feed. Public visitors can see community metadata such as name and description. Require a signed-in, joined member to read the feed, open a thread, post, or reply. Join is immediate with no Admin approval. Enforce membership on direct URLs and APIs. Leaving ends access but retains prior contributions for current members. Admin moderation applies to posts and replies. Members may ask questions, share achievements, meet others, and coordinate an activity in discussion. These interactions are community posts and replies. Private/direct messaging and a separate member activity scheduling feature are outside the current design.

### 2.4 Journey approval

Marwa approved removing IdeaTemplates, IdeaTemplateSteps, and Goals.SourceTemplateId from the revised design and adjusting their SQL seed references and ERD relationships. Retain Goals, GoalMilestones, GoalNotes and PracticeSessions. The app's temporary JavaScript generator data stays until replacement is verified.

## 2.5 Settings and content — initial review

The schema has PlatformSettings, ContentBlocks and ContactMessages. The live Admin settings navigation currently exposes Theme & colors and Website content, including contact fields. The source also contains pricing, placement and idea-template logic; confirm actual UI reachability before any scope decision. Keep platform settings, content and contact records separate. Preserve approved default styles and content. Admin pricing changes apply to future quotes and must preserve agreed offer/booking snapshots. Map the settings updater to UserProfiles, and keep organizer receiving settings separate from payout recipients. Review which public fields and existing controls need persistence before updating all schema artifacts.

### 2.5 Current Admin controls verified in source

Theme & colors renders theme tokens, category tints, default commission, publication tariffs and the HobbyHub receiving account. Website content renders editable content/image references, a link to manage Featured placements, FAQ controls, contact information, and an actual Idea templates panel. Retire the template editor when its two tables and the JavaScript template source are replaced by Journey AI. Keep existing public design defaults.

Approved policy: the Settings frontend offers an editable default commission, but the organizer workflow currently hardcodes 15 percent for several request and quote paths. Recommend initializing the global default to 15 percent and using it for newly prepared offers, then snapshot the agreed rate on each offer and booking. Verify the same rule in organizer copy, Admin quote and checkout. Do not recalculate existing offers, bookings or payouts after settings edits.


### 2.5 Approved public settings behavior

Marwa approved persisting existing Admin-editable theme colors, category tints, website content, images, FAQs, and contact details and reflecting those saved edits on the relevant public pages. Preserve the approved default theme, styles, layouts and motion. Feature-specific and private financial settings are exposed only where required. Member-only community posts and replies remain private to joined members.

Initialize the default commission to 15 percent and read the current configured rate in Submit an activity and its terms and fee preview. Use the same rate when preparing new offers, then snapshot the agreed commission, dates and fees for each version. Do not retroactively recalculate sent/accepted offers, confirmed bookings or settlements. If terms change between form display and submission, disclose the current terms and obtain confirmation before accepting them.

Maintain a consistent HobbyHub visual theme for Home, Featured activity cards and community cards. Reuse existing approved imagery and media fallbacks wherever possible. Review new covers at the actual card aspect ratio and desktop/mobile crop. Use an approved themed fallback when no suitable cover is present. Do not seed or publish arbitrary replacements. Keep upload/storage and exact per-card image controls aligned with the verified frontend.
### Activity artwork on Home and activity details

Marwa approved two artwork sources for activities. The organizer uploads an activity image that is retained and displayed on Activity Details. Home Featured cards use approved HobbyHub artwork keyed by the activity's stable HobbyId, independent of the activity category and the organizer's upload. Use a curated themed fallback when no hobby-specific asset is available. Keep the current Home card styling. Review the available asset set and decide whether to store a curated image reference on the hobby or use an existing asset mapping before revising the SQL. This rule does not replace an organizer-uploaded activity image.

### Home artwork required for new hobbies

When Admin creates a new hobby, require a theme-compatible Home image before saving it. Admin may choose an appropriate curated asset or upload an approved new one. Store the image reference on the hobby. Home Featured activity cards resolve this reference by HobbyId; organizer-uploaded activity artwork remains on the activity and is shown in Activity Details. A themed fallback covers existing legacy entries or unavailable assets. Marwa's space-related hobby was illustrative; it does not expand the initial catalog.

### Approved deletion and archival rule

Marwa approved deleting unused catalog entries only when they have no dependent activity, community content, or member history. Archive referenced hobbies and exclude them from new browsing, Discovery eligibility, and activity submission. Retain references needed by previous bookings, saved goals and community history. Avoid cascading destructive deletes from the catalog into member or financial records.

## Before editing EVERYTHING — schema change inventory

Static check of the current coursework package: 28 CREATE TABLE statements and 37 foreign keys. All 37 match Relationships.csv and schema-model.json. All named parent tables and referenced columns exist. ContentBlocks is the only table with no foreign-key edges. Its public content responsibility is legitimate. Add optional UpdatedByUserId and UpdatedAt for Admin-authored changes; default seeded content may have no author. No future-design SQL has been executed. Verification.txt records the earlier coursework version only.

- Replace custom Users with UserProfiles plus the existing framework-owned ASP.NET Core Identity model. Preserve integer domain foreign keys; link each profile to one unique Identity account. Remove duplicated credentials/email/role columns and retarget all 11 references.
- Remove IdeaTemplates, IdeaTemplateSteps, Goals.SourceTemplateId, and obsolete seed/reference rows.
- Replace DiscoveryInterestLinks with DiscoveryOptionHobbies joining DiscoveryOptions and Hobbies. Keep the question bank. Omit permanent Discovery attempts/history for launch.
- Add CommunityPostReplies linked to CommunityPosts and UserProfiles. Keep the one-community-per-hobby constraint and membership-gated reading and writing.
- Add ActivityOffers tied to ActivityRequests with versioned terms and acceptance tied to an exact version; invoices link to the approved offer. Validate that invoice and offer refer to the same activity.
- Add OrganizerPayoutEnrollments to preserve exactly which paid enrollments are included in each payout. Enforce no duplicate settlement of an enrollment and check payout/enrollment activity consistency. Retain existing three payment roots and the constraint that each payment attempt has exactly one owner.
- Add Activities.CategoryId linked to Categories, a themed Home image reference on Hobbies, and payment provider IDs and execution source on PaymentTransactions. Keep activity cover references separate.
- Retain the remaining business tables. No cascade delete into member records, posts or financial history when archiving a catalog item.
- Validate unique targets, matching FK types, optionality/cardinality, composite constraints where needed, seed dependencies, and all ERD/interactive documentation references after editing. Last-seat concurrency, offer approval, membership and provider verification require application tests.

Marwa requested to see this inventory before any edit to EVERYTHING. Keep the source package unchanged until this review is presented.

### Content tracking approval

Marwa approved keeping ContentBlocks with a unique BlockKey, UpdatedAt, and an optional UpdatedByUserId reference to UserProfiles. Seeded content may have no editor. ContentBlocks is a website content table. UpdatedAt and UpdatedByUserId are latest-edit metadata. A future independent audit feature may record changes to ContentBlocks and other entities in its own table or tables. Audit history and audit tables are out of current scope. The reviewed change inventory is the basis for the next SQL and ERD revision.

## Phase 2 revised package delivered

Updated the SQL, color-coded interactive documentation, nine SVG ERDs, relationship CSV, reference JSON, read-only example queries, and study guide in Desktop/EVERYTHING/HobbyHub-Reviewed. The package identifies 29 business tables and one external ASP.NET Core Identity reference. Validated 44 foreign keys and 66 CHECK constraints in an isolated SQL Server LocalDB database with an Identity key stub. The existing HobbyHub project, database, and migration files were not changed. Marwa will create the Code First models and run migrations step by step beginning in Phase 3.

### Final invoice normalization

Removed the duplicate Invoices.ActivityId foreign key and its unique constraint. Invoices reach the activity through OfferId -> ActivityOffers.RequestId -> ActivityRequests.ActivityId. DueAt stays nullable. Updated the package SQL, review query, relational documentation, CSV, interactive data and SVG diagrams together. The final package has 43 verified relationships. Tested on a fresh isolated LocalDB database with a synthetic invoice and a null due date.
