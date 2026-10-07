# Restaurant Reservations (.NET) Upskill Notes

This is the ASP.NET Core minimal API + React twin of the TypeScript `28-restaurant-reservations` ([elirc/newcodex3-28-restaurant-reservations](https://github.com/elirc/newcodex3-28-restaurant-reservations)). The whole server is [Program.cs](../server/Program.cs) (87 lines). Read it top to bottom, then use this guide. Nothing was run with `dotnet`; framework-default behaviour is marked **(verify)**.

## What Is Actually Here

- Tables ([L6-L12](../server/Program.cs#L6-L12)): `t1` Window 1 (2), `t2` Window 2 (2), `t3` Booth 3 (4), `t4` Family 4 (6).
- One reservation ([L13-L16](../server/Program.cs#L13-L16)): `res-1`, Avery Stone, party of 4, on `t3`, `Confirmed`, from `DateTimeOffset.UtcNow.Date.AddHours(19)` to `.AddHours(20).AddMinutes(30)`.
- `turnTime` is a 90-minute constant ([L17](../server/Program.cs#L17)).
- `Reservation` is a class so `Status` can be mutated ([L74-L84](../server/Program.cs#L74-L84)); statuses are `Confirmed`, `Seated`, `Completed`, `NoShow`, `Cancelled` ([L87](../server/Program.cs#L87)).

## Endpoint Map

| Method + path | Lines | Behavior |
| --- | --- | --- |
| `GET /api/tables` | [L19](../server/Program.cs#L19) | All tables |
| `GET /api/availability?startsAt=&partySize=` | [L21-L28](../server/Program.cs#L21-L28) | Ten slots from 17:00 to 21:30 on the date of `startsAt`, each with an assignment; empty slots dropped |
| `POST /api/reservations` | [L30-L39](../server/Program.cs#L30-L39) | Assign tables, 409 if none, create `Confirmed` |
| `GET /api/host/reservations?date=` | [L41-L42](../server/Program.cs#L41-L42) | Reservations whose start date equals `date`, by start time |
| `POST /api/reservations/{reservationId}/no-show` | [L44-L50](../server/Program.cs#L44-L50) | Sets `NoShow`, 404 if unknown |

## Trace: Booking A Party Of Seven

1. `POST /api/reservations` with `{ "guestName": "Lee", "phone": "+15550199", "partySize": 7, "startsAt": "<today> 18:00" }`. `endsAt = startsAt + 90 min` ([L32](../server/Program.cs#L32)).
2. `FindTables` ([L54-L67](../server/Program.cs#L54-L67)): keep tables that are free for the interval ([L56](../server/Program.cs#L56)), sorted by capacity. `IsFree` ([L69-L71](../server/Program.cs#L69-L71)) treats a table as free when every `Confirmed` reservation on it ends at or before the new start or starts at or after the new end: the half-open overlap test written as its negation. At 18:00 to 19:30, `t3` overlaps `res-1` (19:00 to 20:30), so the free tables are `t1`, `t2`, `t4`.
3. No single free table seats 7 ([L57](../server/Program.cs#L57)), so the loop adds `t1` (2), `t2` (4), `t4` (10) and returns `t1, t2, t4` ([L60-L65](../server/Program.cs#L60-L65)).
4. Create `res-2` ([L36-L37](../server/Program.cs#L36-L37)) and return it with the fake SMS status ([L38](../server/Program.cs#L38)).

With every table free, the same request would return `t1, t2, t3` (8 seats over three tables), whereas the TS twin's search picks `T1+T4` (8 seats over two tables). Both verified by running the two algorithms in Node.

## Compared With The TypeScript Twin

| Concern | TypeScript twin | This .NET twin |
| --- | --- | --- |
| Identity | None | None |
| Restaurants | Many, by slug, each with turn time and (unused) time zone | One implicit restaurant |
| Availability | Options for one requested time (up to five combinations) | Ten fixed evening slots, one assignment each |
| Assignment | All combinations of up to 3 tables, least total capacity then fewest tables | Smallest fitting single table, else greedy running sum with no table limit |
| Largest party (seed tables) | 12 (three-table cap) | 14 (all four tables) |
| Blocking statuses | `BOOKED`, `SEATED` | `Confirmed` only (`Seated` would not block) |
| Overlap | Half-open, Prisma query | Half-open, LINQ |
| SMS | Twilio client in test mode, called inside the DB transaction | A string in the response |
| Host view | Floor at an instant, with guest phone numbers | List for a date, with guest phone numbers |
| Unknown reservation on no-show | 500 (Prisma `P2025`) | 404 |

## Findings Worth Discussing

1. **Greedy assignment wastes tables.** Adding free tables smallest-first ([L60-L65](../server/Program.cs#L60-L65)) seats a party of 7 at three tables when two would do, and can tie up every two-top in the room. There is also no cap: a party of 14 takes all four tables (verified). Compare the TS twin's search, which minimizes total capacity, then table count.
2. **Non-positive party sizes are booked.** `partySize` has no validation; for 0 or a negative number the first free table satisfies `Capacity >= partySize` ([L57](../server/Program.cs#L57)), so a "party of -3" books `t1` (verified).
3. **`Seated` does not block a table.** `IsFree` only considers `Confirmed` ([L70](../server/Program.cs#L70)). Nothing sets `Seated` yet, but the moment a host seats a party their table becomes bookable. The TS twin blocks both `BOOKED` and `SEATED`.
4. **Server-local time sneaks in.** `DateTimeOffset.Date` returns a `DateTime` (date only, kind `Unspecified`), and the seed and slot code add hours to it and convert back to `DateTimeOffset` ([L15](../server/Program.cs#L15), [L24](../server/Program.cs#L24)). That implicit conversion uses the **server's local offset** **(verify)**, so "17:00" means 17:00 wherever the server runs, not in the restaurant's zone (which is not modelled at all). The host list compares `StartsAt.Date` with a `DateOnly` ([L42](../server/Program.cs#L42)), which uses each reservation's own offset.
5. **Availability ignores the requested time.** Only the date of `startsAt` is used ([L24](../server/Program.cs#L24)); every request returns the same 17:00 to 21:30 window.
6. **No authorization.** The host list exposes names and phone numbers ([L41-L42](../server/Program.cs#L41-L42)); anyone can mark a no-show.
7. **No lifecycle beyond no-show.** No cancel, seat, or complete endpoints; `NoShow` can be set on any status, including future or cancelled reservations ([L48](../server/Program.cs#L48)).
8. **Races.** `List<T>` with check-then-add ([L33-L37](../server/Program.cs#L33-L37)) can double-book under concurrent requests, and ids come from `Count + 1`.
9. **Fake SMS.** `twilio-test-message-queued` ([L38](../server/Program.cs#L38)) describes a queue that does not exist.

## Exercises

Each **Check** runs with `grep` or plain Node; no `dotnet` needed.

1. **Count endpoints.** **Check:** `grep -c "app.Map" server/Program.cs` prints `5`.

2. **Find every status filter.** **Check:** `grep -n "ReservationStatus\." server/Program.cs` prints lines 15, 36, 48, and 70; only line 70 is a read, and it checks `Confirmed` alone.

3. **Port `FindTables` and reproduce Findings 1 and 2.**
   ```js
   import test from "node:test";
   import assert from "node:assert/strict";
   const tables = [{ id: "t1", capacity: 2 }, { id: "t2", capacity: 2 }, { id: "t3", capacity: 4 }, { id: "t4", capacity: 6 }];
   function findTables(free, partySize) {                                  // Program.cs L54-L67
     const sorted = [...free].sort((a, b) => a.capacity - b.capacity);
     const exact = sorted.find((t) => t.capacity >= partySize);
     if (exact) return [exact.id];
     const combo = [];
     for (const t of sorted) { combo.push(t); if (combo.reduce((s, x) => s + x.capacity, 0) >= partySize) return combo.map((x) => x.id); }
     return [];
   }
   test("greedy", () => {
     assert.deepEqual(findTables(tables, 7), ["t1", "t2", "t3"]);
     assert.deepEqual(findTables(tables, 14), ["t1", "t2", "t3", "t4"]);
     assert.deepEqual(findTables(tables, -3), ["t1"]);
   });
   ```
   **Check:** `node --test` reports `# pass 1`.

4. **Beat the greedy rule.** Goal: write `bestTables(free, partySize, maxTables)` that minimizes total capacity, then table count.
   **Check:** `bestTables(tables, 7, 3)` returns two tables with 8 seats (`t1` or `t2` with `t4`); `bestTables(tables, 0, 3)` and `bestTables(tables, 15, 3)` return `[]` after you add a `partySize >= 1` guard.

5. **Half-open overlap around the seeded booking.** **Check:** with `isFree = (s, e) => e <= 19 * 60 || s >= 20 * 60 + 30` (minutes since midnight, the negated predicate at [L71](../server/Program.cs#L71)), a 17:30 to 19:00 booking is free, 18:00 to 19:30 is not, and 20:30 to 22:00 is free.

6. **Make "Seated" block.** **Check:** your rewrite of [L70](../server/Program.cs#L70) treats `Confirmed` and `Seated` as blocking and `NoShow`, `Cancelled`, `Completed` as free, and you can say why `NoShow` should free the table.

7. **Restaurant-local slots.** Goal: remove the dependency on server-local time.
   **Check:** your design stores the restaurant's IANA zone, builds each slot with `TimeZoneInfo.ConvertTimeToUtc` from a `DateOnly` plus a `TimeOnly`, and returns `DateTimeOffset` values whose offset is the restaurant's, not the server's.

## Interview Prompts Grounded In This Code

- Greedy smallest-first vs exhaustive search for table combinations: when is greedy good enough, and what does it cost here (Finding 1)?
- Why should `Seated` block a table but `NoShow` free it?
- What goes wrong when date math silently uses the server's local time zone (Finding 4)?
- How would you stop two hosts from booking the last table at the same moment, first in this in-memory app and then with a database?

## Verification Notes

Refined on 2026-10-06. Line references were read from source. Findings 1 and 2, the party-of-7 comparison with the TS twin, and Exercises 3 and 5 were checked by porting `FindTables` and `IsFree` to JavaScript (`node --test`, 3 tests passing). The Exercise 1 and 2 greps were run. `dotnet` was not run; **(verify)** items describe expected framework behaviour.
