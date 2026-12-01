# Assignment 05 — Answers

## Failures you observed

### Dictionary (Views)

- Multiple threads can pass `ContainsKey` simultaneously because the check and `Add` operations are not atomic. 
This can cause an `ArgumentException` when more than one thread attempts to add the same key.
- Updating the view count using `Views[product] = Views[product] + 1` can cause a Lost Update because multiple threads may read the same value and overwrite each other's updates.

### Queue (Email Jobs)

- The check `EmailJobs.Count > 0` and the subsequent `Dequeue()` are separate operations. Two workers can observe that the queue contains an item, then both attempt to dequeue it, potentially causing an `InvalidOperationException`. 
- Concurrent `Enqueue` and `Dequeue` operations can interfere with the queue's internal state because `Queue<T>` is not thread-safe.
- The observed results were inconsistent: sometimes fewer emails were sent than the number of jobs placed, and sometimes an exception occurred.

## What you changed

### Dictionary (Views)

- Replaced `Dictionary<string, int>` with `ConcurrentDictionary<string, int>` to make concurrent access safe.
- Used `AddOrUpdate()` to handle both inserting a new product key and incrementing an existing view count atomically.

### Queue (Email Jobs)

- Replaced `Queue<string>` with `ConcurrentQueue<string>` to support concurrent producers and consumers.
- Used `TryDequeue()` instead of checking `Count` before calling `Dequeue()`. This combines checking for an available item and removing it into one thread-safe operation.
- Kept a `lock` around `SentEmails.Add()` because `SentEmails` is still a regular `List<string>` and is accessed by multiple workers.

## Collection safety vs business-rule safety

Making a collection thread-safe does not guarantee that the application executes its business logic correctly.

Thread-safe collections protect individual collection operations from concurrent access issues, but they do not guarantee the correct execution order or coordination between dependent operations.

For example, a worker must not exit before all producers have finished and all queued email jobs have been processed.
