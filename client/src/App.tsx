const tables = [
  { name: "Window 1", capacity: 2, status: "Open" },
  { name: "Window 2", capacity: 2, status: "Open" },
  { name: "Booth 3", capacity: 4, status: "Reserved 7:00" },
  { name: "Family 4", capacity: 6, status: "Open" }
];

export default function App() {
  return (
    <main>
      <header>
        <h1>Reservations</h1>
        <p>Availability checks turn times, overlaps, and table combinations.</p>
      </header>

      <section className="slots">
        {["5:00", "5:30", "6:00", "8:30"].map((slot) => (
          <button key={slot}>{slot} PM available</button>
        ))}
      </section>

      <section className="floor">
        {tables.map((table) => (
          <article key={table.name}>
            <strong>{table.name}</strong>
            <span>{table.capacity} seats</span>
            <p>{table.status}</p>
          </article>
        ))}
      </section>

      <aside>
        <strong>SMS confirmation</strong>
        <p>Twilio test message queued after the reservation transaction commits.</p>
      </aside>
    </main>
  );
}
