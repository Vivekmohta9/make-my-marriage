# Make My Marriage — Database Design Document (DDD)

| Document control | Value |
| --- | --- |
| Version | 1.0 |
| Date | 24 December 2026 |
| Status | Proposed implementation baseline for review |
| Product baseline | [PRD v3.0](https://chatgpt.com/library?file_id=libfile_fde3_f-46af76bcb4688191a0071bb09ef69407_52f3b55b75f881919bcccdc1da0ac421&account_id=personal) |
| Architecture baseline | [SDD v1.0](https://chatgpt.com/library?file_id=libfile_fde3_f-bbd5ac4307c081919f31e862e46c5a36_52f3b55b75f881919bcccdc1da0ac421&account_id=personal) |
| Database | MongoDB Atlas M0 (Free), official MongoDB .NET Driver |
| Deployment | Personal hosted test project; synthetic data |

This is a database-focused design specification. It defines collection layouts, types, relationships, indexes, validation, consistency and lifecycle. API endpoints, request/response contracts and UI behavior are excluded. PRD governs product behavior; SDD governs architectural decisions. No database has been provisioned or migration executed by this document.

## 1. Design objectives and constraints

- Support one owner (Google plus email/password), one wedding, one public invitation, multiple ceremonies and manual RSVP.
- Retain authoritative guest and expense history, exact INR calculations and relationship integrity.
- Scope wedding records by weddingId even in P0; future collaboration/multiple weddings can be added deliberately.
- Use separate root documents; embed bounded children that are read and mutated together.
- Do not store dashboard copies or computed payment balances; calculate from source records.
- Keep the Atlas Free footprint small: test size 1,000 guests, 20 ceremonies, 500 tasks, 500 expenses, 10 concurrent visitors. One optional cover image, 5 MiB input limit. Free-tier storage/commands must be checked on actual Atlas cluster.
- Use a local MongoDB replica set and isolated CI database for transaction tests; separate hosted test database.

**Database names:** makemymarriage_dev, makemymarriage_test, makemymarriage_prod (production not provisioned). Use lower camel case for collection and BSON field names; C# properties can use PascalCase with explicit BSON mappings.

## 2. Conceptual data model

```mermaid
erDiagram
    USERS ||--o| WEDDINGS : owns
    WEDDINGS ||--o{ EVENTS : contains
    WEDDINGS ||--o{ ORGANIZERS : contains
    WEDDINGS ||--o{ TASKS : contains
    WEDDINGS ||--o{ GUESTS : contains
    WEDDINGS ||--o{ VENDORS : contains
    WEDDINGS ||--o{ EXPENSES : contains
    WEDDINGS ||--o| INVITATIONS : configures
    WEDDINGS ||--o{ INVITATION_ASSETS : stores
    WEDDINGS ||--o{ AUDIT_LOGS : records
    WEDDINGS ||--o{ COMMAND_RECEIPTS : records
    ORGANIZERS o|--o{ EVENTS : coordinates
    ORGANIZERS o|--o{ TASKS : assigned
    EVENTS o|--o{ TASKS : relates
    EVENTS o|--o{ EXPENSES : relates
    VENDORS o|--o{ EXPENSES : supplies
    GUESTS ||--o{ EVENT_ATTENDANCE : embeds
    EVENTS ||--o{ EVENT_ATTENDANCE : references
    EXPENSES ||--o{ PAYMENT_ENTRY : embeds
    INVITATIONS ||--o{ SELECTED_EVENT : embeds
    EVENTS ||--o{ SELECTED_EVENT : references
    INVITATION_ASSETS o|--o| INVITATIONS : cover
```

EVENT_ATTENDANCE, PAYMENT_ENTRY and SELECTED_EVENT are embedded logical entities, not collections. Auth audit records may have no weddingId before setup. Invitation asset history is bounded: one current cover plus at most one temporary replacement during upload.

## 3. Collection inventory

| Collection | Purpose | PRD trace |
| --- | --- | --- |
| users | Authorized owner profile, local Identity credentials, linked Google identity | FR-01 |
| weddings | Wedding metadata, budget and settings | FR-01/02 |
| events | Ceremony records | FR-03 |
| organizers | Family organizer contacts | FR-04 |
| tasks | Planning work | FR-05 |
| guests | Guest directory and embedded ceremony attendance | FR-06 |
| vendors | Vendor directory | FR-07 |
| expenses | Commitments and embedded payment/refund ledger | FR-08A–C |
| invitations | Selected events, template, publication and revocable link | FR-09 |
| invitationAssets | Validated invitation cover binary | FR-09 |
| auditLogs | Append-only important change metadata | NFR-04/05 |
| commandReceipts | Durable idempotency receipts for retried commands | NFR-04 |
| schemaMigrations | Applied migration versions and checksums | NFR-06 |
| schemaMigrationLocks | Single leased lock for cross-process migration serialization | NFR-06 |

No separate dashboard, budget, payment, RSVP, roles or gallery collections in P0. Separate payment/attendance collections are future options if embedded histories or independent reporting load grow.

## 4. Common conventions and data types

| Concept | BSON type / C# representation | Rule |
| --- | --- | --- |
| Identifier | objectId / ObjectId | _id generated server-side; references use same BSON type |
| Money | long / Int64 | Integer paise; INR only, exact arithmetic. Non-negative costs, positive payment/refund amounts. Null budget distinct from zero. |
| Audit timestamp | date / UTC DateTime | UTC, server generated; not a calendar-only date |
| Date-only | string / DateOnly | ISO YYYY-MM-DD, validated calendar date; wedding-local comparison |
| Local time | string / TimeOnly | HH:mm, optional; date plus time stores local ceremony schedule |
| Status/type | string / enum | Controlled literals, no arbitrary client numeric enum |
| Version | int / Int32 | >= 1, increment on user-visible mutation |
| Text | string / string | Trim; normalized search fields use consistent Unicode case normalization; literal/escaped search |
| Optional | null or absent | Canonical optional scalar is null; optional object/arrays follow explicit defaults |

Proposed technical bounds: ordinary labels 1–150 or 1–100 where noted; notes, descriptions and void reasons max 2,000 characters; email max 254, phone max 40, reference max 200, HTTPS directions URL max 2,048. Money max per value ₹100 crore (10,000,000,000 paise); compute totals with checked Int64 and require JS-safe integers for values sent to browser. Seat counts positive Int32, aggregate with Int64; UI/validation reject overflow. Limits outside PRD are proposed safeguards, not new business requirements.

**Common metadata (wedding-owned mutable root records events, organizers, tasks, guests, vendors, expenses, invitations):**

| Field | Type | Required/default |
| --- | --- | --- |
| _id | objectId | Yes |
| weddingId | objectId | Yes, immutable |
| createdAt / updatedAt | date | Yes, UTC |
| createdBy / updatedBy | objectId | Yes, authorized owner |
| version | int | Yes, 1 at create |
| schemaVersion | int | Yes, 1 initially |

weddings has the same metadata excluding weddingId; users, assets, audit, receipts and migrations define their own metadata below. All root records except users and schemaMigrations are associated with a wedding; pre-setup auth/admin audit exempt. Never accept user-provided ownership/metadata on writes.

## 5. Detailed collection definitions

Notation: **R** = required; **O** = optional/nullable; **D** = server default. Every field in a grouped row has the stated type/requirement unless explicitly distinguished. Common metadata is inherited, not repeated.

### 5.1 users — owner and Identity storage

| Field | BSON type | Requirement and validation |
| --- | --- | --- |
| _id | objectId | R |
| ownerSlot | string | R, immutable "owner" (unique in MVP) |
| email, normalizedEmail | string | R; normalizedEmail unique; email acts as username |
| emailConfirmed | bool | R, verified out of band at provisioning/linking |
| passwordHash | string | R; ASP.NET Core Identity PasswordHasher output, never raw password |
| securityStamp, concurrencyStamp | string | R; Identity-managed, rotate on sensitive changes |
| failedAccessCount | int | D 0; non-negative; Identity lockout state |
| lockoutEnabled, isActive | bool | D true |
| lockoutEnd | date | O |
| googleLogin | object | O; issuer:string, subject:string, linkedAt:date |
| createdAt, updatedAt | date | R |
| schemaVersion | int | D 1 |

Implement and test ASP.NET Core Identity store capabilities for password, email, external login, lockout, concurrency and security stamp. Both sign-in methods map to one _id. Link Google only after verified owner reauthentication; match immutable issuer+subject, never auto-link by email alone. Recover using restricted local admin command; reset password and revoke existing sessions by changing security stamp. No plaintext credentials, refresh tokens, OAuth codes, public signup or guest user documents.

### 5.2 weddings — settings and ownership

| Field | BSON type | Requirement/default |
| --- | --- | --- |
| _id, ownerId | objectId | R; ownerId references users, unique |
| partnerOneName, partnerTwoName | string | R, 1–100 |
| weddingDate | string | R, date-only; past dates valid |
| city | string | O |
| totalBudgetPaise | long | O; non-negative; not set if null |
| currency | string | D INR, only value P0 |
| timeZone | string | D Asia/Kolkata, valid IANA zone |
| writeFence | long | D 0; internal serialization counter distinct from version |

Common creation/update metadata, version and schemaVersion apply. Changing wedding date/time zone recalculates countdown/overdue comparisons but does not silently shift stored schedule dates. Keep schedule wall time; warn on time-zone changes and reject nonexistent or ambiguous wall times until explicitly resolved. Setting changes that affect live invitation content need owner confirmation.

### 5.3 events — wedding ceremonies

| Field | Type | Requirement/default |
| --- | --- | --- |
| name, normalizedName | string | R; name 1–100; duplicate name/date warning, not unique |
| category | string | O; custom ceremony names allowed |
| startDate | string | R, local date-only |
| startTime, endTime | string | O, HH:mm |
| endDate | string | O, date-only; defaults to startDate when endTime present |
| venueName, address, directionsUrl, venueNotes | string | O; HTTPS directions URL, venueNotes private |
| status | string | D Planned; Planned, Completed, Cancelled |
| coordinatorId | objectId | O; active organizer for new link |
| notes | string | O; private |

If endTime exists, startTime must exist and combined end date/time > start date/time. Overnight supported. EndDate without endTime is rejected. Date-only event today remains upcoming until marked completed/cancelled. Delete only if no references (including historical/archive links, invitation selection); otherwise keep record/cancel or explicitly unlink. Cancellation retains financial/task/guest history and triggers public invitation rule.

### 5.4 organizers — responsibilities

| Field | Type | Requirement/default |
| --- | --- | --- |
| name, normalizedName | string | R; name 1–100 |
| phone, normalizedPhone, email | string | O; normalizedPhone derived only when provided |
| responsibility, side, notes | string | O; side Bride/Groom/Common |
| isArchived | bool | D false |

Archive/restore. Archived organizer retains old assignments but cannot be newly assigned until restored. No login, notifications or deletion of linked history.

### 5.5 tasks — planner

| Field | Type | Requirement/default |
| --- | --- | --- |
| title, normalizedTitle | string | R; title 1–150 |
| description | string | O |
| eventId, assignedOrganizerId | objectId | O; non-cancelled event, active organizer for new links |
| dueDate | string | O, date-only; past allowed with warning |
| priority | string | D Medium; Low, Medium, High |
| status | string | D Todo; Todo, InProgress, Done, Cancelled |
| completedAt | date | O; set on Done, clear on reopen |

General task valid with no event or organizer. Todo ↔ InProgress; either to Done or Cancelled; reopen terminal status to Todo with confirmation. Deleting a mistaken task requires confirmation; preserve completed/cancelled history unless owner deliberately deletes. Tasks linked to cancelled events remain open/overdue until resolved; flag.

### 5.6 guests — household/person and attendance

| Field | Type | Requirement/default |
| --- | --- | --- |
| name, normalizedName | string | R; name 1–150 |
| type | string | R; Person or Household |
| partySize | int | R > 0, Person = 1 |
| phone, normalizedPhone, email | string | O; duplicate phone/name warning, not unique |
| side | string | D Common; Bride, Groom, Common |
| category, notes | string | O |
| isArchived | bool | D false |
| eventInvitations | array<object> | D []; embedded records below |

**Embedded EventAttendance**

| Field | Type | Requirement/default |
| --- | --- | --- |
| eventId | objectId | R; unique within guest; same wedding |
| plannedSeats | int | R, 1..partySize, default partySize |
| confirmedSeats | int | D 0; 1..plannedSeats if Confirmed, otherwise 0 |
| response | string | D Pending; Pending, Confirmed, Declined |
| sentStatus | string | D NotSent; NotSent, Sent, independent of attendance |
| notes | string | O |
| updatedAt | date | R |

Guests can be created before event assignment; for a new assignment select non-cancelled event(s). Do not permit duplicate eventId within an array. Do not reduce partySize/plannedSeats below existing allocations/confirmations; ask owner to adjust first. Removing a response-bearing invitation requires confirmation, removes the selected entry only and records its historical counts/status in audit. Archive excludes guest from active counts, preserves links, restore rechecks integrity. No raw guest information in public invitation.

### 5.7 vendors — supplier directory

| Field | Type | Requirement/default |
| --- | --- | --- |
| name, normalizedName, category | string | R, 1–150; custom category allowed |
| contactName, phone, normalizedPhone, email, notes | string | O |
| quotationPaise | long | O, >= 0 |
| status | string | D Shortlisted; Shortlisted, Booked, Cancelled |
| isArchived | bool | D false |

Quote informational, never budget/paid source. Archive retains history. Cancellation flags active associated commitments; no automatic expense changes/refunds. New expenses cannot be linked to an archived vendor; existing records stay accessible.

### 5.8 expenses — commitments and ledger

| Field | Type | Requirement/default |
| --- | --- | --- |
| title, category | string | R, 1–150; custom category |
| estimatePaise | long | R, >= 0 |
| agreedAmountPaise | long | O; >= 0, required Committed/Closed |
| eventId, vendorId | objectId | O; general expense if no event |
| dueDate | string | O, local date-only |
| status | string | D Planned; Planned, Committed, Closed, Cancelled |
| notes | string | O |
| payments | array<object> | D []; embedded PaymentEntry |

**Embedded PaymentEntry**

| Field | Type | Requirement/default |
| --- | --- | --- |
| paymentId | string | R UUID, unique within expense |
| type | string | R Payment/Refund |
| amountPaise | long | R, > 0 |
| transactionDate | string | R local date, not future |
| method | string | R Cash/UPI/Bank/Card/Other; proposed default Other |
| reference, notes | string | O |
| recordedAt | date | R UTC |
| recordedBy | objectId | R owner |
| idempotencyKey | string | R UUID; unique within expense |
| isVoided | bool | D false |
| voidedAt, voidedBy, voidReason | date, objectId, string | O until void; all required on void |

No stored netPaid, outstanding or remaining budget totals. Ledger entries immutable except void metadata. Void does not remove entry; preserve original amount, date and type. Repeated payment/void commands must be idempotent. Reject invalid balance. Guard embedded document growth by preflight encoded BSON size below 16 MiB (proposed 12 MiB safety threshold); migrate ledger into a separate collection if ever approached, never remove history to fit.

### 5.9 invitations — publication settings

| Field | Type | Requirement/default |
| --- | --- | --- |
| templateId | string | D classic-v1, only initial template |
| message | string | O |
| selectedEventIds | array<objectId> | D []; unique IDs same wedding |
| coverAssetId | objectId | O, same wedding |
| isPublished | bool | D false |
| tokenHash | string | O until publish, SHA-256 of high-entropy token; unique when set |
| protectedToken | binData | O; encrypted token for authorized copy-link |
| tokenKeyId | string | O; key reference (secret held outside DB) |
| publishedAt, unpublishedAt | date | O UTC |

One invitation per wedding (unique weddingId). Use cryptographic random 32-byte token, store only digest and authenticated-encrypted recoverable token (standard library authenticated encryption, stable server secret; never store raw token). Do not reuse auth-cookie temporary keys for this data. Public lookup by tokenHash and published state, verify selected events and projection; owner re-derives/copies link with protected token. Rotate digest + ciphertext atomically, old link invalid forever; unpublish blocks access even if same token later republished. Loss of encryption key requires explicit link rotation. Selected event dates/names/venues remain authoritative in events; partner names/date in weddings. Confirm before live edits; on last eligible event cancellation unpublish in same transaction; reopening a ceremony must confirm if it would become visible.

### 5.10 invitationAssets — binary image

| Field | Type | Requirement/default |
| --- | --- | --- |
| _id, weddingId, createdBy | objectId | R |
| mimeType | string | R validated JPEG/PNG/WebP |
| sizeBytes, width, height | int | R > 0 |
| data | binData | R processed image bytes |
| contentSha256 | string | R digest of processed bytes |
| createdAt | date | R UTC |
| schemaVersion | int | D 1 |

Immutable processed asset <= 5 MiB; validate content/dimensions, re-encode and strip metadata before storing. Optimize size where possible. No original uploads or public direct database URLs. Cover reference swapped transactionally with old asset removal and audit; confirm public replacement; read only current authorized cover. Keep binary separate from frequently read invitation metadata. No GridFS needed for one small asset. IImageStorageService permits later Cloudinary migration.

### 5.11 auditLogs — append-only history

| Field | Type | Requirement |
| --- | --- | --- |
| _id | objectId | R |
| weddingId, actorId, entityId | objectId | O (pre-setup/admin events may lack wedding/actor) |
| entityType, action, requestId | string | R |
| occurredAt | date | R UTC |
| details | object | O allowlisted old/new states, event IDs, amounts/seat counts and sanitized reason |
| schemaVersion | int | D 1 |

Log important state changes: archiving, cancellations, corrections, deleted task/expense without ledger, revoked/rotated links, login link/recovery and removal of attendance with response. Never log credentials, tokens, image bytes or full contact/notes documents. Capture authorized actor and timestamp. Append with mutation in same transaction. No general edit/delete interface; owner-authorized erasure/retention workflow is exception. No audit screen in P0.

### 5.12 commandReceipts and schemaMigrations

| Collection | Fields (all required unless marked O) |
| --- | --- |
| commandReceipts | _id:objectId, weddingId:objectId, actorId:objectId, scope:string (operation + resource), idempotencyKey:string UUID, requestFingerprint:string (server HMAC of canonical command), resourceId:objectId O, resultVersion:int O, resultStatus:string, createdAt:date, schemaVersion:int |
| schemaMigrations | _id:string migration name/version, checksum:string, appliedAt:date |

Receipt unique on (weddingId, actorId, scope, idempotencyKey). Repeat identical command returns recorded outcome; different fingerprint with reused key rejected. Store minimal result reference, not response body/secrets. If referenced record later deleted, acknowledge prior operation, do not recreate. Retain receipts for wedding lifecycle (no automatic TTL that could re-enable stale payments). Initial wedding setup is independently protected by unique ownerId and idempotent retrieval.

### 5.13 schemaMigrationLocks

One global lock document serializes explicit migration commands across API processes:

| Field | Type | Requirement |
| --- | --- | --- |
| _id | string | R, fixed `global-schema-migration-lease` |
| ownerToken | string | R, unique random token for the current runner |
| leaseExpiresAt | date | R, UTC lease expiration |

Use a strict BSON validator. Acquire or renew the lease atomically by matching the fixed `_id` and an expired lease; evaluate expiry and calculate the 60-second lease using MongoDB server time (`$$NOW`) so process clock skew cannot permit early takeover. Release only when both `_id` and ownerToken match. Renew every 15 seconds. If renewal fails or ownership is lost, cancel the migration run; migration implementations must observe cancellation and be idempotent. A crashed process leaves a lease that can be acquired after server-side expiry. This collection is operational coordination only; it does not record successful migrations.

## 6. Example BSON documents (Extended JSON)

Synthetic values, no real PII. Examples show key fields; required common metadata is represented by the guest example and applied to all root documents.

### Guest — ceremony attendance

```json
{
  "_id": {"$oid":"64a000000000000000000003"},
  "weddingId": {"$oid":"64a000000000000000000001"},
  "name":"Example Household",
  "normalizedName":"example household",
  "type":"Household",
  "partySize":4,
  "side":"Common",
  "isArchived":false,
  "eventInvitations":[
    {
      "eventId":{"$oid":"64a000000000000000000004"},
      "plannedSeats":4,
      "confirmedSeats":3,
      "response":"Confirmed",
      "sentStatus":"Sent",
      "updatedAt":{"$date":"2026-12-24T08:00:00Z"}
    }
  ],
  "createdAt":{"$date":"2026-12-24T08:00:00Z"},
  "updatedAt":{"$date":"2026-12-24T08:00:00Z"},
  "createdBy":{"$oid":"64a000000000000000000002"},
  "updatedBy":{"$oid":"64a000000000000000000002"},
  "version":1,
  "schemaVersion":1
}
```

### Expense — embedded payment (abbreviated)

```json
{
  "_id":{"$oid":"64a000000000000000000005"},
  "weddingId":{"$oid":"64a000000000000000000001"},
  "title":"Catering",
  "category":"Food",
  "estimatePaise":{"$numberLong":"6000000"},
  "agreedAmountPaise":{"$numberLong":"5000000"},
  "status":"Committed",
  "payments":[
    {
      "paymentId":"0f7bfc60-b82d-4c92-b213-67572b875391",
      "type":"Payment",
      "amountPaise":{"$numberLong":"1500000"},
      "transactionDate":"2026-12-24",
      "method":"UPI",
      "recordedAt":{"$date":"2026-12-24T08:00:00Z"},
      "recordedBy":{"$oid":"64a000000000000000000002"},
      "idempotencyKey":"87bf4008-da02-4bcf-a4c9-e114d3c4d91a",
      "isVoided":false
    }
  ],
  "version":2,
  "schemaVersion":1
}
```

The example agreed cost is ₹50,000, net paid ₹15,000, outstanding ₹35,000. Values calculated at read time, not stored as extra fields.

## 7. Index design

Use the automatic _id indexes and the following baseline compound indexes. Ascending unless shown otherwise. A unique partial index includes documents only when specified fields exist with the required type; absent/null optional values omitted.

| Collection | Index fields (in order) | Purpose |
| --- | --- | --- |
| users | ownerSlot | Unique single owner |
| users | normalizedEmail | Unique local sign-in |
| users | googleLogin.issuer, googleLogin.subject | Unique partial: both strings |
| weddings | ownerId | Unique one wedding per owner |
| events | weddingId, status, startDate, startTime, _id | Upcoming, list/order |
| events | weddingId, coordinatorId | Organizer references |
| events | weddingId, normalizedName, startDate | Duplicate name/date warning |
| organizers | weddingId, isArchived, normalizedName, _id | Directory |
| tasks | weddingId, status, dueDate, _id | Due/progress |
| tasks | weddingId, assignedOrganizerId | Organizer details |
| tasks | weddingId, eventId | Event details |
| guests | weddingId, isArchived, normalizedName, _id | Guest directory |
| guests | weddingId, normalizedPhone | Search/warning |
| guests | weddingId, eventInvitations.eventId | Multikey membership/filter |
| vendors | weddingId, isArchived, category, status, _id | Directory filters |
| expenses | weddingId, status, dueDate, _id | Due commitments |
| expenses | weddingId, eventId | Event expenses |
| expenses | weddingId, vendorId | Vendor expenses |
| invitations | weddingId | Unique one invitation |
| invitations | tokenHash | Unique partial: string only |
| invitationAssets | weddingId | Cleanup/ownership |
| auditLogs | weddingId, occurredAt descending, _id | History and retention |
| commandReceipts | weddingId, actorId, scope, idempotencyKey | Unique |
| schemaMigrations | _id | Automatic unique |
| schemaMigrationLocks | _id | Automatic unique, one global lock document |

Verify actual query plans with explain: add indexes only when justified. Use stable _id tie-breaker and paginate lists (25/50). Use $elemMatch for event+response filters, and unwind only attendance/payment records needed. Guest record count must not be counted after unwinding multiple events. A unique multikey index does not guarantee uniqueness of repeated eventId in the same document; enforce with conditional atomic update + validation.

## 8. Integrity and transaction boundaries

MongoDB JSON Schema validators should require BSON types, required fields, range bounds and enum values (validationLevel strict, validationAction error), versioned via migrations. Application validates business rules involving references, aggregate sums and allowed state transitions. Validate IDs and scope on each read/write; never trust a client-supplied weddingId as authorization.

Example validator fragment for expenses (illustrative subset to extend at implementation):

```javascript
{
  $jsonSchema: {
    bsonType: "object",
    required: ["weddingId", "title", "category", "estimatePaise", "status", "payments", "version"],
    properties: {
      weddingId: { bsonType: "objectId" },
      estimatePaise: { bsonType: "long", minimum: 0 },
      status: { enum: ["Planned", "Committed", "Closed", "Cancelled"] },
      payments: { bsonType: "array" },
      version: { bsonType: "int", minimum: 1 }
    }
  }
}
```

**Transaction strategy:** use one MongoClient, sequential operations on a session, snapshot reads and majority-acknowledged transaction writes. For wedding mutations, transaction first updates internal weddings.writeFence (does not increment settings version), checks ownership, idempotency receipt, expected record version and referenced active records, performs writes and appends audit/receipt, then commits. This serializes conflicting changes for a single low-volume wedding and guards against cross-document races (e.g. assigning to organizer during archive). Retry transient transaction conflicts using driver support; apply same idempotency key for uncertain commit outcomes. Never run simultaneous operations in one C# driver transaction or perform external calls inside retryable transaction. Verify free-tier support in the initial spike.

| Operation | Boundary and rules |
| --- | --- |
| Setup | Unique ownerId insert; idempotent existing wedding retrieval |
| Event create/edit/cancel/reopen/delete | Validate owner, coordinator and links; cancel event and unpublish last eligible invitation atomically; preserve linked entities |
| Organizer/vendor archive or assignment | Fence protects check+write; preserve historical references |
| Guest party/RSVP update or removal | Validate unique events, existing counts, same-wedding references; update root and audit together |
| Expense commit/revise/close/cancel | Recompute net; enforce allowed state and required agreed amount; do not delete any expense with ledger history |
| Payment/refund/void | Check receipt before version check; validate net and uniqueness, mutate ledger, audit and receipt in transaction; stale version aborts |
| Image change/publish/rotate | Validate asset ownership and selected events; update invitation, asset swap/cleanup and audit atomically |
| User password/reset/link | Identity concurrency stamp; credential/session revocation and minimal audit; separate from wedding fence |

Dashboard/expense summaries use consistent read snapshots across relevant documents (no simultaneous operations on one session). Recheck version on stale writes; never overwrite data silently. Delete only when allowed, explicitly confirmed and reference checks pass. Avoid heavy global locks or unbounded history arrays. Database transactions do not move real money.

Migration execution is a separate, explicit command, not API startup work. Migration IDs use a six-digit zero-padded ordinal followed by a lowercase name (for example, `000001_create_events`). Acquire the global schemaMigrationLocks lease, ensure strict metadata collection validators, then apply migrations in ordinal identifier order. Each migration is idempotent and cancellation-aware. Compare its SHA-256 checksum with any recorded schemaMigrations row; stop on mismatch. Insert the `_id`, `checksum`, and UTC `appliedAt` row only after migration operations finish. On failure, leave no success row, release the lease when possible, and allow a safe retry. Migration DDL is not assumed to be transactional; migrations must tolerate partial prior completion. No destructive migration runs automatically.

## 9. Derived metrics and acceptance examples

### Attendance

For active guests only, directory guest records = count of non-archived documents; planned people = sum partySize once per guest. For a selected non-cancelled event, sum its active attendance entries:

- Invited = sum plannedSeats.
- Confirmed = sum confirmedSeats.
- Pending = sum plannedSeats for Pending entries.
- Declined = plannedSeats for Declined entries + (plannedSeats − confirmedSeats) for Confirmed entries.
- Invited = Confirmed + Pending + Declined.

A household of 4 confirms 3 for Haldi; household of 2 is Pending. Haldi totals: invited 6, confirmed 3, pending 2, declined 1. Same household's Reception invitation does not alter the directory count or Haldi. Archived guest excluded; historical event records remain.

### Financial state machine and calculations

```mermaid
stateDiagram-v2
    [*] --> Planned
    Planned --> Committed
    Planned --> Cancelled
    Committed --> Closed: net paid equals agreed cost
    Committed --> Cancelled: net paid zero
    Closed --> Committed: confirm reopen
```

Cancelled is terminal in P0; retain all earlier ledger/void history. Reopening a cancelled expense would require an explicit product decision. Do not delete an expense if any payment history exists. No financial changes are caused by event/vendor cancellation.

Net paid per expense = sum active Payment amounts − sum active Refund amounts, voided entries excluded. For Committed enforce 0 <= net paid <= agreed cost. Planned cannot accept new payment/refund. Closed is fully paid and not editable for ledger changes until reopened. Cancelled requires net zero. Reject any payment, refund, void or agreed-cost change violating these invariants. If a deposit is forfeited, revise agreed cost to retained net and close, not cancel.

| Metric | Derived from |
| --- | --- |
| B Budget | weddings.totalBudgetPaise (null = Not set) |
| F Forecast | Planned estimates + Committed/Closed agreed costs, exclude Cancelled |
| C Committed | Committed/Closed agreed costs |
| P Net paid | valid active payments minus refunds across all expenses |
| O Outstanding | sum (agreed − net paid) for Committed only |
| Remaining | B − F, null if budget absent, negative = over budget |
| Due/overdue | Committed, O for expense > 0 and dueDate today/before today; null not overdue |

PRD example: Budget ₹100,000, Planned decor ₹20,000, Committed catering ₹50,000, payment ₹15,000, refund ₹2,000. Forecast ₹70,000; committed ₹50,000; net paid ₹13,000; outstanding ₹37,000; remaining ₹30,000. Add payment ₹37,000, close: net paid ₹50,000, outstanding zero, forecast and remaining unchanged. Reject excess refund or duplicate payment. Separate filtered expense totals from all-wedding totals; include wedding-level expenses once and unresolved costs for cancelled ceremonies.

### Dashboard dates/tasks/events

Wedding countdown = difference in local calendar days; past date display Completed / N days ago. Progress = done / non-cancelled tasks, zero when empty. Open = Todo + InProgress; overdue = open + dueDate < wedding-local today. Events completed/non-cancelled; upcoming active ceremonies sorted by date/time; date-only and optional times handled consistently. No duplicate aggregate collections.

## 10. Security, privacy, migrations and recovery

- Use MongoDB TLS, restricted network access, least-privilege application role scoped to database, separate migration/backup/admin credentials, secrets server-side only. Restrict audit collection writes to append; no exposed database endpoints in Angular.
- Public invitation query explicitly projects permitted names/date/message, current selected non-cancelled event names/date/time/venue/address/HTTPS directions and authorized cover; exclude guest info, finances, private notes and owner identifiers. No public binaries directly accessible. Owner-only CSV/export and erasure workflow. Delete wedding data, images, receipts and wedding-linked audit only via authorized maintenance process; verify no orphan references and document backup retention/deletion. Keep owner account unless explicitly requested.
- Database migrations are numbered, checksum-recorded and idempotent; bootstrap collections, validators and indexes before API serves traffic. Run them only through the explicit migration command. Use additive/backward-compatible updates, scan and backfill before tightening constraints, test old/new readers and rollback against backup. Do not run unreviewed destructive migrations at startup.
- Track storage including indexes and image bytes; alert owner approaching M0 limit, avoid galleries or unbounded data; monitor query latency and scan patterns.
- Use encrypted manual database dumps, no writes during consistent test backup, restore to isolated database and validate counts, invitation image and ledger reconciliation. Restore secrets/token key through secure configuration separately. Production requires automated daily backup and verified PRD recovery targets (24 h max loss, restore within 4 h), not guaranteed on M0.

## 11. Database acceptance checklist

| Test | Pass condition |
| --- | --- |
| Owner/setup (T01) | Both login routes resolve same owner; unique owner/wedding enforced; reset invalidates sessions |
| Events/tasks (T02) | Cross-wedding or archived/cancelled new assignment blocked, date/time rules enforced, archive/delete retains history |
| Guest RSVP (T03) | Per-event unique membership, counts exact, invalid reduction and duplicate concurrent assignment rejected |
| Payments (T04) | PRD reconciliation example, void/overpayment/refund/closed-state rejection, concurrent retry creates only one payment |
| Invitation (T05) | Draft inaccessible, revoked token denied, current eligible events/cover only, last event cancel unpublishes |
| Consistency (T06) | Force multi-document failure → no partial records; stale edit rejected; restart preserves data; restore verified |
| Constraints | BSON validator rejects wrong type/enum, unique and partial index behavior verified |
| Scale | Representative dataset + 10 visitors with stable counts and query plans; document/storage bounds measured, no private data leakage |

## 12. Next document and decisions

API Design Document can now define contract DTOs and routes against this model; it must translate statuses/money consistently and never expose raw BSON documents, authentication secrets or token internals. UI design can follow in parallel with product approval. Before coding, validate Atlas tier, frozen driver/runtime compatibility, Identity store implementation, validator definitions, transaction retry behavior and optional field conventions.

Architect-selected refinements: embedded event attendance and ledger, separate invitation assets, wedding-level write fence, durable command receipts, protected recoverable invitation token, field/amount safeguards and a terminal Cancelled expense state. These are proposed design choices consistent with prior approval, not measured or deployed features. Any change to PRD-required scope, data retention or lifecycle semantics requires owner approval.

## References

- [MongoDB embedded data and size limit](https://www.mongodb.com/docs/manual/data-modeling/embedding/)
- [MongoDB unique indexes and array uniqueness behavior](https://www.mongodb.com/docs/manual/core/index-unique/)
- [MongoDB JSON Schema validation](https://www.mongodb.com/docs/manual/core/schema-validation/specify-json-schema/)
- [MongoDB .NET/C# transactions](https://www.mongodb.com/docs/drivers/csharp/current/crud/transactions/)
- [Atlas Free cluster limits](https://www.mongodb.com/docs/atlas/reference/free-shared-limitations/)
- [Atlas backup and restore](https://www.mongodb.com/docs/atlas/backup-restore-cluster/)
- [ASP.NET Core Identity custom storage providers](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-custom-storage-providers)
