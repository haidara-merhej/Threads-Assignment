# Assignment 02 — Answers


## What is wrong

### R1 — Observed Output

I ran the project multiple times and got different results:

- Run 1: Booked=33, TablesLeft=-26
- Run 2: Booked=19, TablesLeft=-14
- Run 3: Booked=34, TablesLeft=-29
- Run 4: Booked=26, TablesLeft=-12
- Run 5: Booked=1, TablesLeft=4
- Run 6: Booked=3, TablesLeft=2

### R2 — Problems

The booking system has several concurrency problems:

1. **Condition Check:** Multiple threads can pass the availability check before any of them updates `TablesLeft`, 
allowing more customers to book than the available tables.

2. **Lost Updates:** Multiple threads can read the same value and update it concurrently, causing some updates to be lost. This affects both `TablesLeft--` and `Booked++`, resulting in incorrect final values.

## How you fixed it

I used `System.Threading.Lock` to protect the booking operation.

The lock ensures that only thread can execute the booking operation at a time.

The following operations are now executed inside the same critical section:

1. Checking whether tables are available.
2. Decrementing `TablesLeft`.
3. Incrementing `Booked`.

This prevents multiple threads from passing the availability check simultaneously and prevent lost updates when modifying shared variables.

-Run: Booked=5, TablesLeft=0
