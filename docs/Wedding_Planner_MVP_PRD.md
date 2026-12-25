# Wedding Planner — Product Requirements Document

**Version:** 3.0  
**Status:** Product-focused baseline for approval  
**Date:** 24 December 2026

## 1. Product vision and objectives

Build a simple, reliable wedding planning website that gives the couple one private workspace to manage preparations for a single wedding and one shareable invitation page for guests. The first release must be useful for a real Indian wedding, not merely a visual prototype.

Objective: deliver an easy-to-use, mobile-friendly planning website. Focus the first release on essential daily wedding workflows; defer complex collaboration, automation and marketplace functionality.

### Problem and value proposition

- **Problem:** Wedding work is scattered across spreadsheets, notebooks, messaging groups and vendor calls. Owners struggle to know who is responsible, guest attendance by ceremony and money still payable.

- **Value:** A single maintained source of truth for events, tasks, guests, contacts, budgets and payments; a consistent invitation for invited guests.

- **Product owner:** The couple or designated family administrator decides priorities, wedding information, access and publication. The developer owns implementation and testing.

### Product principles

- **Simple first:** Prefer a list, a form and a clear status over complex workflow engines or decorative dashboards.

- **Correct by design:** Define counts, expense calculations, relationships and cancellation behavior before development.

- **Private by default:** Guest contact and financial data remain private. Share only explicitly chosen invitation content.

- **Extensible:** Plan for future growth without adding features that are not needed for this wedding.

### Document scope and revision history

Version 1 outlined the MVP; version 2 added detailed user journeys, business rules, acceptance criteria and technical planning. Version 3 retains the product scope and removes technical design decisions. The separate System Design Document (SDD) will define implementation once this PRD is approved. No new feature is required by this revision.

Reading guide: Sections 2–4 define users, scope and journeys; 5–11 define product behavior; 12–13 cover quality, release acceptance and approval.

## 2. Users, goals and success measures

| **Persona** | **Primary need and MVP access** |
| --- | --- |
| Wedding owner / admin | Plan a wedding, record and update all information, publish invitation. One provisioned login proposed. |
| Family organizer | Be identified as an assignee or point of contact; owner records their updates. No organizer login in P0. |
| Guest | Access the invitation link on mobile, view dates, venues and selected ceremonies. No account or self-service RSVP in P0. |

### Target outcomes and measures

These are proposed launch validation targets, not measured baselines. The owner should verify them during a pilot with representative data.

| **Metric / outcome** | **Target and measurement** |
| --- | --- |
| First-time setup | Owner completes sign-in, wedding setup and first event in 5 minutes without help. |
| Routine entry | Owner adds or updates one task, guest or expense in 60 seconds in a usability test. |
| Event readiness | Each active ceremony shows linked tasks, invitations and expenses; counts reconcile with detail records. |
| Financial accuracy | All scripted budget, advance, refund and cancellation cases reconcile to exact INR amounts. |
| Mobile usability | All P0 flows pass at 360 px and a desktop viewport; no blocking horizontal scrolling on forms. |
| Reliability | No data loss after refresh or restart; restore a backup in staging before launch. |

### Assumptions and limits

- **Wedding size:** Plan for a personal wedding with up to 1,000 guest records, 20 ceremonies, 500 tasks and 500 expenses in launch testing; not a hard user limit.

- **Localization:** INR as the only currency; English UI; Asia/Kolkata display zone by default. Event names and text may include Hindi or other Unicode characters.

- **Connectivity:** Responsive web app with internet access; no native app or offline sync in P0.

- **Collaboration:** One owner account at launch. Family members can be assigned tasks but cannot sign in; reassess if owners need simultaneous independent access.

## 3. MVP scope and prioritization

P0 is required for the first usable release. P1 is a follow-up based on pilot feedback or urgency. P2 remains future work. New P0 items require an explicit scope decision.

| **Epic / priority** | **Included at launch** |
| --- | --- |
| E01 Access & setup (P0) | Owner authentication, wedding setup, update settings, sign out and secure recovery. |
| E02 Dashboard (P0) | Countdown, upcoming events, open/overdue tasks, guest readiness by event, budget and payment totals. |
| E03 Events (P0) | Create custom ceremonies, date/time/venue, simple status and detail view. |
| E04 Organizers (P0) | Contacts, responsibilities, task assignment and event coordination links. |
| E05 Tasks (P0) | Simple list, due dates, priorities, assignee, event, status, filters. |
| E06 Guests (P0) | Household or person, side, party size, event invitations and manually recorded attendance. |
| E07 Vendors (P0) | Contact directory, category, booking status, expense linkage. |
| E08 Expenses (P0) | Budget, cost estimate or agreed cost, manual payments and refunds, totals, category/event filters. |
| E09 Invitation (P0) | One template, preview, publish/unpublish and link sharing. |
| E10 Data & quality (P0) | Saved records, private access, validation, data recovery and basic data export. |

