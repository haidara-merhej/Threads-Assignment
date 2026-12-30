# Assignment 04 — Answers

Student name:  
Group / ID:

## Why Expected and Actual disagree

`Views++` is not an atomic operation. It consists of three steps: reading the current value, incrementing it, and writing the updated value.

When multiple threads execute this operation concurrently, a race condition can occur. Two threads may read the same value and overwrite each other's updates, resulting in lost updates.

## What you changed

I replaced `Views++` with `Interlocked.Increment(ref Views)`.

`Interlocked.Increment` Performs the increment operation atomically, preventing lost updates when multiple thread access the counter concurrently.

I chose `Interlocked` instead of `lock` because this operation only requires an atomic increment and does not involve multiple related operations that need synchronization.


## When would you protect the update differently

I would use `lock` when the update involves multiple related operations that must execute together as one protected critical section.

For example, if i needed to check a condition before incrementing the counter, both the condition check and the increment would need to be protected together.
