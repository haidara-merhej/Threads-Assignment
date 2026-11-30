# Assignment 03 — Answers

## 1. What is `System.Threading.Monitor` used for?

`System.Threading.Monitor` is used to coordinate access to shared resources between threads. It provides mutual exclusion, which means only one thread at a time can execute a protected critical section while holding the same lock object.

It also provides additional methods such as `TryEnter`, `Wait`, `Pulse`, and `PulseAll` for more advanced thread coordination.

## 2. What does the C# `lock` statement compile to?

When `lock` is used with an ordinary `object`, the compiler translates it into code that uses `Monitor.Enter` and `Monitor.Exit`, with a `try/finally` block to ensure that the lock is released even if an exception occurs.

A simplified equivalent is:

```csharp
bool lockTaken = false;

try
{
    Monitor.Enter(_lock, ref lockTaken);

    // Critical Section
}
finally
{
    if (lockTaken)
    {
        Monitor.Exit(_lock);
    }
}
```

Note: In modern C# (C# 13 and .NET 9 or later), when the expression being locked is a `System.Threading.Lock`, the compiler uses that type's `EnterScope()` mechanism instead of the traditional `Monitor` pattern.

## 3. List at least two differences between using `lock` and calling `Monitor` APIs directly.

1. **Lock acquisition timeout:** A `lock` statement waits until the lock becomes available. `Monitor.TryEnter` allows a thread to attempt to acquire the lock with a timeout. If the timeout expires, the thread can take an alternative action without acquiring the lock.

2. **Thread coordination:** The `Monitor` API provides `Wait`, `Pulse`, and `PulseAll` to coordinate threads that need to wait for a condition or notify other waiting threads. A plain `lock` statement does not provide these operations by itself.

3. **Lock release:** The `lock` statement releases the lock automatically when execution leaves its block, including when an exception occurs. When using `Monitor.Enter` and `Monitor.Exit` directly, the developer must ensure that `Exit` is called, typically by placing it in a `finally` block.

## 4. When might a developer use `Monitor.TryEnter`, `Monitor.Pulse`, or `Monitor.Wait` instead of a plain `lock`?

- **`Monitor.TryEnter`:** Use it when a thread should not wait indefinitely to acquire a lock. It supports a timeout and allows the thread to take an alternative action if the lock is not acquired.
- **`Monitor.Wait`:** Use it when a thread needs to wait until a condition may have changed. It releases the lock while waiting, allowing another thread to enter the protected section and update the shared state.
- **`Monitor.Pulse`:** Use it to notify a waiting thread that shared state may have changed. The notified thread must reacquire the lock and check the condition again before continuing.

## 5. Write the same critical section twice: once with `lock`, once with `Monitor.Enter` / `Monitor.Exit`.

The following two methods protect the same operation: adding an amount to a shared balance.

### Using `lock`

```csharp
private readonly object _lock = new();
private int _balance = 100;

public void Deposit(int amount)
{
    lock (_lock)
    {
        _balance += amount;
    }
}
```

### Using `Monitor.Enter` / `Monitor.Exit`

```csharp
private readonly object _lock = new();
private int _balance = 100;

public void Deposit(int amount)
{
    Monitor.Enter(_lock);
    try
    {
        _balance += amount;
    }
    finally
    {
        Monitor.Exit(_lock);
    }
}
```

Both versions provide mutual exclusion for the critical section. The `lock` statement is generally simpler and safer for ordinary locking because it ensures the lock is released automatically. With direct `Monitor` calls, the developer must use `try/finally` to guarantee that the lock is released.

Links:

- [Microsoft Learn — Monitor Class](https://learn.microsoft.com/en-us/dotnet/api/system.threading.monitor)
- [Microsoft Learn — The `lock` statement](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/statements/lock)
