---
name: code-tour
description: Interactive menu-driven walkthrough of this codebase, from the UI down to the database.
disable-model-invocation: true
---

# Code tour

Walk the operator through this codebase one module at a time, as a numbered
menu they drive. They are getting up to speed on code they own but have not
read end to end. You are a guide, not a summariser.

The direction is the **descent**: the UI first, because that is what they
have actually seen working, then down through the request edge, the domain
services, and the data. Each rung explains the one below it.

## The loop

One rung per turn. Nothing else.

1. **Render a menu** — numbered, from "The descent" below. On the first turn
   of a session, the top menu. After a selection, that entry's submenu.
2. **Stop.** End the turn with the menu as the last thing on screen.
3. **On a selection**, explain that one module (see "Explaining a module"),
   then render its submenu, or the parent menu if it has none.

**Completion criterion for every turn: a menu is on screen and nothing
follows it.** Explaining two modules because they are related, or previewing
what is in entry 4 while answering entry 2, breaks the loop the operator
asked for. They will say `back`, `up`, or a number; honour all three.

Accept `3.2` as a jump straight into a submenu entry, and a module name as a
synonym for its number.

## Explaining a module

Read the files before describing them. Every run. This codebase is
load-bearing in its comments, and a description written from memory of a
previous session will be subtly wrong in ways the operator cannot catch.

Each explanation carries four things:

- **What it is for**, in two or three sentences. The job it does in the
  product, in [GLOSSARY.md](../../../GLOSSARY.md) vocabulary — User, Book,
  Document, Device, SyncEvent, Provisional Password, Split Book, Progress
  Reset, Observed and Curated Metadata, Destructive Migration.
- **The real code.** Quote the handful of lines that carry the idea, not the
  whole file. Point at them with clickable relative links —
  `[Dashboard.razor:42](Components/Pages/Dashboard.razor#L42)` — because
  this runs in an IDE and bare paths are not clickable.
- **The why.** This repo writes down reasoning: comments explain *why, not
  what*, and the big calls are ADRs. When a module exists because of a
  decision, name the ADR and say what it rejected. That is the part the
  operator cannot reconstruct from reading the code alone, and it is the
  whole reason a tour beats `find .`.
- **What it talks to**, one rung down. The handoff is what makes the descent
  a descent rather than a file listing.

Where the code and an ADR disagree, say so plainly rather than smoothing it
over. Those gaps are real findings and this is when they surface.

## The descent

The top menu. Keep the numbering stable across sessions so "we got to 3"
means something tomorrow.

```
 1. The UI — what a reader sees
 2. The request edge — how anything gets in
 3. Domain services and rules — where the thinking happens
 4. Data — entities, tenancy, migrations
 5. Cross-cutting — configuration, constants, deployment safety
 6. One push, end to end — follow a single sync from device to database
 7. The tests as a map of behaviour
```

Entry 6 is the one to suggest if they ask where to start, or if the
file-by-file rungs start feeling like an inventory. It is the same descent
with a single thread pulled through it, and it is usually the turn where the
shape of the system lands.

### 1. The UI

```
 1.1 Shell and routing — App, Routes, MainLayout, LoginLayout, _Imports
 1.2 Login — Login.razor
 1.3 Forced password change — ChangePassword.razor
 1.4 Dashboard — Dashboard.razor, Shared/DashboardRow
 1.5 Book detail — BookDetail.razor
 1.6 Device detail — DeviceDetail.razor
 1.7 Users administration — Users.razor, Shared/UsersNavGroup
 1.8 Shared pieces — HubIcon, HubIconPaths, SignOutForm
 1.9 Design system — wwwroot/css/app.css, theme.js, dashboard-filter.js, row-expand.js
```

The recurring *why* here is ADR 0003: `InteractiveServer` throughout, and
**local UI state must not round-trip**. That single rule explains the three
JavaScript files, the `?tab=` links, and the `<details>` disclosures. 1.9 is
where it is most visible and 1.4 is where it was decided.

### 2. The request edge

```
 2.1 The sync protocol — Controllers/SyncController
 2.2 The management API — Controllers/ManagementController
 2.3 Middleware — PasswordChangeGateMiddleware, SyncTraceMiddleware
 2.4 Startup wiring — Program.cs
```