### Prioritized follow-up backlog

| **P1 — next useful features** | **P2 — advanced expansion** |
| --- | --- |
| CSV guest import with preview and duplicate handling; multi-user collaboration / role-based access; reminders; reusable task templates; additional invitation themes; individual invitation links and online RSVP. | Accommodation, transport, gift tracking, seating plans, shopping planner, vendor quotation comparison, document vault, AI assistant, payment gateways, native mobile app, multiple weddings and commercial SaaS. |

Explicit non-goals: sending automated messages, accepting actual money, vendor marketplace, full project-management suite or advanced reporting. No attempt to deliver every wedding-related feature at once.

## 4. User journeys and common UX

### 4.1 Primary planning journey

1.  Sign in and create the wedding with names, main date, city and optional budget.

2.  Create ceremonies; add the venue and event date/time when known.

3.  Add organizer and vendor contacts; assign tasks to available organizers.

4.  Create household or individual guest records; assign guests to ceremonies and record attendance manually.

5.  Enter cost estimates, commit agreed costs, record advances and balances; review dashboard and upcoming dues.

6.  Preview the invitation; select guest-visible events, publish, copy and share the link.

7.  During the wedding, update task and event status, attendance and payments; after the wedding, settle payments and export the records.

### 4.2 Navigation and interaction standards

- **Private navigation:** Dashboard, Events, Tasks, Guests, Organizers, Vendors, Budget & Expenses, Invitation, Settings. Mobile menu and prominent Add actions.

- **Lists:** Search where useful; relevant filters, sortable default order, pagination at 25/50 rows and a clear Reset filters action.

- **Forms:** Required field labels, inline validation, Save and Cancel. Warn before leaving unsaved edits. Prevent duplicate submits and preserve input on errors.

- **Feedback:** Visible loading, empty, success and failure states. Confirm destructive actions; if a linked record cannot be removed, explain which references must be removed.

- **Accessibility:** Keyboard navigation, focus handling, labels, status text not color alone and readable responsive design. Avoid arbitrary popups and decorative clutter.

- **Guest experience:** Public invitation opens directly without sign-in; only selected content, concise event details and optional directions link.

### 4.3 Common business rules

Each private record belongs to the owner’s wedding and must not be visible or editable by unauthorized visitors. Dates use the wedding time zone for comparisons. Required fields are marked \*; example limits below are proposed defaults. Archive records when history matters, restrict deletion when linked, and never silently remove payment or guest history.

## 5. Access, setup and dashboard

### FR-01 Account, onboarding and settings

User story: As the owner, I want to establish my wedding workspace once and return securely so that my information is available throughout planning.

- **Account:** One authorized owner account; no public registration. Secure sign-in, sign-out and documented password recovery. No shared or default credentials.

- **Setup fields:** Partner names\* (1–100 chars each), wedding date\*, city/location (optional), total budget (optional, non-negative, two decimals), wedding time zone (default Asia/Kolkata). Optional photo is entered through invitation management.

- **Behavior:** First login without a wedding opens setup. Save opens the dashboard; existing wedding reopens on later logins. Update settings in place, without discarding planning data.

- **Rules:** Only one active wedding in P0. A past wedding date is permitted for settlement and review. If date changes, countdown recalculates; event and task dates do not move silently.

Acceptance: Signed-out visitor is redirected to sign-in for private pages; a missing name or invalid date/budget is rejected; valid setup persists after logout and re-login. The owner can recover access securely.

### FR-02 Wedding dashboard

User story: As the owner, I want a reliable summary of what needs attention today without manually combining multiple spreadsheets.

