# Order Processing System

## Project Structure

The project is organized by phase, with shared infrastructure separated
from phase-specific repositories, services, and execution flows.

``` text
06-OrderProcessing/
├── OrderProcessing/
│   ├── Shared/
│   │   ├── Models/
│   │   ├── Storage/
│   │   ├── Logging/
│   │   └── Exceptions/
│   ├── Phase1/
│   │   ├── Repositories/
│   │   ├── Services/
│   │   └── Phase1Runner.cs
│   ├── Phase2/
│   │   └── Services/
│   ├── Phase3/
│   │   ├── Interfaces/
│   │   ├── Services/
│   │   │   └── SyncServices/
│   │   └── Phase3Runner.cs
│   ├── Phase4/
│   │   ├── Carriers/
│   │   ├── Services/
│   │   └── Phase4Runner.cs
│   └── Program.cs
├── sample-output/
├── screenshots/
└── README.md
```

### Main responsibilities

  -----------------------------------------------------------------------
  Component                           Responsibility
  ----------------------------------- -----------------------------------
  `Program.cs`                        Reads the requested run mode or
                                      displays the phase menu, then
                                      initializes and runs the selected
                                      phase.

  `Shared/Models`                     Contains shared application models,
                                      including `CustomerDashboard` and
                                      `ShippingQuote`.

  `Shared/Storage`                    Provides centralized JSON file
                                      reading and writing, serialization
                                      settings, and file synchronization.

  `Shared/Logging`                    Provides synchronized application
                                      logging.

  `Shared/Exceptions`                 Contains custom application
                                      exceptions.

  `Phase1`                            Handles incoming order validation
                                      and related data access.

  `Phase2`                            Handles pricing, concurrent
                                      processing, invoice generation, and
                                      reporting.

  `Phase3`                            Implements the checkout workflow,
                                      including customer, inventory,
                                      payment, and email operations.

  `Phase3/Services/SyncServices`      Contains synchronous service
                                      implementations used for comparison
                                      and benchmarking.

  `Phase4/Carriers`                   Contains the shipping carrier
                                      interface and its implementations.

  `Phase4/Services`                   Contains customer dashboard and
                                      shipping quote services.

  `Phase1Runner`--`Phase4Runner`      Orchestrate the execution flow of
                                      their respective phases.
  -----------------------------------------------------------------------

  The project uses manual constructor injection to provide dependencies.
  It does not use a dependency injection container.

## How To Run

Run the commands form the `OrderProcessing` project directory.

### Run a Specific Phase

 dotnet run -- phase1

 dotnet run -- phase2

 dotnet run -- phase3
  
 dotnet run -- phase4

### Run All Phases

dotnet run -- all

### Cancellation Testing

dotnet run -- phase3 --cancel-after <millisconds>

Exmaple:

dotnet run -- phase3 --cancel-after 4000

This example requests cancellation after 4 seconds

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

## Phase 4 -- Scale-Up

### 1. Which tool did you use in Tasks 10.1--10.4, and why can't "start, then await one by one" meet the requirements?

-   **Task 10.1 -- Live checkout progress:** `Task.WhenEach` with
    `await foreach`. It yields tasks in completion order, so each order
    can be reported immediately when it finishes. Awaiting tasks one by
    one in their original order can delay reporting a task that has
    already completed if an earlier task is still running.
-   **Task 10.2 -- Customer dashboard:** `Task.WhenAll`. The four
    independent data loads (customer, orders, payments, and emails) can
    run concurrently, and the dashboard is built after all of them
    finish. Awaiting each load before starting the next would make the
    loads sequential and increase the total waiting time.
-   **Task 10.3 -- Fastest shipping quote:** `Task.WhenAny`, used in a
    loop to select the first successful quote. If the first completed
    carrier fails, the service continues waiting for another carrier.
    Awaiting carriers one by one in list order would not return the
    fastest successful quote; it could wait for a slower carrier while a
    faster one has already completed.
-   **Task 10.4 A -- Fraud scoring:** `Parallel.ForAsync`, with the
    maximum degree of parallelism set to `Environment.ProcessorCount`.
    The CPU-bound scoring work is distributed across available processor
    cores instead of being processed sequentially.
-   **Task 10.4 B -- Email sending:** `Parallel.ForAsync`, with
    `MaxDegreeOfParallelism = 4`. This limits the number of concurrent
    asynchronous email sends to four. Processing the sends sequentially
    would not meet the concurrency requirement or make effective use of
    the I/O wait time.

