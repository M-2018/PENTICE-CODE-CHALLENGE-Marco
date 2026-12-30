# Pentice — Booking Confirmation Delivery

A booking confirmation delivery system built for the Pentice Senior Software Engineer code challenge.

**Stack:** .NET 8 (ASP.NET Core Web API with controllers) · Angular 22 (standalone, minimal dark-themed UI) · File-based async persistence · No database.

---

## HOW TO RUN

### Prerequisites

- .NET 8 SDK
- Node 20+ and Angular CLI 22+
- Docker (optional)

### 1. Backend + Guest Stub

    cd Pentice.Backend/Pentice.Backend
    dotnet run
    # API listens on http://localhost:5000 (profile: http)
    # Swagger: http://localhost:5000/swagger

The guest stub runs in the same process and exposes:
- POST http://localhost:5000/guest/inbox — receives a confirmation delivery (not JWT-protected; simulates a guest device).
- GET  http://localhost:5000/guest/inbox — inspects received items and duplicate counter.
- POST http://localhost:5000/guest/mode with {"mode":"offline"} or {"mode":"online"} — toggles connectivity to test retries.

### 2. Authentication (JWT)

Obtain a token for the demo client before calling protected endpoints:

    curl -X POST http://localhost:5000/auth/token \
      -H "Content-Type: application/json" \
      -d '{"clientId":"demo","clientSecret":"demo"}'
    # → 200 {"token":"eyJhbGci..."}

`POST /bookings`, `GET /{code}` and `GET /bookings/{reservationId}/status` require `Authorization: Bearer <token>`.
The guest stub (`/guest/*`), `/health` and `/metrics` are intentionally not JWT-protected.

### 3. Frontend (Angular minimal UI)

    cd frontend
    npm install
    npm start
    # Opens http://localhost:4200 automatically with proxy.conf.json active

The UI includes:
- Auth (get JWT)
- Create Booking (POST /bookings)
- Check Delivery Status (GET /bookings/{reservationId}/status)
- Guest Inbox (GET /guest/inbox) with click-to-fill codes
- Lookup by Code (GET /{code})

### 4. End-to-end demo

    # 1. Get JWT
    TOKEN=$(curl -s -X POST http://localhost:5000/auth/token \
      -H "Content-Type: application/json" \
      -d '{"clientId":"demo","clientSecret":"demo"}' | jq -r .token)

    # 2. Put the guest offline
    curl -X POST http://localhost:5000/guest/mode \
      -H "Content-Type: application/json" -d '{"mode":"offline"}'

    # 3. Create a booking — note the code is NOT in the response
    curl -X POST http://localhost:5000/bookings \
      -H "Authorization: Bearer $TOKEN" \
      -H "Content-Type: application/json" \
      -d '{"reservationId":"R123","guest":"ana@example.com"}'
    # → 201 {"reservationId":"R123","status":"pending_delivery"}

    # 4. Watch logs: retries with exponential backoff

    # 5. Bring the guest online
    curl -X POST http://localhost:5000/guest/mode \
      -H "Content-Type: application/json" -d '{"mode":"online"}'

    # 6. Check guest inbox (1 delivery, 0 duplicates)
    curl http://localhost:5000/guest/inbox

    # 7. Check delivery status
    curl -H "Authorization: Bearer $TOKEN" \
      http://localhost:5000/bookings/R123/status

    # 8. Resolve the code
    curl -H "Authorization: Bearer $TOKEN" http://localhost:5000/<code>
    # → 200 {"reservationId":"R123","guest":"ana@example.com",...}

    # 9. Health and metrics
    curl http://localhost:5000/health
    curl http://localhost:5000/metrics

### 5. Automated chaos script

    cd scripts
    chmod +x chaos.sh
    ./chaos.sh

### 6. Docker (optional)

    cd Pentice.Backend/Pentice.Backend
    docker build -t pentice-booking .
    docker run -p 5000:5000 pentice-booking

### 7. Tests

    cd Pentice.Backend/Pentice.Backend.Tests
    dotnet test

Tests cover:
- Unit: code generation uniqueness/format, retry backoff calculation, atomic async store under concurrency, guest deduplication.
- Integration: full POST → offline retries → ACK → GET flow, concurrent POSTs produce unique codes, restart recovery, 404 on unknown code, POST never leaks the code, 401 without token.

---

## ASSUMPTIONS

Every gap in the brief was resolved explicitly.