| **Widget** | **Definition / behavior** |
| --- | --- |
| Countdown | Wedding date minus today in local calendar days; display Today on date and Completed / N days ago after date. |
| Events | Completed / total non-cancelled events (exclude cancelled from progress); upcoming active events ordered by date/time. |
| Tasks | Done divided by total non-cancelled tasks; 0% when none. Open and overdue counts per FR-05. |
| Guest readiness | Total guest records and planned people separately. Attendance widget uses selected event (default next upcoming); show invited, confirmed, pending and declined seats per FR-06. Never sum people across events as unique wedding guests. |
| Finance | Budget, forecast, committed cost, net paid, outstanding committed and remaining budget per FR-08. Budget not set is distinct from zero. |
| Action list | Next 5 upcoming events, overdue tasks and due/overdue unpaid commitments; links to source filtered lists. Quick-add event, guest, task, expense. |

Acceptance: Changes to any source record recalculate affected widgets on refresh without duplicating counts; empty states show zero or Not set as appropriate. Cancelled events are not upcoming.

## 6. Events and organizers

### FR-03 Event management

User story: As the owner, I want each ceremony to have its own schedule, guest list and expense/task view.

| **Field** | **Validation / default** |
| --- | --- |
| Name\* | 1–100 characters; duplicate names allowed with warning if same date. |
| Date\*, start/end time | Date required; times optional while planning. If end is set, start is required; end must be after start. Support overnight through optional end date. |
| Venue / address | Optional during planning; address, directions URL (HTTPS) and venue notes. Only public fields visible on invitation. |
| Event category | Optional suggested ceremony label; custom name is allowed. |
| Status\* | Planned (default), Completed, Cancelled. |
| Coordinator / notes | Optional lead organizer; private notes (up to 2,000 chars). |

- **Actions:** Create, view, edit, filter by date/status, sort by start date/time. Event details show linked tasks, invitees, costs and lead coordinator.

- **State:** Planned → Completed or Cancelled; reopen with confirmation. Events with dependent records are not hard-deletable; cancel or unlink first.

- **Cancellation:** Exclude cancelled event from upcoming events and event-readiness summaries; hide it from the public invitation. Keep guest, payment and task history. Flag open tasks linked to cancelled events for owner review; no auto-cancel or financial changes.

- **Reschedule:** Event changes do not silently alter linked task due dates or expenses. Warn that related tasks and shared invitation content may need review.

Acceptance: Two ceremonies retain independent links. Cancelling one does not delete its guests, costs or tasks; other events and totals remain correct.

### FR-04 Organizer management

User story: As the owner, I want a clear point of contact and responsibility for each task and ceremony.

- **Fields:** Name\* (1–100), phone (optional), email (optional), relationship/responsibility, side, private notes; Active/Archived.

- **Actions:** Create, search, edit and archive; view assigned tasks and coordinated events. Archived contacts remain in history but cannot receive new assignments.

- **Rules:** No organizer authentication or automatic notifications. One lead coordinator per event and one assignee per task; organizer may own multiple events and tasks.

Acceptance: Assign an active organizer across two ceremonies; archiving preserves existing references and prevents future assignment until restored.

## 7. Tasks and planning

### FR-05 Task planner

User story: As the owner, I want to know what needs to be done, by when, and by whom so that important wedding preparations are not missed.

| **Field** | **Validation and default** |
| --- | --- |
| Title\* | 1–150 characters; descriptive text. |
| Description | Optional, up to 2,000 characters. |
| Event / assignee | Both optional; select active organizer and non-cancelled event for new links, or leave as general wedding task. |
| Due date | Optional; date in wedding time zone. Past dates allowed with warning. |
| Priority\* | Low, Medium (default), High. |
| Status\* | To do (default), In progress, Done, Cancelled. |
| Completion date | Set automatically when state becomes Done; clear if reopened. |

### Task workflow and rules

- **Create and assign:** Add from Dashboard, Tasks or event details. Open the same saved record from each view.

- **State transitions:** To do ↔ In progress; either → Done or Cancelled. Done or Cancelled can be reopened to To do with confirmation. Status updates require a successful save.

- **Overdue:** Due date is before today, status is To do or In progress. Due today is separate. No due date is not overdue.

- **Completion:** Done / (To do + In progress + Done); cancelled tasks excluded. Open = To do + In progress. Tasks linked to cancelled events remain in open/overdue counts until resolved; show a warning.

- **List behavior:** Search titles; filter event, organizer, priority, status and overdue; sort due date (undated last), then priority and title.

- **Deletion:** Confirm removal of a mistakenly created task; completed/cancelled tasks retain history unless owner explicitly deletes them. No dependency graph, subtasks, recurring rules or Kanban required in P0.