### 2. In Task 10.2, when several loads fail, how do you get every exception? What does a plain await give you?

After awaiting `Task.WhenAll`, inspect the faulted tasks and collect
their exceptions using `task.Exception.Flatten().InnerExceptions`. These
can be combined into an `AggregateException`.

A plain `await` on the `Task.WhenAll` task propagates one exception to
the caller. The other exceptions are still available through the
`Exception` property of the completed `WhenAll` task.

### 3. In Task 10.3, what happens to the losing carriers if you never cancel them?

The losing carrier tasks continue running even after a winning quote has
been selected. Their work is no longer needed, so allowing them to
continue wastes resources. Cancelling the remaining carriers stops
unnecessary work after a winner is found.

### 4. Why does Task 10.4 A get faster with more CPU cores, while Task 10.4 B does not depend on the number of cores?

Task 10.4 A performs CPU-bound calculations. More CPU cores allow more
calculations to execute in parallel, which can reduce the total
processing time.

Task 10.4 B performs I/O-bound email operations. Most of the time is
spent waiting for the asynchronous send operation, not performing CPU
calculations. Its concurrency is limited to four simultaneous sends, so
the number of CPU cores is not the main factor.

### 5. What is the difference between parallel work (Task 10.4 A) and concurrent asynchronous work (Task 10.1)?

Parallel work means executing CPU-bound operations at the same time on
multiple processor cores.

Concurrent asynchronous work means allowing multiple operations to be in
progress during overlapping periods. When an operation is waiting for
I/O, its thread can be released to do other work. It does not require
the operations to execute simultaneously on multiple CPU cores.

In this project, Task 10.4 A uses parallelism to calculate fraud scores,
while Task 10.1 uses asynchronous concurrency to process orders and
report each one as it completes.

### 6. Show a cancelled run (`--cancel-after`) and explain what happened to the orders, the stock and the payments.

**Command used:**

``` bash
dotnet run -- phase3 --cancel-after 4000
```

The cancellation token requested cancellation after the specified delay.
No new orders were started after cancellation was requested. Orders that
were already being processed entered the cancellation-handling path in
`OrderProcessor`.

-   **Orders:** Each in-progress cancelled order was saved with
    `Status = Pending` and `FailureReason = "Cancelled"`.
-   **Stock:** Any stock reserved for an order that was cancelled was
    released.
-   **Payments:** Any payment that had already been captured was
    refunded.

The order save operation in the cancellation handler uses
`CancellationToken.None`. This is necessary because the original
cancellation token has already been cancelled, but saving the
cancellation result must still complete.

`Task.WhenAll` waits for all started order-processing tasks to finish
their cancellation handling and cleanup before the phase exits.

## Storage Design

### Runtime data location

The runtime data directory is created under:

``` csharp
Path.Combine(AppContext.BaseDirectory, "Data")
```

When running the project in Debug configuration, this is normally
located under the build output directory, such as
`bin/Debug/<target-framework>/Data`.

The `DataSeeder` resets the data directory at the beginning of a phase
and recreates the required seed files. Data is not reset in the middle
of a phase unless the assignment explicitly requires it.

### Stored files

Each collection is stored in its own JSON file. Collection files contain
JSON arrays; an empty collection is represented by `[]`, not by an empty
file.

  ---------------------------------------------------------------------
  File or directory                  Purpose
  ---------------------------------- ----------------------------------
  `customers.json`                   Seeded customer records.

  `products.json`                    Product records, including stock
                                     and weight information. Stock
                                     changes when items are reserved or
                                     released.

  `coupons.json`                     Seeded coupon records.

  `incoming_orders.json`             The seeded incoming orders used
                                     for validation.

  `orders.json`                      Orders after validation and
                                     processing.

  `payments.json`                    Payment transaction records used
                                     by the payment phase.

  `emails.json`                      The email outbox records.

  `email_retry.json`                 Emails that remain unsuccessful
                                     after the retry attempts.

  `invoices/`                        Generated invoice text files,
                                     named `invoice_<orderId>.txt`.

  `reports/`                         Generated report JSON files, named
                                     with a timestamp.
  ---------------------------------------------------------------------
### JSON serialization

The application uses `System.Text.Json` with shared serializer options:

-   Indented JSON (`WriteIndented = true`).
-   Camel-case property names.
-   `JsonStringEnumConverter`, so enum values are stored as readable
    strings.
