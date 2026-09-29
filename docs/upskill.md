# Restaurant Reservations Upskill Notes

## Core patterns

- Availability is a constrained-resource search over time intervals and table capacity.
- Interval overlap is `new_start < existing_end AND new_end > existing_start`.
- Try exact table fits before combinations to avoid wasting large tables.
- Public booking widgets should be embeddable and tenant-scoped.
- SMS should be queued after commit, not sent inside the transaction.

## Production checklist

- Index reservations by table and time range.
- Add buffers for turn time and cleaning time.
- Track no-shows and cancellation windows.
- Make widget origins configurable.
- Add host override flows with audit logging.

## Interview prompts

- How do you assign a party of six if only two two-tops and one four-top are free?
- Why is interval overlap easy to get wrong?
- What makes an embeddable widget different from an internal app?
- How would you handle a guest changing party size?