### Acceptance examples

- **AC-05-1:** Create “Confirm caterer” due yesterday and assign to an organizer. The task appears in the organizer view and dashboard overdue list.

- **AC-05-2:** Set it Done. Task progress updates, completed timestamp is set and overdue drops by one. Reopening restores the correct overdue count.

- **AC-05-3:** A general task without event or due date is valid. A new assignment to an archived organizer or cancelled event is rejected.

Follow-up: reusable ceremony checklists, reminders, subtasks and visual boards; build after the core status and deadline behavior is stable.

## 8. Guests and event attendance

### FR-06 Guest directory and manual RSVP

User story: As the owner, I need one guest record per household or person, with separate attendance for each ceremony for catering and invitation planning.

| **Field** | **Validation / default** |
| --- | --- |
| Name\* / type | Person or Household. Name 1–150 chars; party size is maximum planned people (positive integer; Person = 1). |
| Phone / email | Optional; phone normalization for search. Duplicate phone/name warns; do not block different people sharing a number. |
| Side / category | Bride, Groom, Common (default); optional relationship/category, e.g. Family, Friend, Colleague. |
| Event invitation | Select one or more non-cancelled events; one invitation per guest record per event; planned seats 1 to party size, defaults to party size. |
| Per-event response | Pending (default), Confirmed, Declined; confirmed seats integer 1 to planned seats if Confirmed, else 0. |
| Invitation delivery | Manual Not sent / Sent per event; independent from response. Private notes optional. |

- **Actions:** Create/edit, search by name/phone, filter side/category/event/response; assign or remove event invitations; edit seats and status; export list or filtered event guest list as CSV.

- **Counts:** Directory people = sum of active guest-record party sizes, each counted once. For event: invited = sum planned seats; confirmed = sum confirmed seats; pending = planned seats for Pending responses; declined = planned seats for Declined plus unconfirmed seats on Confirmed responses. Confirmed + pending + declined = invited.

- **Integrity:** Changing party size or planned seats must not invalidate existing responses. Ask owner to adjust first. Removing an event invitation with a response requires confirmation; never delete the entire guest when uninviting.

- **History:** Archive guest instead of removing history; archived records excluded from active counts, existing event link retained. Do not publish guest identity, contacts or RSVP data.

### Acceptance examples

Household A (4) and B (2) invited to Haldi; A confirms 3, B pending. Haldi: invited 6, confirmed 3, pending 2, declined 1. A also invited to Reception with 4 pending: Reception counts are independent; directory remains 6 planned people. Removing A from Reception does not change Haldi. Invalid counts or duplicate event links are rejected.

P1: CSV import, per-person details, online RSVP and invitation tracking integrations. The owner records responses manually in P0.

## 9. Vendors and expense commitments

### FR-07 Vendor directory

User story: As the owner, I need a dependable contact list and booking status for caterers, venues, photographers, decorators and other vendors.

- **Fields:** Name\*, category\* (suggested or custom), primary contact name, phone/email, quotation amount (optional, INR), status (Shortlisted, Booked, Cancelled), notes.

- **Actions:** Create/edit, search, filter category/status, view related expenses; archive when no longer relevant. A vendor can serve several events via linked expenses.

- **Rules:** Vendor quote is informational; booking does not automatically create an expense. Cancelling a vendor does not cancel or refund linked expenses; flag active commitments for review. Archived vendors remain visible on historical expenses.

Acceptance: Adding a ₹50,000 quotation alone does not change financial totals. Link an explicit expense to the vendor; it is counted only once.

### FR-08A Budget and expense records

User story: As the owner, I want to compare expected spending, actual commitments and outstanding obligations without treating a quote as a payment.

| **Field / state** | **Rule** |
| --- | --- |
| Expense title\*, category\* | Suggested categories Venue, Food, Decor, Photo, Clothing, Gifts, Other; custom categories allowed. |
| Estimate\* / agreed cost | Non-negative INR amounts with max two decimal places; estimate required; agreed cost required for Committed and Closed. |
| Event / vendor | Optional; blank = general wedding expense or no vendor. |
| Due date / notes | Optional next balance due date and private notes. |
| Planned | Estimated only; not payable in dashboard; no payment allowed. |
| Committed | Agreed cost required; payment entries allowed; outstanding calculated. |
| Closed | Net paid equals agreed cost; no outstanding. Reopen to Committed before editing payments. |
| Cancelled | Net paid must be zero; excluded from forecast and commitment totals; history retained. |

