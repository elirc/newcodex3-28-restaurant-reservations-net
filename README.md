# 28. Restaurant Reservation System (.NET + React)

ASP.NET Core and React TypeScript clone for table inventory, slot availability, public booking, host dashboard, no-shows, and SMS confirmations.

## What is inside

- Minimal API with tables, turn-time availability, table combinations, overlap checks, reservation creation, no-show tracking, and SMS queue output.
- React host dashboard with available slots and floor view cards.
- Docs covering constrained-resource algorithms, interval queries, embeddable widgets, and Twilio-style SMS boundaries.

## Production architecture

- Model reservations as intervals and reject overlaps for any assigned table.
- Search table combinations when no single table can fit the party.
- Keep the public booking widget isolated and embeddable.
- Send SMS through a queue after reservation commit.
