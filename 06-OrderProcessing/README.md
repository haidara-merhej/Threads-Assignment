# Order Processing System

## Phase 1 — Async Data Access Layer

### How to Run Phase 1

Run the application using the .NET CLI:

```bash
dotnet run
```

### Phase 1 — Questions

#### Question 1: Why are the sync and async times almost the same when orders are awaited one after another?

**Answer:**
Although async operations release the thread while waiting, each function still pauses its execution until the awaited operation completes. Since orders are processed sequentially, the next order cannot start until the current one finishes. Therefore, the total execution time remains close to the synchronous version.

#### Question 2: Is the thread ID before an await always the same as after it? Why? Use your own log lines as evidence.

**Answer:**
The thread ID before an await is not necessarily the same as the one that continues executing the method afterward. When an awaited operation is incomplete, the current thread is released to the ThreadPool. Once the operation completes, the continuation may run on a different thread.

For example, during `SaveAsync`, Thread 4 opened the database connection and began the transaction, while Thread 9 continued executing the Insert/Update operation.

#### Question 3: What does the thread do while Task.Delay() is waiting? And while Thread.Sleep() is waiting?

**Answer:**
While `Task.Delay()` is waiting, the current thread is released and becomes available to the ThreadPool to execute other operations.

In contrast, `Thread.Sleep()` blocks the current thread for the specified duration, preventing it from executing other operations during that time.

#### Question 4: Why should a repository method return Task<T> instead of T?

**Answer:**
A repository method should return `Task<T>` because it performs asynchronous I/O operations. This allows the current thread to be released while waiting for the I/O operation to complete, instead of blocking it.

The `Task<T>` represents the asynchronous operation and provides the result of type `T` when the operation completes.

#### Question 5: What is the difference between File.ReadAllText and File.ReadAllTextAsync? Does the async version occupy a thread while the disk is reading?

**Answer:**
`File.ReadAllText()` performs synchronous I/O and blocks the current thread until the file reading opertion completes.

In Contrast, `File.ReadAllTextAsync()` performs asynchronous I/O, allowing the current thread to be released while waiting for the disk reading operation to complete.

Async I/O does not require a thread to remain occupied while the disk is reading.

### Performance Results

| Execution Type | Time (seconds) |
|----------------|----------------|
| Synchronous    | 62.8           |
| Asynchronous   | 61.6           |

The synchronous and asynchronous execution times are very close because orders are processed sequentially, and each order must finish before the next one starts.


## Phase 2 — Concurrent Processing

### 1. Pricing Performance Comparison

The pricing process was measured using two execution approaches:
* **Sequential:** Discount and shipping calculations are awaited one after another.
* **Concurrent:** Both calculations are started together and awaited using `Task.WhenAll`.

#### Performance Results 

| Execution Method |  Run 1  |  Run 2  |  Run 3  |  Run 4  |  Run 5  |  Run 6  |  Average  |
|------------------|---------|---------|---------|---------|---------|---------|-----------|
| Sequential       | 2499 ms | 2772 ms | 2835 ms | 2492 ms | 2824 ms | 2473 ms |  2639 ms  | 
| Concurrent       | 2785 ms | 2502 ms | 2722 ms | 2259 ms | 2694 ms | 2526 ms |  2581 ms  |

#### Results Analysis

The average execution time of concurrent execution was approximately 58 ms lower than sequential execution.

However, the difference was relatively small, and the results varied between runs due to runtime and system conditions.

---

### 2. Race Condition Demonstration

The unsafe stock reservation allowed two concurrent operations to read the same available stock before either operation saved its changes. As a result, both orders successfully reserved the last unit.

The problem was prevented by using `SemaphoreSlim` to protect the complete read-check-modify-write operation.

---

### 3. Concurrent Order Processing

All 20 incoming orders were validated concurrently. Validated orders were then processed concurrently through stock reservation, pricing, invoice generation, and status updates.

The processing flow handles each task independently. If an order fails, its status is updated, the error is recorded, reserved stock is released, and processing continues for other orders.

#### Final Results

| Status    | Count  |
| :---      | :---:  |
| Completed | 13     |
| Rejected  | 6      |
| Failed    | 1      |
| **Total** | **20** |

> **Note:** Order #7 failed because the simulated shipping provider was unavailable. The final `orders.json` file contained exactly 20 records.

---

### 4. Invoice Generation

`InvoiceGenerator` uses `Task.Run()` for the CPU-bound invoice rendering simulation, then writes the generated invoice to `Data/invoices/`.

