# Pentice — Booking Confirmation Delivery

A booking confirmation delivery system built for the Pentice Senior Software Engineer code challenge.

**Stack:** .NET 8 (ASP.NET Core Minimal API) · Angular 17 (standalone, minimal UI) · File-based async persistence · No database.

---

## HOW TO RUN

### Prerequisites

- .NET 8 SDK
- Node 20+ and Angular CLI 17+ (for the UI)
- Docker (optional, for containerized run)

### 1. Backend + Guest Stub

    cd backend
    dotnet run
    # API listens on http://localhost:5000 (or check launchSettings.json)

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

POST /bookings and GET /:code require Authorization: Bearer <token>.

### 3. Frontend (Angular minimal UI)

    cd frontend
    npm install
    ng serve
    # UI at http://localhost:4200

The UI has a form to request a token + POST /bookings, and an input to GET /:code.

### 4. End-to-end demo

    # 1. Get JWT
    TOKEN=$(curl -s -X POST http://localhost:5000/auth/token \
      -H "Content-Type: application/json" \
      -d '{"clientId":"demo","clientSecret":"demo"}' | jq -r .token)

    # 2. Create a booking — note the code is NOT in the response
    curl -X POST http://localhost:5000/bookings \
      -H "Authorization: Bearer $TOKEN" \
      -H "Content-Type: application/json" \
      -d '{"reservationId":"R123","guest":"ana@example.com"}'
    # → 201 {"reservationId":"R123","status":"pending_delivery"}

    # 3. Put the guest offline
    curl -X POST http://localhost:5000/guest/mode \
      -H "Content-Type: application/json" -d '{"mode":"offline"}'

    # 4. Watch logs: retries with exponential backoff

    # 5. Bring the guest online
    curl -X POST http://localhost:5000/guest/mode \
      -H "Content-Type: application/json" -d '{"mode":"online"}'

    # 6. Check guest inbox (1 delivery, 0 duplicates)
    curl http://localhost:5000/guest/inbox

    # 7. Check delivery status
    curl -H "Authorization: Bearer $TOKEN" \
      http://localhost:5000/bookings/R123/status

    # 8. Resolve the code (grab it from inbox or logs)
    curl -H "Authorization: Bearer $TOKEN" http://localhost:5000/<code>
    # → 200 {"reservationId":"R123","guest":"ana@example.com",...}

    # 9. Health check
    curl http://localhost:5000/health

### 5. Automated chaos script

    chmod +x scripts/chaos.sh
    ./scripts/chaos.sh

Runs the full offline → retries → online → single delivery → code resolution flow automatically.

### 6. Docker (optional)

    docker build -t pentice-booking ./backend
    docker run -p 5000:5000 pentice-booking

### 7. Tests

    cd backend
    dotnet test

Tests cover:
- Unit: code generation uniqueness/format, retry backoff calculation, atomic async store under concurrency, guest deduplication.
- Integration: full POST → offline retries → ACK → GET flow, concurrent POSTs produce unique codes, restart recovery from persisted file, 404 on unknown code, POST never leaks the code.

---

## ASSUMPTIONS

Every gap in the brief was resolved explicitly.

- Delivery channel: HTTP webhook to a local guest stub at POST /guest/inbox. Observable, testable, no external service.
- ACK protocol: synchronous HTTP 200 from the guest stub within a 5s timeout. No separate async ACK endpoint — the brief does not require one.
- Retry policy: exponential backoff with jitter (1s, 2s, 4s… capped at 60s), no max attempts, because the brief says the confirmation must "eventually" reach the guest. Per-attempt timeout: 5s; a timeout counts as a failed attempt.
- Idempotency (two layers):
  1. Server stops retrying after ACK and marks delivery delivered.
  2. Guest stub deduplicates by deliveryId and logs duplicates.
