# 28. Restaurant Reservation System (.NET + React)

ASP.NET Core minimal API and React TypeScript twin of the reservation system in [elirc/newcodex3-28-restaurant-reservations](https://github.com/elirc/newcodex3-28-restaurant-reservations): a table list, evening availability slots with a 90-minute turn time, table assignment (single table or a combination), reservation creation, a host list by date, and no-show marking.

## What is actually inside

- **One server file.** [server/Program.cs](server/Program.cs) (87 lines): five endpoints, a table-assignment function, an overlap check, and the model types. In-memory seed: four tables (2, 2, 4, and 6 seats) and one confirmed reservation on the four-top from 19:00 to 20:30 today.
- **No packages.** [RestaurantReservations.Api.csproj](server/RestaurantReservations.Api.csproj) targets `net8.0` with only the Web SDK: no database, no Twilio, no authentication. The "SMS" is the literal string `twilio-test-message-queued` in the create response.
- **Assignment rule**: the smallest free table that fits; otherwise free tables are added smallest-first until their capacity covers the party.
- **The React client is a static mock** with hard-coded slot buttons and table cards. It never calls the API.

## Running it

Not run for this guide. With the .NET 8 SDK, `dotnet run --project server` should start the API. The client is a standalone Vite package whose `tsconfig.json` extends `../../../tsconfig.base.json` from the parent monorepo [elirc/newcodex3](https://github.com/elirc/newcodex3).

## Production direction (not implemented here)

- Reservations as intervals with overlaps rejected per assigned table, ideally by the database.
- Exact fits before combinations; combinations limited to tables that can physically be joined.
- An isolated, embeddable booking widget; SMS sent through a queue after the reservation commits.

[docs/upskill.md](docs/upskill.md) walks every endpoint with line references, lists verified defects, compares the assignment algorithm with the TypeScript twin's search, and gives exercises with Checks that run without `dotnet`.
