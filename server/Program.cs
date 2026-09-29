var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy.AllowAnyHeader().AllowAnyMethod().AllowAnyOrigin()));
var app = builder.Build();
app.UseCors();

var tables = new List<DiningTable>
{
    new("t1", "Window 1", 2),
    new("t2", "Window 2", 2),
    new("t3", "Booth 3", 4),
    new("t4", "Family 4", 6)
};
var reservations = new List<Reservation>
{
    new("res-1", "Avery Stone", "+15550101", 4, DateTimeOffset.UtcNow.Date.AddHours(19), DateTimeOffset.UtcNow.Date.AddHours(20).AddMinutes(30), new[] { "t3" }, ReservationStatus.Confirmed)
};
var turnTime = TimeSpan.FromMinutes(90);

app.MapGet("/api/tables", () => Results.Ok(tables));

app.MapGet("/api/availability", (DateTimeOffset startsAt, int partySize) =>
{
    var slots = Enumerable.Range(0, 10)
        .Select(index => startsAt.Date.AddHours(17).AddMinutes(index * 30))
        .Select(slot => new AvailableSlot(slot, FindTables(slot, slot.Add(turnTime), partySize)))
        .Where(slot => slot.TableIds.Length > 0);
    return Results.Ok(slots);
});

app.MapPost("/api/reservations", (CreateReservationRequest request) =>
{
    var endsAt = request.StartsAt.Add(turnTime);
    var tableIds = FindTables(request.StartsAt, endsAt, request.PartySize);
    if (tableIds.Length == 0) return Results.Conflict("No table combination is available.");

    var reservation = new Reservation($"res-{reservations.Count + 1}", request.GuestName, request.Phone, request.PartySize, request.StartsAt, endsAt, tableIds, ReservationStatus.Confirmed);
    reservations.Add(reservation);
    return Results.Created($"/api/reservations/{reservation.Id}", new { reservation, sms = "twilio-test-message-queued" });
});

app.MapGet("/api/host/reservations", (DateOnly date) =>
    Results.Ok(reservations.Where(item => DateOnly.FromDateTime(item.StartsAt.Date) == date).OrderBy(item => item.StartsAt)));

app.MapPost("/api/reservations/{reservationId}/no-show", (string reservationId) =>
{
    var reservation = reservations.FirstOrDefault(item => item.Id == reservationId);
    if (reservation is null) return Results.NotFound();
    reservation.Status = ReservationStatus.NoShow;
    return Results.Ok(reservation);
});

app.Run();

string[] FindTables(DateTimeOffset startsAt, DateTimeOffset endsAt, int partySize)
{
    var free = tables.Where(table => IsFree(table.Id, startsAt, endsAt)).OrderBy(table => table.Capacity).ToArray();
    var exact = free.FirstOrDefault(table => table.Capacity >= partySize);
    if (exact is not null) return new[] { exact.Id };

    var combo = new List<DiningTable>();
    foreach (var table in free)
    {
        combo.Add(table);
        if (combo.Sum(item => item.Capacity) >= partySize) return combo.Select(item => item.Id).ToArray();
    }
    return Array.Empty<string>();
}

bool IsFree(string tableId, DateTimeOffset startsAt, DateTimeOffset endsAt) =>
    reservations.Where(reservation => reservation.Status == ReservationStatus.Confirmed && reservation.TableIds.Contains(tableId))
        .All(reservation => endsAt <= reservation.StartsAt || startsAt >= reservation.EndsAt);

record DiningTable(string Id, string Name, int Capacity);
class Reservation(string id, string guestName, string phone, int partySize, DateTimeOffset startsAt, DateTimeOffset endsAt, string[] tableIds, ReservationStatus status)
{
    public string Id { get; } = id;
    public string GuestName { get; } = guestName;
    public string Phone { get; } = phone;
    public int PartySize { get; } = partySize;
    public DateTimeOffset StartsAt { get; } = startsAt;
    public DateTimeOffset EndsAt { get; } = endsAt;
    public string[] TableIds { get; } = tableIds;
    public ReservationStatus Status { get; set; } = status;
}
record AvailableSlot(DateTimeOffset StartsAt, string[] TableIds);
record CreateReservationRequest(string GuestName, string Phone, int PartySize, DateTimeOffset StartsAt);
enum ReservationStatus { Confirmed, Seated, Completed, NoShow, Cancelled }
