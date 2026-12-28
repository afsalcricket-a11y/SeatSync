# SeatSync

\## Double-Booking Prevention \& Concurrency Guarantees



SeatSync.API protects seat reservations across three layers:



1\. \*\*Temporary Seat Locking \& Expiry (`BookingService.LockSeatAsync`)\*\* — Locks a seat for 5 minutes for a single user, auto-releases expired or null-expiry locks, and returns `409 Conflict` if the seat is already booked or held by another user.

2\. \*\*Optimistic Concurrency \& Idempotency (`AppDbContext` + `ConfirmBookingAsync`)\*\* — Tracks `RowVersion` as an EF Core concurrency token on both `Seat` and `Wallet`, wraps wallet debit + transaction logging + booking creation in a database transaction, scopes `IdempotencyKey` to the user and seat so retries do not double-charge or leak across users, and handles `DbUpdateException` races cleanly with `200` (valid retry) or `409 Conflict`.

3\. \*\*Database-Level Unique Constraint (SQLite)\*\* — Enforces a filtered unique index on `Bookings.SeatId` where `"Status" = 'Confirmed'` so two confirmed bookings cannot exist for the same seat even under concurrent requests with different idempotency keys.



\## Screenshots



\### Passing Unit \& Concurrency Tests (`dotnet test`)

!\[7 passing xUnit tests in SeatSync.Tests](docs/screenshots/dotnet-test-pass.png)



\### User A Locks Seat A1 (`200 OK`)

!\[200 OK response locking Seat A1](docs/screenshots/scalar-200-lock.png)



\### User B Blocked (`409 Conflict`)

!\[409 Conflict response on duplicate seat lock](docs/screenshots/scalar-409-conflict.png)

