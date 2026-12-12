using System.Drawing;

namespace OrderProcessing.Shared.Logging;

public static class Log
{
    private static readonly Lock _sync = new();

    private static string FormatLogMessage(string message)
    { 
        string timestamp = DateTime.Now.ToString("hh:mm:ss.ff");
        int threadId = Environment.CurrentManagedThreadId;
        
        return $"[{timestamp}] [Thread {threadId}] {message}";
    }
    
    public static void Info(string message)
    {
        lock(_sync)
        {
            Console.WriteLine(FormatLogMessage(message));
        }
    }

    public static void Success(string message)
    {
        lock(_sync)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine(FormatLogMessage(message));
            Console.ResetColor();
        }
    }

    public static void Error(string message)
    {
        lock(_sync)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine(FormatLogMessage(message));
            Console.ResetColor();
        }
    }
}