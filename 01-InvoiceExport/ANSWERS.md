# Assignment 01 — Answers

## Problems with the current design

### Synchronous I/O Operations

The application performs I/O Operations synchronously. These operations block the main thread while waiting for the database or file system operations to complete.

This becomes inefficient when exporting many orders because the thread remains occupied during these periods.

## What you changed

### 1. Asynchronous I/O Operations
- Replaced synchronous I/O operations with asynchronous APIs to avoid blocking threads while waiting for I/O operations to complete.
- Used `Task.Delay` instead of `Thread.Sleep` to simulate non-blocking database operations.

### 2. Concurrent Order Processing
- Created an `ExportPendingAsync` method to handle each order independently.
- Started processing all orders by creating and storing their Tasks in a list.
- Awaited each Task after starting all operations, allowing multiple orders to be processed concurrently.

## Performance Results
- Before: Approximately 6 seconds to export 5 invoices.
- After: Approximately 1.9 seconds to export 5 invoices.
- All 5 invoices are still generated with the same content.