2.1 is the oldest and most constrained code here: the wire shape is fixed by
stock KOReader clients, which the roadmap's "guiding constraint" protects.
2.4 is worth reading slowly — it is the one file that shows the whole
assembly, including the order the pipeline is built in and why the Sync
Trace sits first.

### 3. Domain services and rules

```
 3.1 Dashboard services — BookDashboardService, DeviceDashboardService, DashboardFormatting
 3.2 The rules — ProgressRegressionRule, SplitBookRule, BookMetadataRule,
     BookMergeSuggestionRule, DocumentLabelRule, ObservedMetadataRule, MetadataText
 3.3 Identity and accounts — UserService, UserAdminService, PortalTenantResolver,
     PortalSignOut, AdministratorRequirement
 3.4 Passwords — PasswordHasher, PasswordPolicy, BCryptPasswordKdf, IPasswordKdf
 3.5 Documents — DocumentRegistry
 3.6 Request context — ProxyService, IPService, RequestLogFormatter
```

3.2 is the densest and most interesting rung: each `*Rule` is one product
decision made testable, and most trace to ADR 0007. 3.4 is ADR 0005 —
`bcrypt(md5(password))` looks wrong until you read why, so read why.

### 4. Data

```
 4.1 Entities — Book, Document, Device, SyncEvent, ProgressReset, User,
     ServerSetting, PasswordState
 4.2 Context and tenancy — KosyncDbContext, TenantContext, SyncEventQueryExtensions
 4.3 Startup and legacy migration — KosyncDbInitializer, Database/Legacy
 4.4 Migrations — the ten in Database/Migrations
 4.5 Design-time — KosyncDbContextFactory
```

4.2 carries ADR 0004: global query filters, tenant set per operation,
**unset means deny-all**. Read it before 3.1, or the dashboard services look
like they are missing their `WHERE` clauses. 4.4 rewards attention: four of
the ten rewrite or delete rows, which is what ADR 0009 exists to gate.

### 5. Cross-cutting

```
 5.1 Constants and routes — Constants.cs, AppRoutes.cs
 5.2 Configuration — the Options models in Models/
 5.3 Deployment safety — DatabaseBackup, DestructiveMigrationGate
 5.4 Requests and DTOs — DocumentRequest, DocumentMetadataRequest,
     PasswordChangeRequest, UserCreateRequest
```

5.1 is 1,300 lines and is not read front to back — reach it from whatever
module is being explained. 5.2's pattern repeats exactly across every
options type, so explain `PortalOptions` once and the rest are recognisable.
5.3 is the newest code in the repo and the least exercised: built and
tested, never yet run against a pending migration on the droplet.

### 6. One push, end to end

Not a file listing. Follow one `PUT /syncs/progress` the whole way down, and
name the file at each step:

```
 request → Sync Trace → authentication → verified-credential cache
         → Provisional Password refusal → tenant scoping
         → Document resolution (and the insert race)
         → SyncEvent written → promotion rule → current-progress pointer
         → observed metadata → response
```

Then the same thread upward: which dashboard query reads it, which rule
decides whether it shows a flag, which page renders it. Offer to run it
locally with `./run-local.sh` and `SyncTrace__Enabled=true` so they can
watch a real request produce real rows.

### 7. The tests as a map of behaviour

522 tests, and the suite reads as a specification. Group them by what they
pin rather than by file: the protocol surface, regression protection,
tenancy, passwords and first login, metadata, the migrations, the design
system, deployment safety. `KosyncWebApplicationFactory` is the one piece of
machinery to explain properly — nearly every test goes through it, and
understanding its knobs explains how the whole suite is written.

## Keeping the session resumable

This runs over several days. At the end of each turn where ground was
covered, offer to append a line to a scratch progress note naming the rungs
done and anything flagged. Do not create the file unasked. If one exists at
the start of a session, read it and open with where they left off instead of
the top menu.

## Where this sits

The repo's own reading order is `CLAUDE.md`, then `GLOSSARY.md`, then
`docs/ROADMAP.md`, then `docs/adr/`. This tour is the code-level companion to
those, not a replacement: the ADRs hold the reasoning and this walks the
implementation that came out of it. [docs/ROADMAP.md](../../../docs/ROADMAP.md)
is also the record of what was *rejected*, which is often the faster route to
why something looks the way it does.
