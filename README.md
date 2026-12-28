<div align="center">

# 🎟️ SeatSync
### Real-Time Event Seat Booking & Concurrency Control Engine

[![.NET](https://img.shields.io/badge/.NET-ASP.NET%20Core%20Web%20API-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![SignalR](https://img.shields.io/badge/Real--Time-SignalR%20WebSockets-0078D4?style=for-the-badge&logo=microsoft&logoColor=white)](https://learn.microsoft.com/aspnet/core/signalr/)
[![React](https://img.shields.io/badge/Frontend-React%20%2B%20Vite-61DAFB?style=for-the-badge&logo=react&logoColor=black)](https://react.dev/)
[![SQLite](https://img.shields.io/badge/Database-SQLite%20%2B%20EF%20Core-003B57?style=for-the-badge&logo=sqlite&logoColor=white)](https://www.sqlite.org/)
[![xUnit](https://img.shields.io/badge/Testing-xUnit%20Concurrency%20Tests-2EA44F?style=for-the-badge)](https://xunit.net/)

*High-concurrency stadium & event ticket booking system designed to eliminate double-booking race conditions through real-time WebSocket broadcasts, atomic seat locking, and idempotent wallet transactions.*

</div>

---

## ⚡ Why SeatSync?

In high-demand ticket sales (such as IPL finals or concerts), multiple users frequently click the exact same seat within milliseconds. Without strict concurrency control, standard APIs either overwrite bookings or charge multiple users for one seat.

**SeatSync** solves this end-to-end:
- **Instant Visual Sync:** When User A selects a seat, every connected browser immediately sees that seat turn **Locked (Yellow)** via **ASP.NET Core SignalR**—no page refresh required.
- **Race-Condition Guard (`409 Conflict`):** If User B sends a simultaneous lock or booking request for the same seat, the backend rejects the collision with an explicit `409 Conflict` response.
- **Idempotent Wallet Payments:** Confirming a booking atomically deducts ticket cost from the user's wallet, records a `WalletTransaction`, transitions the seat to **Booked (Red)** across all clients, and prevents duplicate charges on network retries.
- **Automated Concurrency Verification:** Backed by **xUnit** integration tests verifying multi-user lock conflicts, stale `RowVersion` collisions, idempotency, and database-level uniqueness against the exact same seat.

---

## 🏗️ System Architecture

```text
┌─────────────────────────┐         HTTP REST (JSON)         ┌─────────────────────────────┐
│   React + Vite Client   │ ───────────────────────────────► │   ASP.NET Core Web API      │
│  (Live Stadium Grid)    │ ◄─────────────────────────────── │  (Controllers & Services)   │
└───────────┬─────────────┘      409 Conflict / 200 OK       └──────────────┬──────────────┘
            │                                                               │
            │                 SignalR Hub (/hubs/seats)                     │ EF Core
            └─────────────── Real-Time Seat State Broadcast ────────────────┤
                                                                            ▼
                                                             ┌─────────────────────────────┐
                                                             │       SQLite Database       │
                                                             │  Events • Seats • Bookings  │
                                                             │    Users • Wallets • Txns   │
                                                             └─────────────────────────────┘
```

---

## 🛡️ Double-Booking Prevention & Concurrency Guarantees

SeatSync protects seat reservations across three layers:

1. **Temporary Seat Locking & Expiry (`BookingService.LockSeatAsync`)** — Locks a seat for 5 minutes for a single user, auto-releases expired or null-expiry locks, and returns `409 Conflict` if the seat is already booked or held by another user.
2. **Optimistic Concurrency & Idempotency (`AppDbContext` + `ConfirmBookingAsync`)** — Configures `RowVersion` as an EF Core concurrency token on both `Seat` and `Wallet`, wraps wallet debit + `WalletTransaction` logging + `Booking` creation in an ACID transaction, scopes `IdempotencyKey` to the user and seat so retries do not double-charge or leak across users, and handles `DbUpdateConcurrencyException` / `DbUpdateException` races cleanly with `200` (valid retry) or `409 Conflict`.
3. **Database-Level Unique Constraint (SQLite)** — Enforces a filtered unique index on `Bookings.SeatId` where `"Status" = 'Confirmed'` so two confirmed bookings cannot exist for the same seat even under requests with different idempotency keys.

---

## 🧪 Automated Test Suite (`SeatSync.Tests`)

7 passing xUnit tests (`net10.0`, in-memory SQLite) in `SeatSync.Tests/BookingConcurrencyTest.cs`:
- Rejects locking a seat already held by another user (`409 Conflict`)
- Rolls back wallet deduction on insufficient balance (`400 Bad Request`)
- Handles duplicate `IdempotencyKey` retries without double charging (`200 OK`)
- Auto-releases locks with a `null` expiry timestamp so another user can lock the seat
- Blocks reusing another user's `IdempotencyKey` (`409 Conflict`)
- Detects stale `RowVersion` concurrent lock updates (`409 Conflict`)
- Enforces the SQLite unique index against a second `Confirmed` booking on the same seat

---

## 📸 Screenshots

### Passing Unit & Concurrency Tests (`dotnet test`)
![7 passing xUnit tests in SeatSync.Tests](docs/screenshots/dotnet-test-pass.png)

### User A Locks Seat A1 (`200 OK` — Scalar API)
![200 OK response locking Seat A1](docs/screenshots/scalar-200-lock.png)

### User B Blocked on Duplicate Seat Lock (`409 Conflict` — Scalar API)
![409 Conflict response on duplicate seat lock](docs/screenshots/scalar-409-conflict.png)