-   UTF-8 text files.

`JsonFileStore` centralizes collection-file access. Repositories use it
rather than independently implementing JSON serialization and file I/O.
Invoice and report generation write their own output artifacts as
required by the assignment.

### Concurrent file access and data consistency

Several protections are used because multiple asynchronous operations
can access the same files:

1.  `JsonFileStore` maintains a `SemaphoreSlim` per file path. This
    prevents overlapping reads or writes through the store from
    interfering with one another.
2.  Writes use a temporary file followed by a move/replace operation.
    This reduces the risk of leaving a partially written JSON file if a
    write is interrupted.
3.  A repository operation that performs a complete read-modify-write
    sequence needs protection around the entire sequence, not only
    around the individual file read and write calls.
    `OrderRepository.SaveAsync` therefore uses its own `SemaphoreSlim`
    so concurrent saves do not overwrite one another's updates.
4.  Stock reservation and release are protected across the complete
    read-check-modify-write operation. Protecting only the individual
    file operations would still allow two reservations to read the same
    old stock value and both make a decision based on it.
5.  The deliberately unsafe race-condition demonstration bypasses the
    normal synchronization only to show the lost-update problem. The
    normal reservation and release operations use synchronization.

A missing collection file is treated as an empty collection when
reading. Invalid JSON is surfaced as a data-corruption error rather than
silently treated as valid data.

## Problems and Solutions

### 1. Lost updates when saving orders concurrently

**Problem:** Multiple order-processing operations could read the same
version of `orders.json`, modify their own order, and then write the
collection. A later write could overwrite changes saved by another
operation.

**Solution:** Added a repository-level `SemaphoreSlim` around the
complete `OrderRepository.SaveAsync` read-modify-write sequence. The
JSON store's per-file semaphore alone was not sufficient because it
protected each file operation separately, not the whole repository
operation.

### 2. Stock overselling caused by a race condition

**Problem:** Two orders could read that the last unit of a product was
available before either reservation had saved its update. Both
operations could therefore report a successful reservation.

**Solution:** Protected the complete stock reservation and release
operations with a shared `SemaphoreSlim` in the product repository. The
critical section includes reading the products, checking availability,
changing the stock, and saving the updated collection.

### 3. Reading orders from the wrong repository during validation

**Problem:** The validation flow initially read from `OrderRepository`,
which contains processed orders, instead of reading the incoming orders
that still needed validation. This resulted in no incoming orders being
processed.

**Solution:** Changed the validation flow to read from
`IncomingOrderRepository`. Validation tasks are started for the incoming
orders, awaited together, and each validation operation saves its
result.

### 4. Invoice line items showing a zero unit price

**Problem:** Invoice generation used the `UnitPrice` stored on each
order item. That value had not been populated during subtotal
calculation, so invoice line totals could be incorrect.

**Solution:** `PricingService.CalculateSubTotalAsync` now assigns the
product's current unit price to each order item before calculating the
line total. The populated order item data is then available to the later
invoice-generation step.

### 5. A failed order interrupting the processing of other orders

**Problem:** Processing orders concurrently means one task can fail
while other tasks are still running. Allowing an exception to escape the
runner's per-order handling could prevent the remaining task results
from being handled correctly.

**Solution:** The processing method does not swallow exceptions. The
phase runner awaits and handles each processing task separately. For a
failed order, it marks the order as `Failed`, records the error,
releases the stock reserved for that order, saves the updated order, and
continues handling the remaining tasks.

### 6. Losing track of stock reserved before an order failed

**Problem:** If an order failed after reserving some of its items, the
application needed to know exactly which reservations had succeeded so
that it would not leave stock unavailable.

**Solution:** The runner keeps a separate list of successfully reserved
items for each order and passes the corresponding list to the processing
operation. If processing fails, only those successfully reserved items
are released.

### 7. Preserving the correct order data while benchmarking pricing

**Problem:** Sequential and concurrent pricing both modify the order's
pricing fields and item unit prices. Reusing the same mutable order
instance for both measurements could make the second run depend on the
first run's changes.

**Solution:** Created independent deep copies of the order for the
sequential and concurrent measurements. Each benchmark therefore starts
from the same original order data.

------------------------------------------------------------------------

*This document contains the Project Structure, Storage Design, and
Problems and Solutions sections. The Project Structure reflects the
project through Phase 4.*