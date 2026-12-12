# Order Processing System

## Phase 1 - Order Validation

### How to Run Phase 1

Run the application using the .NET CLI:

```bash
dotnet run
```

### Phase 1 - Questions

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