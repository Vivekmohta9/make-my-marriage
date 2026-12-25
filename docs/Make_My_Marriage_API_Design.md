# Make My Marriage — API Design Document (ADD)

| Document control | Value |
| --- | --- |
| Version | 1.0 |
| Date | 24 December 2026 |
| Status | Proposed implementation contract baseline |
| Product | [PRD v3.0](https://chatgpt.com/library?file_id=libfile_fde3_f-46af76bcb4688191a0071bb09ef69407_52f3b55b75f881919bcccdc1da0ac421&account_id=personal) |
| Architecture | [SDD v1.0](https://chatgpt.com/library?file_id=libfile_fde3_f-bbd5ac4307c081919f31e862e46c5a36_52f3b55b75f881919bcccdc1da0ac421&account_id=personal) |
| Database | [Database Design v1.0](https://chatgpt.com/library?file_id=libfile_fde3_f-f8624399f6f48191ba855644ec06d6ca_52f3b55b75f881919bcccdc1da0ac421&account_id=personal) |
| Stack | ASP.NET Core 10 REST API, Angular, MongoDB Atlas M0 |
| Hosting | Vercel + Render, personal hosted test |

This document defines API behavior and typed contracts for approved P0 features. It excludes database schema design, UI design and infrastructure configuration already covered elsewhere. This is a design, not a generated OpenAPI file or implemented, deployed or tested service.

## 1. Contract standards

- Base path /api/v1; **W = /api/v1/weddings/{weddingId}** throughout route tables. All paths under W are owner-only, not public.
- Angular uses same-origin relative paths forwarded by Vercel to Render (Angular local proxy in development). Do not hardcode host URLs. HTTPS in hosted environments.
- JSON UTF-8, camelCase. Identifiers are opaque strings (24-char lowercase hex ObjectId for root IDs; UUID for paymentId and idempotency keys). No BSON/Extended JSON, internal identity, token, hash or stamp fields.
- Dates YYYY-MM-DD (wedding-local calendar); optional time HH:mm; timestamps ISO 8601 UTC. Money integer paise, INR only, Int64 within JS-safe bounds; null budget differs from zero. Enums match DDD spelling.
- DTO notation below: ? = optional/nullable; int = integer, bool = boolean. String field bounds and business constraints follow DDD. Reject unknown writable properties, invalid type/format, enum, ID, overlong strings and unintended state changes.
- PUT replaces editable fields only: required fields mandatory, omitted optional fields cleared or defaulted according to DTO. Never update immutable ID, owner, wedding, version, audit timestamps, ledger or status via generic binding. Separate actions for state changes.
- Responses contain explicit DTOs, not persistence entities. All private and revocable public responses use Cache-Control: no-store. Public pages have separate response models.
- Additive response fields compatible in v1; breaking contract requires new major. Generate OpenAPI from controllers during implementation; development-only or restricted documentation.

### 1.1 Request headers and status codes

| Header | Rule |
| --- | --- |
| Content-Type | application/json; multipart/form-data for cover; form-urlencoded for top-level Google start |
| Cookie | Secure HttpOnly ASP.NET Core session; browser-managed |
| X-XSRF-TOKEN | Required on JSON/multipart mutations including login/logout |
| X-Expected-Version | Positive root document version on any existing wedding resource mutation, including embedded entries |
| Idempotency-Key | UUID per wedding-scoped write except first setup. Identical key only for identical retry. |
| X-Request-Id | Server returns generated/validated correlation ID |

| Status | Meaning |
| --- | --- |
| 200 | Read, successful update/action/delete receipt or replay |
| 201 | New root resource created; Location points to resource |
| 204 | Auth logout/password change, no body |
| 400 | MALFORMED_REQUEST, VALIDATION_FAILED, INVALID_FILTER |
| 401 | AUTH_REQUIRED or INVALID_CREDENTIALS (generic) |
| 403 | FORBIDDEN, CSRF_INVALID |
| 404 | NOT_FOUND, WEDDING_NOT_SETUP, INVITATION_UNAVAILABLE |
| 409 | VERSION_CONFLICT, IDEMPOTENCY_KEY_REUSED, DUPLICATE_EVENT_INVITATION, LINKED_RECORDS, INVALID_STATE, CONFIRMATION_REQUIRED |
| 413/415 | FILE_TOO_LARGE / UNSUPPORTED_MEDIA_TYPE |
| 422 | BUSINESS_RULE_VIOLATION or specific rule error |
| 428 | VERSION_REQUIRED |
| 429 | RATE_LIMITED (Retry-After if available) |
| 500/503 | INTERNAL_ERROR / SERVICE_UNAVAILABLE |

Unauthenticated private queries return 401, not HTML login redirects (ASP.NET Core 10 cookie API behavior [R1]); authenticated unauthorized action 403. Scope every wedding/resource lookup by owner and wedding; foreign/missing resources return 404 to avoid existence disclosure. Explicit Google navigation routes are exceptions. Configure all API errors as Problem Details (no stack traces).

```json
{
  "type":"about:blank",
  "title":"Business rule violated",
  "status":422,
  "code":"REFUND_EXCEEDS_NET_PAID",
  "detail":"The refund exceeds the current net paid amount.",
  "traceId":"example-request-id",
  "errors":{"amountPaise":["Amount must not exceed net paid."]}
}
```

Field error dictionary optional for global errors. Invalid field type/format 400; valid typed but invalid business value 422. Concurrent revision/state conflict 409. For proxy timeout or non-JSON cold-start response, Angular shows service unavailable and preserves form input instead of exposing raw proxy content.

### 1.2 Concurrency and mutation receipt

Every wedding write returns a minimal receipt, instead of duplicating large resource state:

```json
{
  "resourceId":"64a000000000000000000005",
  "version":3,
  "outcome":"Updated",
  "operationId":"87bf4008-da02-4bcf-a4c9-e114d3c4d91a"
}
```

Outcome Created/Updated/Deleted/Unchanged. Version new primary root version; null for hard delete. operationId echoes Idempotency-Key (null for initial setup). For embedded attendance/payment mutation resourceId is guest/expense root, not child. Fetch latest detail/affected summaries after receipt. Create 201; embedded additions and actions 200. Initial setup 201 first time; 200 Unchanged existing owner wedding, never overwrite stored settings.

- GET root returns version. Existing mutation requires X-Expected-Version; missing 428, stale 409. Refresh and reconcile before new request/key; no silent last-write-wins.
- Authorize first, consult DDD commandReceipts before stale-version check. Identical fingerprint (canonical body, route/action, version, query, file hash) and key: replay 200, Idempotency-Replayed: true, original receipt; different fingerprint: 409. A deleted resource is not re-created by old retry. Read current data separately.
- Correlated transaction persists mutation, audit and receipt together. Retry uncertain payment request with same key and same body/version. Never make a new payment key after unknown outcome. Auth operations are not wedding command receipts. 
- Confirm destructive, terminal-state/reopen and live-public-content operations explicitly. Missing/false confirmation returns 409. Confirmation does not bypass auth.

### 1.3 Lists and filters

All paged private lists accept page (>=1, default 1), pageSize (25/50, default 25), sort (allowlisted field; minus prefix for descending), plus route-specific filters. Search q trimmed max 150; literal case-insensitive name/title and normalized phone where stated. Filters AND together, invalid values 400. Directory archived=active|archived|all (default active); stable id tie-breaker. Return consistent count and page; out-of-range page empty. Sort defaults specified per module. No arbitrary database queries/regex.

```json
{"items":[],"page":1,"pageSize":25,"totalCount":0,"totalPages":0}
```

For CSV apply same filters and sort, not pagination. Page<T> denotes above shape with item DTO T. All route tables use standard errors; non-GET W routes require header rules above unless first root creation (no expected version).

## 2. Authentication and owner account (FR-01)

| Method and route | Access and request | Success |
| --- | --- | --- |
| GET /api/v1/auth/csrf | Anonymous or owner, none | 200 CsrfToken; set antiforgery cookies |
| POST /api/v1/auth/login | Anonymous + CSRF, LoginRequest | 200 OwnerSession + session cookie |
| GET /api/v1/auth/me | Owner | 200 OwnerSession |
| POST /api/v1/auth/logout | Owner + CSRF, empty | 204, clear session |
| POST /api/v1/auth/google/start | Anonymous + CSRF, top-level form GoogleStart | 302 Google OIDC |
| POST /api/v1/auth/google/link | Owner + CSRF and current password, form GoogleLink | 302 Google OIDC |
| GET /api/v1/auth/google/callback | OIDC handler, validated code/state/nonce | 302 safe local route |
| POST /api/v1/auth/change-password | Owner + CSRF, PasswordChange | 204, revoke prior sessions |
| GET /api/v1/health/live | Anonymous operational | 200 status healthy |
| GET /api/v1/health/ready | Anonymous operational | 200 healthy or 503 unavailable |

DTOs: CsrfToken {requestToken:string}; LoginRequest {email:string,password:string}; OwnerSession {userId:string,email:string,googleLinked:bool}; GoogleStart {returnPath?:string,__RequestVerificationToken:string}; GoogleLink = GoogleStart + currentPassword:string; PasswordChange {currentPassword:string,newPassword:string}.

Use ASP.NET Core Identity password/lockout validation and one pre-provisioned owner. Cookie authenticated; request token returned in readable XSRF-TOKEN cookie for Angular, separate protected antiforgery cookie. Initialize before login and refresh after identity changes. For Google challenge use top-level form POST with hidden antiforgery token, not AJAX redirect. Verify OIDC issuer, audience, code flow/PKCE, state, nonce, verified identity and existing linked immutable issuer+subject. Link only from reauthenticated owner session with state bound to purpose and owner. Never create account or merge by email alone. Return only allowlisted local paths; generic login error on failure (no provider code/details in URL/logs). Owner recovery/provisioning uses restricted local tool, not public signup/reset email. Occasional re-login after Render restart accepted for test. Health response only {"status":"healthy"} / {"status":"unavailable"}.

```mermaid
sequenceDiagram
    participant B as Browser
    participant A as .NET API
    participant G as Google
    B->>A: GET auth/csrf
    A-->>B: Request token and cookies
    alt Email sign-in
        B->>A: POST login with CSRF
        A->>A: Validate pre-provisioned owner
        A-->>B: Session cookie
    else Google sign-in
        B->>A: Top-level POST google/start
        A-->>B: Redirect to Google
        B->>G: Authorize
        G-->>B: Callback code and state
        B->>A: Google callback
        A->>G: Exchange code server-side
        A->>A: Verify linked owner
        A-->>B: Secure session + local redirect
    end
    B->>A: Refresh CSRF, auth/me, weddings/current
```

## 3. Wedding and dashboard (FR-01/02)

| Method and route | Request | Response |
| --- | --- | --- |
| GET /api/v1/weddings/current | None | WeddingDetail or 404 WEDDING_NOT_SETUP |
| POST /api/v1/weddings | WeddingFields | 201 or existing 200 receipt |
| GET W | None | WeddingDetail |
| PUT W | WeddingFields + confirmPublicChange? (bool) | Receipt |
| GET W/dashboard | eventId? | DashboardSummary |

WeddingFields {partnerOneName,partnerTwoName (1–100 chars),weddingDate,city?,totalBudgetPaise? (non-negative),timeZone? (default Asia/Kolkata, valid IANA)}. WeddingDetail = fields + id,currency ("INR"),version,createdAt,updatedAt. No public wedding delete; documented owner request for full export/erasure through maintenance process, plus CSV self-service. Live name/date changes require confirmation; no silent reschedule.

DashboardSummary {weddingId,localToday,daysRemaining (signed int),events:{completed,totalNonCancelled,upcoming:[{id,name,startDate,startTime?,status}]},tasks:{done,totalNonCancelled,open,overdue,dueToday,completionPercent},guests:{activeRecords,plannedPeople,eventId?,attendance?:AttendanceSummary},finance:FinancialSummary,attention:{overdueTasks:[TaskSummary],dueExpenses:[ExpenseSummary]},asOf}. Next five upcoming, overdue and due attention items, deterministic order. Selected event defaults next upcoming; absent gives null (not zero counts for nonexistent event); cancelled selection returns INVALID_STATE. Derive data consistently from source records, never independent dashboard counters.

AttendanceSummary {invited:int,confirmed:int,pending:int,declined:int}.

## 4. Events (FR-03)

| Method under W | Request/filter | Response |
| --- | --- | --- |
| GET /events | q,status,fromDate,toDate,coordinatorId,sort=name/startDate/status | Page<EventDetail> |
| POST /events | EventFields | 201 receipt |
| GET /events/{eventId} | None | EventDetail |
| PUT /events/{eventId} | EventFields + confirmPublicChange? | Receipt |
| POST /events/{eventId}/status | {status,confirm?:bool} | Receipt |
| DELETE /events/{eventId}?confirm=true | None | Receipt or LINKED_RECORDS |
| GET /events/{eventId}/summary | None | EventSummary |

EventFields {name (1–100),category?,startDate,startTime?,endDate?,endTime?,venueName?,address?,directionsUrl? (HTTPS),venueNotes?,coordinatorId?,notes?}. EventDetail = fields + id,weddingId,status,version,createdAt,updatedAt. Default list startDate/startTime/id ascending; fromDate/toDate inclusive date-only boundaries on startDate. Default status Planned; Planned → Completed/Cancelled; reopen terminal to Planned with confirmation. End after start, overnight supported; name/date duplicates warning only (client can check list advisory; do not block). New coordinator active and same wedding. Cancel hides immediately and unpublishes last eligible invitation, retains related records. Reopen/public change confirm. Block delete if any linked record/history or selected invitation. Changes to schedule do not silently shift other dates.

EventSummary {eventId,taskCounts:{open,done,overdue},attendance:AttendanceSummary,finance:FilteredFinancialTotals,eventCancelled:bool}. Owner can view historical cancelled detail; dashboard excludes cancelled events. Related lists use eventId filters.

## 5. Organizers and tasks (FR-04/05)

| Method under W | Request/filter | Response |
| --- | --- | --- |
| GET /organizers | q,side,archived,sort=name | Page<OrganizerDetail> |
| POST /organizers | OrganizerFields | 201 receipt |
| GET /organizers/{organizerId} | None | OrganizerDetail |
| PUT /organizers/{organizerId} | OrganizerFields | Receipt |
| POST /organizers/{organizerId}/archive | {confirm:true} | Receipt |
| POST /organizers/{organizerId}/restore | {} | Receipt |
| GET /tasks | q,eventId,organizerId,priority,status,due=overdue/today/none,sort=dueDate/priority/title | Page<TaskDetail> |
| POST /tasks | TaskFields | 201 receipt |
| GET /tasks/{taskId} | None | TaskDetail |
| PUT /tasks/{taskId} | TaskFields | Receipt |
| POST /tasks/{taskId}/status | {status,confirm?:bool} | Receipt |
| DELETE /tasks/{taskId}?confirm=true | None | Receipt |

OrganizerFields {name (1–100),phone?,email?,responsibility?,side? (Bride/Groom/Common),notes?}; OrganizerDetail = fields + id,weddingId,isArchived,version,createdAt,updatedAt. Default list name ascending; q searches name and normalized phone. Archived restore before edit/reassign, retain old links. Related events filter coordinatorId and tasks organizerId.

TaskFields {title (1–150),description?,eventId?,assignedOrganizerId?,dueDate?,priority? (Low/Medium default/High)}. TaskDetail = fields + id,weddingId,status,completedAt?,version,createdAt,updatedAt,eventCancelled:bool. TaskSummary {id,title,dueDate?,priority,status,eventCancelled}. Default status Todo; Todo ↔ InProgress, either → Done/Cancelled; reopen to Todo confirmed. Done sets completedAt, reopen clears. General task allowed; new links active organizer/non-cancelled event. Default sort due date (undated last), then high priority first, title/id. Due before wedding-local today and open = overdue. Cancelled-event open tasks remain counted and flagged; deletion confirm and audit.

## 6. Guests and ceremony attendance (FR-06)

| Method under W | Request/filter | Response |
| --- | --- | --- |
| GET /guests | q,side,category,eventId,response,sentStatus,archived,sort=name | Page<GuestDetail> |
| POST /guests | GuestFields | 201 receipt |
| GET /guests/{guestId} | None | GuestDetail |
| PUT /guests/{guestId} | GuestFields | Receipt |
| POST /guests/{guestId}/archive | {confirm:true} | Receipt |
| POST /guests/{guestId}/restore | {} | Receipt |
| POST /guests/{guestId}/invitations | AssignEvents | Receipt |
| PUT /guests/{guestId}/invitations/{eventId} | AttendanceFields | Receipt |
| DELETE /guests/{guestId}/invitations/{eventId}?confirm=true | None | Receipt |
| GET /guests/attendance-summary | eventId required; side/category/q optional | AttendanceSummary |
| GET /guests/export | Same list filters, no paging | CSV |

GuestFields {name (1–150),type:Person/Household,partySize:int,phone?,email?,side? (Bride/Groom/Common default),category?,notes?}. GuestDetail = fields + id,weddingId,isArchived,eventInvitations:[AttendanceDetail],version,createdAt,updatedAt. Default list name; q searches name and normalized phone. Phone/name duplicate warning, not unique. Person partySize=1, Household positive. Archive rather than delete; restore before edit, retains event links. One guest may exist before assignment.

AssignEvents {events:[{eventId,plannedSeats?:int}]}; nonempty unique event IDs, same wedding and not cancelled, planned seats default partySize. Atomic batch add Pending, confirmedSeats=0, NotSent. Duplicate existing or repeated event ID rejects whole request (DUPLICATE_EVENT_INVITATION). AttendanceFields {plannedSeats:int,confirmedSeats:int,response:Pending/Confirmed/Declined,sentStatus:NotSent/Sent,notes?}; AttendanceDetail = fields + eventId,updatedAt. Only existing link updated by PUT; no new assignment to cancelled event, historical corrections allowed. Require confirmed 1..planned if Confirmed, otherwise 0; planned <=partySize. Do not allow reducing capacity below allocations/confirmations. Removing invitation requires confirm, audit historical counts; unrelated entries/guest untouched. Sent independent from response. Response/sent filter requires eventId; match fields in same array element. Public guest self-service excluded.

Example assignment (header version is guest root):

```json
{"events":[{"eventId":"64a000000000000000000004","plannedSeats":4},{"eventId":"64a000000000000000000006","plannedSeats":2}]}
```

Example update of first attendance:

```json
{"plannedSeats":4,"confirmedSeats":3,"response":"Confirmed","sentStatus":"Sent","notes":null}
```

Event contributes invited 4, confirmed 3, pending 0, declined 1. Guest directory counts household partySize once; archive excludes from active totals. Attendance summary requested only non-cancelled event.

## 7. Vendors (FR-07)

| Method under W | Request/filter | Response |
| --- | --- | --- |
| GET /vendors | q,category,status,archived,sort=name/category/status | Page<VendorDetail> |
| POST /vendors | VendorFields | 201 receipt |
| GET /vendors/{vendorId} | None | VendorDetail |
| PUT /vendors/{vendorId} | VendorFields | Receipt |
| POST /vendors/{vendorId}/status | {status,confirm?:bool} | Receipt |
| POST /vendors/{vendorId}/archive | {confirm:true} | Receipt |
| POST /vendors/{vendorId}/restore | {} | Receipt |

VendorFields {name,category (1–150 required),contactName?,phone?,email?,quotationPaise? (>=0),notes?}. VendorDetail = fields + id,weddingId,status,isArchived,version,createdAt,updatedAt. Default name sort; q searches vendor name and normalized phone. Status Shortlisted/Booked/Cancelled. Confirm cancellation or change from cancelled. Quote informational; cancellation flagged on related commitments but no auto expense/refund. Archived vendor remains on history, restore before new edit/link.

## 8. Expenses and payments (FR-08A/B)

| Method under W | Request/filter | Response |
| --- | --- | --- |
| GET /expenses | category,eventId,vendorId,status,due=overdue/today/unpaid,sort=dueDate/title/category | Page<ExpenseSummary> |
| POST /expenses | ExpenseFields | 201 receipt |
| GET /expenses/{expenseId} | None | ExpenseDetail |
| PUT /expenses/{expenseId} | ExpenseFields | Receipt |
| POST /expenses/{expenseId}/commit | {agreedAmountPaise:int} | Receipt |
| POST /expenses/{expenseId}/revise-agreed-cost | {agreedAmountPaise:int,confirm:true} | Receipt |
| POST /expenses/{expenseId}/close | {confirm:true} | Receipt |
| POST /expenses/{expenseId}/reopen | {confirm:true} | Receipt |
| POST /expenses/{expenseId}/cancel | {confirm:true} | Receipt |
| DELETE /expenses/{expenseId}?confirm=true | None | Receipt; no ledger history |
| GET /expenses/{expenseId}/payments | page,pageSize,type?,includeVoided? (default true) | Page<PaymentDetail> |
| POST /expenses/{expenseId}/payments | PaymentFields | Receipt |
| POST /expenses/{expenseId}/payments/{paymentId}/void | {reason:string,confirm:true} | Receipt |
| GET /expenses/export | Same expense filters, no paging | CSV |
| GET /payments/export | Expense filters,type?,includeVoided? (default true) | CSV |

ExpenseFields {title,category (required 1–150),estimatePaise:int>=0,eventId?,vendorId?,dueDate?,notes?}. ExpenseSummary {id,weddingId,title,category,eventId?,vendorId?,estimatePaise,agreedAmountPaise?,status,dueDate?,netPaidPaise,outstandingPaise,isOverdue:bool,isDueToday:bool,eventCancelled:bool,vendorCancelled:bool,version}. ExpenseDetail = summary + notes?,createdAt,updatedAt. Default dueDate ascending (null last), title/id. Ledger fetched separately. General expense allowed; new event non-cancelled, vendor not archived, same wedding. Closed/Cancelled general edit blocked.

PaymentFields {type:Payment/Refund,amountPaise:int>0,transactionDate (local, not future),method:Cash/UPI/Bank/Card/Other (default Other),reference?,notes?}. PaymentDetail = fields + paymentId (UUID),recordedAt,recordedBy,isVoided,voidedAt?,voidedBy?,voidReason?. Ledger default recordedAt, paymentId ascending; server assigns paymentId; do not expose internal idempotency storage. No actual transfers.

- Create Planned; commit with agreed cost; revise only Committed, amount >= net paid. Only Committed accepts payment/refund/void; enforce 0 <= non-voided net paid <= agreed. Void preserves original entry and requires reason (1–2000). No direct edit/delete payment.
- Close only when paid equals agreed; reopen Closed to Committed; cancel Planned/Committed only if net paid zero. Cancelled terminal in P0. For forfeited deposit revise agreed to retained cost, close. Delete expense only with no historical ledger, explicit confirmation.
- Cancellation of event/vendor never changes financial sums. Overdue open Committed with outstanding >0 and due date before wedding-local today; today separate. due=unpaid includes all outstanding commitments regardless of due date.
- Duplicate or stale payment attempts rejected/replayed under common header contract. Receipt is expense root; refetch ledger and summary.

**Example — record payment on expense version 2**

```text
POST /api/v1/weddings/64a000000000000000000001/expenses/64a000000000000000000005/payments
Content-Type: application/json
X-XSRF-TOKEN: [request token]
X-Expected-Version: 2
Idempotency-Key: 87bf4008-da02-4bcf-a4c9-e114d3c4d91a
```

```json
{
  "type":"Payment",
  "amountPaise":1500000,
  "transactionDate":"2026-12-24",
  "method":"UPI",
  "reference":null,
  "notes":null
}
```

Returns 200 Updated receipt, version 3. With agreedAmountPaise 5000000 and previously zero net, refreshed expense netPaidPaise=1500000 and outstandingPaise=3500000. Retry identical version/key/body returns original receipt, not additional payment.

## 9. Finance summary and CSV (FR-08C)

| Method under W | Request | Response |
| --- | --- | --- |
| GET /expenses/summary | Expense filters, no pagination/sort | FinancialReport |

FinancialSummary {currency:"INR",budgetPaise?:int,forecastPaise:int,committedPaise:int,netPaidPaise:int,outstandingPaise:int,remainingBudgetPaise?:int,dueCount:int,overdueCount:int}. FilteredFinancialTotals {forecastPaise,committedPaise,netPaidPaise,outstandingPaise,dueCount,overdueCount}. FinancialReport {allWedding:FinancialSummary,filtered:FilteredFinancialTotals,asOf}. Always preserve global budget and global totals even if filtered subset is requested.

Forecast = Planned estimates + Committed/Closed agreed cost; exclude Cancelled. Committed = Committed/Closed agreed; net = valid payments − refunds; outstanding only Committed; remaining = budget − forecast (negative valid, null if budget unset). Count due/overdue only positive amount outstanding. Include general expense once and unresolved costs for cancelled events.

Example FinancialSummary (PRD ₹100,000 budget, ₹20,000 planned decor, ₹50,000 catering with ₹15,000 payment minus ₹2,000 refund):

```json
{
  "currency":"INR",
  "budgetPaise":10000000,
  "forecastPaise":7000000,
  "committedPaise":5000000,
  "netPaidPaise":1300000,
  "outstandingPaise":3700000,
  "remainingBudgetPaise":3000000,
  "dueCount":0,
  "overdueCount":0
}
```

CSV response text/csv UTF-8, Content-Disposition attachment with safe filename, no-store. Owner-only, same filters/sort, no paging. Guest directory one row/guest (name,type,side,category,party size,phone,email); event export one row/guest invitation (plus event,planned/confirmed seats,response,sent). Expense rows ID,title,category,event,vendor,status,estimate,agreed,net,outstanding,due date. Payment rows expense ID,title,payment ID,type,amount,date,method,reference,void flag/reason. INR columns clearly labeled decimal rupees with two places; dates ISO. Quote/escape correctly and neutralize spreadsheet formula prefixes in user-controlled strings; preserve text display. Exclude secrets. Bound export resource usage and fail clearly, never silently truncate.

## 10. Digital invitation and media (FR-09)

### Private owner endpoints

| Method under W | Request | Response |
| --- | --- | --- |
| GET /invitation | None | InvitationDetail; 404 if unset |
| POST /invitation | InvitationFields | 201 receipt, one singleton |
| PUT /invitation | InvitationFields + confirmPublicChange? | Receipt |
| GET /invitation/preview | None | PublicInvitationDto, owner-only |
| PUT /invitation/cover | multipart file + confirmPublicChange? | Receipt |
| DELETE /invitation/cover?confirm=true | confirmPublicChange=true if live | Receipt |
| GET /invitation/cover | None | Owner cover bytes or 404 |
| POST /invitation/publish | {confirm:true} | Receipt |
| POST /invitation/unpublish | {confirm:true} | Receipt |
| POST /invitation/rotate-link | {confirm:true} | Receipt; token must already exist |
| GET /invitation/share-link | None | {url:string}; published only, else 404 |

InvitationFields {templateId? ("classic-v1" default/only),message?,selectedEventIds:string[] (unique same-wedding; draft may be empty)}. InvitationDetail = fields + id,weddingId,hasCover:bool,isPublished:bool,publishedAt?,unpublishedAt?,version,createdAt,updatedAt. No raw tokens, digest, protected token, storage key or asset ID. Exclude newly selected cancelled event; filter current eligible events dynamically. Preview reflects candidate content. Confirm public changes to selected events, wedding names/date, message, cover or settings; missing confirmation 409. Cancellation confirmation covers immediate visibility effect. Last eligible event cancelled → unpublish atomically. Publish requires at least one non-cancelled event; venue TBD allowed.

Cover multipart one image (JPEG/PNG/WebP <=5 MiB), actual content validation and dimension bounds; server re-encode/strip metadata. Reject oversized 413, wrong type 415, corrupt 422. Body limit accommodates multipart overhead; validate image size independently and test proxy. Root version/idempotency required. Swap reference and remove replaced asset safely in database transaction. No base64 in JSON.

Share link generated using configured canonical frontend origin + /invite/{token}; GET only authorized owner when published. Unpublish blocks token, republish may reuse unless rotated. Rotation changes token and permanently invalidates prior one, preserves publication state. Mutation receipt never includes link/token.

### Public API

| Method and route | Response |
| --- | --- |
| GET /api/v1/public/invitations/{token} | PublicInvitationDto or generic 404 INVITATION_UNAVAILABLE |
| GET /api/v1/public/invitations/{token}/cover | Current authorized image bytes, or generic 404 |

PublicInvitationDto {templateId,partnerOneName,partnerTwoName,weddingDate,message?,coverUrl?,events:[PublicEvent]}. PublicEvent {name,startDate,startTime?,endDate?,endTime?,venueName?,address?,directionsUrl?}. Preview uses owner cover URL; public image URL uses published token route. No private fields, organizer notes/contacts, guest identity/RSVP, spending or internal entity IDs. No guest auth/listing. Validate current high-entropy token hash and published state for both content and image. No-index, no-store, restrictive referrer policy; redact token from logs. Existing downloads cannot be recalled.

```json
{
  "templateId":"classic-v1",
  "partnerOneName":"Partner A",
  "partnerTwoName":"Partner B",
  "weddingDate":"2027-02-15",
  "message":"Join us to celebrate!",
  "coverUrl":null,
  "events":[
    {"name":"Haldi","startDate":"2027-02-14","startTime":"10:00","venueName":"Garden"}
  ]
}
```

## 11. Validation, security and operational controls

- Validate ownership, scope, references, version, schema, enum, range, confirmation and business state on server. Apply DDD transaction, audit and receipt strategy; never rely on Angular guards alone.
- CORS same-origin only (local dev proxy); secure cookies and server antiforgery, HTTPS, safe redirect/forwarded-host validation, no credentials in Angular environment.
- Proposed rate limits to tune: login/account lockout 5 failed attempts/15 min plus IP throttle; public reads 60/min per trusted client, private writes 30/min per owner, cover writes 5/min. Return 429 and Retry-After; trust forwarded IP only after trusted proxy configuration. Do not make authorization depend on rate limits.
- Never log credentials, file data, contact data, query search PII, token path or raw bodies. Request ID, route template, operation, duration and sanitized result only.
- OpenAPI contract generated from controllers includes DTOs, field constraints, enums, status codes, owner/anonymous access, CSRF/version/idempotency headers, examples, multipart/CSV media types. No real secrets/examples. Angular types synchronized via generated models or contract tests.
- Owner request for whole-wedding export/deletion handled through authenticated maintenance workflow described in SDD; no destructive general database API. No public owner signup, role admin, guest RSVP API, real payments, reminder sending, bulk import, online gallery or standalone audit UI in P0.

## 12. Validation, testing and PRD traceability

| PRD gate | API test evidence required |
| --- | --- |
| T01 — FR-01 | Both login methods map one owner; CSRF, link/recovery, session invalidation, no private anonymous or cross-wedding access; one setup |
| T02 — FR-02–05 | Events/tasks/organizers CRUD and legal status transitions, filters and count reconciliation; linked cancellation, version conflict |
| T03 — FR-06 | Household across ceremonies, partial confirmation, capacity and duplicate membership rejection, archived/removal counts, CSV |
| T04 — FR-07/08 | Quote no budget effect, PRD 100k budget example, payment/refund/void/state rules, duplicate retry and key reuse changed payload |
| T05 — FR-09 | Owner-only preview, current public projection, image validation, published change confirmations, last-event cancel/unpublish, rotated token and cover denied |
| T06 — NFR-02–06 | Consistent paging, safe CSV, mobile/integration flows, representative performance, restart/recovery, cold-start error handling, no sensitive log data |

Verify typed DTOs, required/optional fields, int paise, date format, every advertised status and all routes in generated OpenAPI. Real MongoDB replica set for transactions; e2e hosted proxy, cookies/Google callback, upload max and revoked link/cover. Validate in free-tier test deployment with synthetic data; production performance/backup guarantees remain separate.

Architect-selected details in this spec: version header/409 stale response, minimal mutation receipts with replay header, route names, filter/sort conventions, explicit state actions and provisional rate limits. No deployment or live API testing done. Implementation must validate actual platform and provider behavior; no changes to PRD v3.0 or DDD v1.0 needed for these contract choices. Review before coding.

## References

- [R1 — ASP.NET Core 10 cookie API behavior](https://learn.microsoft.com/en-us/aspnet/core/breaking-changes/10/cookie-authentication-api-endpoints)
- [ASP.NET Core antiforgery](https://learn.microsoft.com/en-us/aspnet/core/security/anti-request-forgery)
- [Angular security](https://angular.dev/best-practices/security)
- [Google OpenID Connect](https://developers.google.com/identity/openid-connect/openid-connect)
- [Vercel rewrites](https://vercel.com/docs/routing/rewrites)
- [MongoDB .NET driver transactions](https://www.mongodb.com/docs/drivers/csharp/current/crud/transactions/)
- [RFC 9457 Problem Details](https://www.rfc-editor.org/rfc/rfc9457)