- Delivery channel: HTTP webhook to a local guest stub at POST /guest/inbox. Observable, testable, no external service.
- ACK protocol: synchronous HTTP 200 from the guest stub within a 5s timeout.
- Retry policy: exponential backoff with jitter (1s, 2s, 4s… capped at 60s base, jitter up to +20%), no max attempts, because the brief says the confirmation must "eventually" reach the guest.
- Idempotency (two layers): server stops retrying after ACK and marks delivered; guest stub deduplicates by deliveryId and logs duplicates.
- Persistence: single bookings.json, atomic write via .tmp + rename, using File.WriteAllTextAsync / File.ReadAllTextAsync. Delivery state persisted with the booking so pending deliveries survive restarts.
- Code uniqueness: 36^5 alphanumeric via RandomNumberGenerator; collision check against store under SemaphoreSlim; retry on collision.
- POST response: 201 Created with {"reservationId": "...", "status": "pending_delivery"}. The code is never returned in the POST response.
- GET /:code: 200 with booking details, or 404 {"error":"code_not_found"}.
- Guest simulation: /guest/inbox with toggleable online/offline mode (offline returns 503 or times out).
- JWT auth: POST /auth/token issues an HS256 JWT for a demo client. POST /bookings, GET /{code} and GET /bookings/{id}/status require Bearer token. Guest stub, health and metrics are open by design.
- Delivery status endpoint: GET /bookings/{reservationId}/status returns status, attempts, lastAttemptAt.
- Rate limiting: fixed-window (10 req/min per IP) applied to POST /bookings.
- Observability: /health, structured logs via `ILogger<T>`, in-memory counters at /metrics.
- Input validation: basic required-field checks only (reservationId, guest).
- Concurrency: SemaphoreSlim around store reads/writes.
- Single process: one backend instance assumed.
- Background worker: BackgroundService polls pending deliveries.

---

## EXTRAS

Built beyond the core brief:

- Unit tests (xUnit + Moq + FluentAssertions): code generator, retry policy, async store concurrency, guest idempotency.
- Integration tests (`WebApplicationFactory<Program>`): full delivery flow, concurrent POSTs, restart recovery, no code leak, 404 path, 401 path.
- JWT authentication with demo token endpoint, protecting booking endpoints.
- Rate limiting on POST /bookings.
- Delivery status endpoint GET /bookings/{reservationId}/status.
- Health check GET /health.
- Metrics GET /metrics (in-memory counters: deliveries, failures, retries, latency).
- Structured logging for delivery attempts and retries.
- Dockerfile (multi-stage) for the backend.
- Chaos script scripts/chaos.sh automating offline → retries → online → single delivery.
- Angular standalone UI with dark theme, proxy.conf.json, npm start auto-open, Guest Inbox view and click-to-fill code lookup.

---

## NOT BUILT

What was deliberately left out, and why.

- Dead-letter queue: brief prioritizes "eventually reach the guest"; infinite retry with capped backoff chosen. DLQ after N attempts is the next step.
- Multi-instance support: single process assumed; no distributed lock or shared store.
- SSE / WebSocket notifications: guest ACK is the source of truth; not required by the brief.
- Full UI / routing / state management: Angular page remains minimal per the brief ("UI is optional").
- Exhaustive input validation / schema validation library: only required-field checks.
- Crash recovery beyond atomic rename: if the process dies mid-write, .tmp is discarded; last committed bookings.json is used. No journaling.
- Multi-channel delivery (push/email): only the webhook channel is simulated.
- Refresh tokens / token revocation / RBAC: JWT is demo-grade HS256 with a single demo client.
- Prometheus exporter: counters exposed as JSON at /metrics rather than Prometheus text format.

---

## AI LOG

Honest record of how AI was used. Every line is owned and understood.

- Tools: Claude (architecture, code review, README drafting), GitHub Copilot (boilerplate).
- Key prompts:
  - "Design a BackgroundService in .NET 8 that retries HTTP delivery with exponential backoff and jitter, persisting state to a JSON file."
  - "Review this SemaphoreSlim usage for race conditions in an async file store."
  - "Generate an Angular standalone component with a form to POST /bookings and an input to GET /:code."
  - "Draft ASSUMPTIONS and NOT BUILT sections for this brief: [brief]."
  - "Generate xUnit integration tests using WebApplicationFactory for a minimal API with background worker."
- Accepted as-is: BackgroundService skeleton, exponential backoff formula (verified against Microsoft docs).
- Corrected: AI suggested File.ReadAllText (sync) inside the worker; replaced with File.ReadAllTextAsync.
- Rejected: AI proposed System.Threading.Timer instead of BackgroundService.
- Rejected: AI suggested including the code in the POST response "for convenience".
- Rejected: AI suggested adding SQLite for persistence.

---

## TIME SPENT

- Total: 3h 50m (within the 4h limit).
- Breakdown:
  - Fase 0 — Assumptions & README draft: 30 min
  - Fase 1 — Backend core (API + async store + code gen + guest stub + worker): 50 min
  - Fase 2 — Unit + integration tests: 33 min
  - Fase 3 — JWT, health, status, rate limiting, Docker, chaos script: 60 min
  - Fase 4 — Angular minimal UI: 30 min
  - Fase 5 — README final + verification: 27 min
- Note: The 48h window started on Dec 28. Work was done in focused sessions. Total active work: 3h 50m.