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