Create expense; commit when quote is agreed; adjust agreed amount with validation; record payment(s); close once fully paid. If cancelled after an advance, record refund first; if deposit is forfeited, revise agreed cost to retained cost and close instead. Preserve the expense and payment history. Do not auto-change money when an event or vendor is cancelled.

## 10. Payments, budget calculations and reports

### FR-08B Manual payment ledger

- **Fields:** Expense\*, type Payment or Refund\*, amount\* (positive INR amount to two decimal places), transaction date\*, method (Cash, UPI, Bank, Card, Other), optional reference/notes. No actual transfer of money occurs.

- **Rules:** Net paid = active payments minus active refunds. Reject refunds above net paid, or payments making net paid exceed agreed cost. Adjust agreed cost first if legitimately revised. Future transaction dates rejected.

- **Corrections:** Allow owner to void a mistaken entry with confirmation and reason; retain history. Recalculate totals together; reject a void that would create an invalid net balance. Closed expense must be reopened first.

- **Deletion:** Do not delete expenses with payment history, even if net paid is zero; cancel or close appropriately. Display and calculate money accurately to two decimal places.

### FR-08C Financial summary and filters

| **Metric** | **Definition** |
| --- | --- |
| Budget (B) | Optional owner-entered wedding spending limit. |
| Forecast (F) | Sum estimates for Planned + agreed cost for Committed and Closed; exclude Cancelled. |
| Committed (C) | Sum agreed cost of Committed and Closed expenses. |
| Net paid (P) | Sum valid payment entries minus refunds across all expenses. |
| Outstanding (O) | Sum (agreed cost − net paid) for Committed expenses. Closed and Cancelled contribute zero. |
| Remaining budget | B − F; negative = over budget; Not set if budget absent. |
| Due / overdue | Committed, O per expense \> 0 and due date today / earlier than today. No due date: unpaid, not overdue. |

List and export expenses/payments as CSV; filter category, event, vendor, state and due status. Display totals for filtered results separately from all-wedding budget totals. Wedding-level expenses count once; linked expenses remain included even for cancelled events until resolved.

### Acceptance example (INR)

| **Records** | **Expected result** |
| --- | --- |
| Budget 100,000; planned decor 20,000; committed catering 50,000; catering payment 15,000, refund 2,000. | Forecast 70,000; committed 50,000; paid 13,000; outstanding 37,000; remaining budget 30,000. |
| Record additional 37,000 payment; close catering. | Paid 50,000; outstanding 0; forecast remains 70,000; budget remaining 30,000. |
| Attempt refund 60,000 or delete expense with payments. | Reject and explain; totals unchanged. No duplicate on retried save. |

## 11. Digital invitation and information architecture

### FR-09 Invitation editor and guest page

User story: As the couple, I want a good-looking digital wedding invitation that I can share manually without exposing my private planning data.

- **Content:** One mobile-first template. Display partner names, wedding date, optional cover image, message, selected event display names/dates/times/venues and HTTPS directions link. No private notes or organizer contacts.

- **Owner flow:** Edit, pick events, preview, publish, copy link, unpublish, rotate link if needed. Require at least one eligible event for publication; allow venue TBD.

- **Visibility:** Draft/unpublished link returns not available. When published, selected event details are live; require confirmation before saving public content changes. Cancelled events are hidden immediately. If last selected event becomes unavailable, unpublish and inform owner.

- **Link privacy:** Use a shareable invitation link that is difficult to guess. Do not list invitations publicly; keep them out of search results where possible. Anyone with the link can view and forward it. No guest login, personalized invite, gallery, analytics or guest-submitted RSVP in P0. Rotating link invalidates old URL.

- **Image:** Optional JPEG/PNG/WebP; max 5 MB proposed, reject unsupported types or oversized files with a clear message. No uploaded documents or music in P0.

Acceptance: Preview is owner-only. Guest sees only chosen public event fields after publish; hidden/cancelled events, phone numbers, expenses and tasks never appear. Unpublish blocks access until republished; rotation permanently invalidates the old URL.

### Navigation and screen map

