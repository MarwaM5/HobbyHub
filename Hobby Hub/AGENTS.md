# HobbyHub contributor instructions

- Implement only decisions Marwa has approved. If the approved references disagree or leave a product, schema, or workflow decision open, ask Marwa before implementing that decision. Continue any independent work already approved.

- Read FRONTEND-MIGRATION.md and PHASE-2-SCHEMA-REVIEW.md before changing application behavior or the database design. Use BACKEND-COVERAGE.md for feature and test coverage.
- Before implementing or changing a feature, inspect the existing frontend and trace its full flow, including guest and signed-in actions, prompts, redirects, and where the user resumes. Preserve the approved behavior across pages.
- Before touching UI, review the existing HobbyHub frontend for that exact page and flow. Reuse its approved layouts, templates, components, CSS classes, assets, and responsive breakpoints when connecting backend behavior.
- Preserve the approved design and responsive behavior, including forms, dialogs, spacing, and mobile layouts. Check affected UI in the browser at desktop and mobile widths before calling it complete.
- If the backend work needs a visible design, layout, component, or responsive change, describe the specific change to Marwa and wait for her approval before implementing it. Continue any independent backend work already approved.
- Work in the MVC solution. The original frontend and tender project are read-only references.
- Use ASP.NET Core MVC organized by feature responsibility. Keep persisted entities in Models, input and display models in ViewModels, the context and migrations in Data, and substantial feature logic in Services. Organize Admin controllers, view models, and services by responsibility.
- Use the existing MarwaM5/HobbyHub repository and name feature branches Marwa- followed by the task. Agree on a push or merge before performing it.
- Keep API keys and SMTP credentials in .NET User Secrets locally and out of Git. appsettings.json may contain portable, non-secret defaults. No .env loader is needed.
- EF Core Code First owns the application database. Use Phase 2 SQL and ERD as design references. Marwa writes or approves the model changes and runs Add-Migration and Update-Database herself unless she delegates. Verify the development database target and review the migration before applying it.


## Code Marwa can trace and explain

- Marwa is an intern/junior developer at Orange Coding Academy. Write straightforward C# she can read, trace, and explain during evaluation. Use descriptive names and familiar MVC patterns.
- Keep each method focused and reasonably short. Keep related code together. Prefer simple control flow and an obvious path from the controller to the service or database. Avoid unnecessary layers, abstractions, and advanced patterns.
- Add brief comments where they explain why a decision or rule exists. Let clear names and code explain routine operations.
- Before changing a feature, explain which files will change and how one request moves through them. When Marwa wants to type a step herself, guide her through it and review her code with her.
- Be direct about mistakes, unclear requirements, weak designs, and better alternatives. Explain the evidence and trade-off. Never report a guess or an unverified behavior as a successful result.

## Verify every implementation step

- Run a build, relevant unit tests, and an actual test through the feature's normal entry point. Add relevant unit tests for new or changed business rules. Exercise the UI, API, database, or inbox as appropriate.
- Report each check and its result. Explain what could not run or does not apply. Review the result with Marwa before accepting the step and moving on.

## Project decisions to carry forward

- Keep development demo data separate from the baseline catalog. Verify repeatable seeding preserves Admin edits. Archive catalog records referenced by member or payment history.
- Keep Discovery and Journey AI provider settings separate, with server-side credentials and a tested fallback for each. Preserve the agreed usage budget and validation. Use the phase documentation for detailed behavior.
- Use the academy's JoPACC CliQ Sandbox for the required paid checkout integration. PayPal Sandbox is the approved second way to pay, next to CliQ. Keep any local demo fallback clearly labeled. Preserve separate enrollment, publication fee, and payout records.
- Keep the member login email read-only on Profile. A future admin email change must verify ownership of the new address.
- Discovery must read the active SQL hobby catalog and reject archived hobbies and hobbies in archived categories.