- Persistence: single bookings.json, atomic write via .tmp + rename, using File.WriteAllTextAsync / File.ReadAllTextAsync (async I/O). Delivery state (pending / delivered, attempts, lastAttemptAt) persisted with the booking so pending deliveries survive restarts.
- Code uniqueness: 36^5 alphanumeric via RandomNumberGenerator; collision check against store under SemaphoreSlim; retry on collision.
- POST response: 201 Created with {"reservationId": "...", "status": "pending_delivery"}. The code is never returned in the POST response.
- GET /:code: 200 with booking details, or 404 {"error":"code_not_found"}.
- Guest simulation: /guest/inbox with toggleable online / offline mode (offline returns 503 or times out). GET /guest/inbox exposes received items and duplicate count.
- JWT auth: POST /auth/token issues an HS256 JWT for a demo client. POST /bookings and GET /:code require Authorization: Bearer <token>. The guest stub (/guest/inbox, /guest/mode) is intentionally not JWT-protected because it simulates a guest device, not an API client.
- Delivery status endpoint: GET /bookings/{reservationId}/status returns status, attempts, lastAttemptAt for client observability.
- Rate limiting: fixed-window (10 req/min per IP) applied to POST /bookings.
- Observability: /health reports status and pending delivery count; structured logs via ILogger<T> for delivery attempts and retries; in-memory counters exposed at /metrics.
- Input validation: basic required-field checks only (reservationId, guest).
- Concurrency: SemaphoreSlim around store reads/writes to avoid races between concurrent POSTs and the background worker.
- Single process: one backend instance assumed; no distributed lock or shared store.
- Background worker: BackgroundService polls pending deliveries; idiomatic .NET, handles cancellation cleanly.

---

## EXTRAS

Built beyond the core brief:

- Unit tests (xUnit + Moq + FluentAssertions): code generator, retry policy, async store concurrency, guest idempotency.
- Integration tests (WebApplicationFactory<Program>): full delivery flow, concurrent POSTs, restart recovery, no code leak, 404 path.
- JWT authentication with demo token endpoint, protecting the booking endpoints.
- Rate limiting on POST /bookings.
- Delivery status endpoint GET /bookings/{reservationId}/status.
- Health check GET /health.
- Metrics GET /metrics (in-memory counters: deliveries, failures, retries, latency).
- Structured logging for delivery attempts and retries.
- Dockerfile (multi-stage) for the backend.
- Chaos script scripts/chaos.sh automating offline → retries → online → single delivery.
- Angular minimal UI: token acquisition, booking form, code lookup.

---

## NOT BUILT

What was deliberately left out, and why.

- Dead-letter queue: brief prioritizes "eventually reach the guest"; infinite retry with capped backoff chosen. DLQ after N attempts is the next step.
- Multi-instance support: single process assumed; no distributed lock or shared store.
- SSE / WebSocket notifications: guest ACK is the source of truth; not required by the brief.
- Full UI / routing / state management: Angular page remains minimal per the brief ("UI is optional").
- Exhaustive input validation / schema validation library: only required-field checks.
- Crash recovery beyond atomic rename: if the process dies mid-write, .tmp is discarded; last committed bookings.json is used. No journaling.
- Multi-channel delivery (push/email): only the webhook channel is simulated; brief says "choose a channel".
- Refresh tokens / token revocation / RBAC: JWT is demo-grade HS256 with a single demo client, sufficient for the challenge scope.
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
- Corrected: AI suggested File.ReadAllText (sync) inside the worker; replaced with File.ReadAllTextAsync to satisfy the async requirement.
- Rejected: AI proposed System.Threading.Timer instead of BackgroundService; rejected because BackgroundService is idiomatic and handles cancellation.
- Rejected: AI suggested including the code in the POST response "for convenience"; rejected because the brief explicitly forbids it.
- Rejected: AI suggested adding SQLite for persistence; rejected because the brief says "do not use a database".

---

## TIME SPENT

- Total: [Xh Ym] (e.g., 4h 55m).
- Breakdown:
  - Fase 0 — Assumptions & README draft: 20 min
  - Fase 1 — Backend core (API + async store + code gen + guest stub + worker): 1h 30m
  - Fase 2 — Unit + integration tests: 1h
  - Fase 3 — JWT, health, status, rate limiting, Docker, chaos script: 1h
  - Fase 4 — Angular minimal UI: 35 min
  - Fase 5 — README final + verification: 30 min
- Note: The 48h window started on Dec 28. Work was done in focused sessions. [Update with honest total time spent].