| **Screen group** | **Required screens / actions** |
| --- | --- |
| Sign-in, setup and settings | Sign in, initialize / edit wedding, sign out. |
| Wedding dashboard | Summary, attention list, quick actions. |
| Events and tasks | List, create/edit, event detail, task detail and status. |
| Organizers, guests and vendors | List, details, add/edit, archive; related items. |
| Budget and expenses | Budget summary, list, expense detail and payment form. |
| Invitation editor and guest page | Private editor/preview; public guest-facing page. |

Design: elegant ivory and sage palette; clean admin typography; public invitation uses more decorative but legible typography. Avoid building a separate native app or large template library.

## 12. Non-functional product requirements

### Quality expectations and verification

| **Requirement** | **Target / test** |
| --- | --- |
| NFR-01 Security | Only the authorized owner can view or change private wedding information. Secure sign-in and recovery; prevent unauthorized access and abuse. Test both signed-out and authorized journeys. |
| NFR-02 Performance | Mobile pages should load within 3 seconds under agreed test conditions; list and summary views remain responsive with representative data and 10 concurrent visitors. Detailed engineering targets belong in the SDD. |
| NFR-03 Usability | All core flows work at 360 px mobile width and desktop; keyboard operation, accessible labels, visible errors, readable contrast; test Chrome, Edge and a mobile browser. |
| NFR-04 Reliability | Saved records survive refresh and restart; linked changes stay consistent. Recover from errors without duplicate payments. Daily backup; recover to within the last 24 hours and restore service within 4 hours in a rehearsal. |
| NFR-05 Privacy and retention | Only deliberately shared invitation information is public. Protect guest contacts and spending; only owner can export. CSV exports open safely; owner can unpublish invitation and request export or deletion of wedding records. |
| NFR-06 Supportability | Provide a clear recovery and support process. Service problems can be diagnosed without exposing private details. Verify that release problems can be corrected without loss of planning data. |

### Record integrity and history

- **Consistent relationships:** Records linked to an event, attendee, organizer or vendor must refer to the same wedding. One guest may be invited to several events, but only once per event.

- **History:** Retain dates and responsible user for important changes, including cancellation, archiving and payment corrections; a dedicated audit screen is not included in P0.

- **Accuracy:** Balances and headcounts must agree across the dashboard, individual event and expense or guest list. Failed or repeated saves must not produce inconsistent totals.

Architecture, database selection and schema, API contracts, implementation of access controls, testing tools and deployment decisions will be documented separately.

## 13. Validation, delivery and approval

### Launch acceptance plan

| **Test / trace** | **Release gate** |
| --- | --- |
| T01 FR-01, NFR-01 | Visitors without permission cannot view or change private wedding details; setup and secure recovery are tested. |
| T02 FR-02–05 | Create two events, assign tasks, change dates/status and verify countdown, completion, overdue and cancellation behavior. |
| T03 FR-06 | Household invited to two events; confirm part of one party; verify per-event seats and no duplicate directory count. |
| T04 FR-07–08 | Run advance/payment/refund/void/cancel/close examples; amounts reconcile; reject invalid requests and retry duplicates safely. |
| T05 FR-09 | Preview, publish, forward, cancel selected event, rotate and unpublish; no private information or outdated link access. |
| T06 NFR-02–06 | Mobile/desktop, accessibility, representative performance, safe CSV, saved-record persistence and recovery rehearsal. |

### Milestones and dependencies

| **Milestone** | **Exit criteria** |
| --- | --- |
| M1 Foundation | Approve P0 scope and screen design; sign-in, wedding setup and settings work. T01 passes. |
| M2 Planning | Events, organizers, tasks and guest links. T02/T03 pass; dashboard planning widgets work. |
| M3 Finance + invite | Vendor, expense and payment ledger; public invitation; CSV exports. T04/T05 pass. |
| M4 Release | End-to-end user acceptance testing, quality checks, recovery rehearsal and owner acceptance. T06 passes. |

### Risks and approval decisions

- **Scope creep:** New features enter P1/P2 unless essential to launch. Owner confirms changes against release gates.

- **Adoption / data entry:** If hundreds of existing guest rows need import, promote safe CSV import to P0; otherwise keep manual entry and export.

- **Privacy / stale invitation:** Owner acknowledges link forwarding; verify what guests can see and that unpublishing blocks access.

- **Decisions required:** Confirm account model, manual vs online RSVP, name and dates, INR budget, public invitation/photo consent, CSV import need and deadline.

Approval: Product owner approves the P0 scope and milestone exits. Launch requires all P0 flows to pass with no blocking defects. Timeline, estimates and technical design will be confirmed separately.