---

### 5. Report Generation

`ReportGenerator` generates a report containing order statistics, total revenue, average order value, and the top-selling product.

#### Report Results

|       Metric         |   Result  |
|   :---------------:  | :-------: |
| Total Orders         |     20    |
| Completed            |     13    |
| Rejected             |     6     |
| Failed               |     1     |
| PaymentFailed        |     0     |
| Total Revenue        |  5970.95  |
| Average Order Value  |  459.30   |
| Top-Selling Product  | USB-C Hub |
| Top-Selling Quantity |     5     |

---

### Phase 2 Questions

#### 1. What is the difference between starting a Task and awaiting it?
Starting a `Task` initiates an asynchronous operation. Awaiting it suspends the current method until the operation completes without blocking the current thread.

#### 2. Does every Task create a new thread? Does `Task.Delay()` use a thread while waiting?
No. A `Task` does not necessarily create a new thread. CPU-bound tasks may use `ThreadPool` threads.

`Task.Delay()` uses a timer to complete the task after the specified interval. It does not occupy a thread while waiting.

#### 3. What happens if you call `.Result` or `.Wait()` on an unfinished task instead of `await`? Why is it dangerous?
`.Result` and `.Wait()` block the current thread until the task completes.

This can cause thread starvation and, in certain synchronization contexts, deadlocks. Using `await` is preferred because it does not block the current thread.

#### 4. What happens to an exception thrown inside a task that is never awaited?
The task transitions to the `Faulted` state, and its exception is stored inside the `Task`.

However, the exception does not automatically propagate to the caller if the task is never awaited. If the task is not retained or inspected, the failure may go unnoticed.

#### 5. When should you use `Task.Run()`, and when should you avoid it?
`Task.Run()` is suitable for CPU-bound operations because it moves the work to a `ThreadPool` thread.

It should generally be avoided for naturally asynchronous I/O operations, such as database calls, because their asynchronous APIs already avoid blocking a thread while waiting for I/O.

#### 6. What is the difference between `Task` and `Task<T>`?
`Task` represents an asynchronous operation that does not return a result value.

`Task<T>` represents an asynchronous operation that produces a result of type `T`, which becomes available when the task is awaited.

#### 7. Why can a `lock` block not contain an `await`?
A `lock` is associated with the thread that entered the critical section. After an `await`, the continuation may resume on a different thread.

Therefore, `lock` cannot safely span an asynchronous suspension. `SemaphoreSlim.WaitAsync()` can be used when asynchronous synchronization is required.

#### 8. Why did the unprotected stock reservation oversell, and how did you prevent it?
Both operations could read the same stock value before either saved its update. Each operation therefore believed the last unit was available.

This caused a **Lost Update** race condition.

The problem was prevented by using a shared `SemaphoreSlim` to protect the complete read-check-modify-write operation, ensuring that only one reservation or release operation could modify stock at a time.


## Phase 3 — Full Checkout Workflow

### Task 9.4 — Final processing results

The Phase 3 workflow processes all 20 orders concurrently. The final
JSON files are expected to contain:

| File               | Final content                                                                                                  |
|--------------------|----------------------------------------------------------------------------------------------------------------|
| `orders.json`      | 20 records: 11 Completed, 6 Rejected, 2 PaymentFailed, and 1 Failed.                                           |
| `payments.json`    | 13 records: 11 Captured, 1 Declined (Order \#8), and 1 Refunded (Order \#13). Order \#5 has no payment record. |
| `emails.json`      | 10 records: every Completed order except Order \#17. Order \#3 succeeds on its third attempt (`Attempts = 3`). |
| `email_retry.json` | 1 record for Order \#17, with `Attempts = 4` and `LastError` set.                                              |
| `products.json`    | Stock is reduced only by Completed orders. Mechanical Keyboard stock is 0.                                     |

The six Rejected orders are \#4, \#9, \#12, \#15, \#18, and either \#10
or \#11. Both outcomes for the last two competing orders are valid.

Email failure does not change an order’s Completed status. In
particular, Order \#17 remains Completed even though its email is queued
for retry.

---

### Task 9.6 — Sync vs. async comparison

The comparison uses orders \#1–#10 with failures disabled. Both versions
produce the same result: 8 Completed and 2 Rejected (Orders \#4 and
\#9). The data is reset before each run.

#### Measured results

| Measurement                          |                 Sync |                                                  Async |
|--------------------------------------|---------------------:|-------------------------------------------------------:|
| Execution time                       |             8,505 ms |                                              15,768 ms |
| Threads used by the order executions | 10 dedicated threads | 10 tasks; tasks do not each require a dedicated thread |
| `ThreadPool.ThreadCount`             |                    3 |                                                      5 |
| Completed                            |                    8 |                                                      8 |
| Not completed                        |                    2 |                                                      2 |

The sync version creates one `Thread` per order, starts all ten threads,
and joins them. The async version starts ten `ProcessOrderAsync` tasks
and awaits them.

`ThreadPool.ThreadCount` is the number of threads currently in the
ThreadPool at the time it is read; it is not the number of tasks. The
async run did not separately count distinct thread IDs used by the ten
tasks.

#### Questions

**1. Does async make one order’s workflow faster?**

No. Async does not make the individual database, file, or
external-service operation finish faster. The operation still takes the
time required by the simulated I/O. Async mainly improves how the
application uses threads while those operations are waiting.

**2. Why does async scale better for many orders?**

During an asynchronous I/O wait, the thread is not blocked for the whole
waiting period and can return to the ThreadPool to serve other work.
This allows the application to have many operations in progress without
requiring one dedicated blocked thread for every order.

**3. What happens to the sync version with 1,000 orders?**

Creating a dedicated thread for every order would require a very large
number of threads. This increases memory and operating-system resource
usage and causes more context switching. The application may become slow
or run into thread/resource limits. A synchronous design that blocks
threads while waiting does not scale well to this workload.

**4. Why is async essential for applications that call databases, files, and APIs?**

These operations spend much of their time waiting for I/O rather than
using the CPU. Async allows the application to release the waiting
thread instead of blocking it, so that thread can handle other work.
This improves scalability and responsiveness when many I/O operations
are in progress.

---

### Task 9.7 — Fire-and-forget investigation

#### Problem

The broken method awaits `SaveAsync`, but it does not await
`SendConfirmationAsync`. Therefore, it can print
`Order processing finished` and return while the email operation is
still running.

If the console application exits before the email operation completes,
the process may terminate before the email is saved. The unawaited
operation is not guaranteed to finish.

#### Observed output before and after the fix

Before adding `await`, the log added after the successful email save
appeared after the method-finished message:

``` text
Order processing finished
Email sent
```

This showed that the method returned before the email operation
completed.

After adding `await`, the order was reversed:

``` text
Email sent
Order processing finished
```

This showed that the method waited for the email operation before
printing that processing had finished.

#### What happens if the email operation throws an exception?

Without `await`, an exception from `SendConfirmationAsync` faults the
Task returned by that method. Because the caller neither awaits nor
observes that Task, the exception is not propagated through the outer
method in the normal awaited way, and the caller cannot handle it with a
`try/catch` around the outer method call.

With `await`, the exception is propagated through the Task returned by
the outer method. The caller can await that method and handle the
exception with `try/catch`.

#### Fixed implementation

``` csharp
public async Task ProcessOrderAsync(Order order, Customer customer)
{
    await _orderRepository.SaveAsync(order);
    await _emailService.SendConfirmationAsync(order, customer);

    Console.WriteLine("Order processing finished");
}
```

#### When is `await` necessary?

Use `await` when the next step depends on the operation’s result, when
the operation must complete before the current workflow can finish, or
when the caller must observe and handle its exceptions. In this example,
the method must not report that order processing has finished before the
email operation completes.

#### When is fire-and-forget acceptable?

Fire-and-forget is appropriate only when the operation is intentionally
independent of the current workflow and the application does not need to
wait for its result before continuing. The application must still have a
reliable way to handle failures and manage the operation’s lifetime. For
important background work, a managed background service or queue is
safer than starting an untracked Task. A console application must not
exit while required background work is still running.

#### Why is `async void` dangerous?

An `async void` method does not return a Task. Its caller cannot await
it, track its completion, or observe its exceptions through the returned
Task. This makes its execution harder to coordinate and its failures
harder to handle. For ordinary asynchronous methods, `async Task` should
be used instead.

#### Why is `async void` acceptable for event handlers?

Event handlers commonly have a `void` return type because that is the
signature expected by the event delegate. The event publisher invokes
the handler and does not provide a Task to await. Using `async void`
allows the handler to use `await` while keeping the required
event-handler signature. It remains important to handle exceptions
inside the event handler because the publisher cannot await or catch
them through a returned Task.