using ChillCore.GameHelpers;
using ChillCore.Gui;
using ChillCore.Services;
using ChillCore.Throttlers;
using System.Collections.Generic;
using System.Diagnostics;

namespace ChillCore.Logging;

// This exist for a couple of reasons
// - It's a pita to look for my own logs for the plugin. Lot of filtering
// - If another plugin is generating x500 logs a second, eventually my plugin logs will just get yeeted into the stratosphere and lost
// - Allows for clumping up of duplicate messages, and what timespan they showed up in

public static class IceLogging
{
    // Actual calls made to store the log messages
    // uses both the system logs and the plugin logs that way both is recoreded
    // also has the safety feature of only throwing it into the main logs if enabled (should make this a global bool but eh)
    private static string GetCallerPrefix()
    {
        var stackFrame = new StackFrame(3);
        var method = stackFrame.GetMethod();
        var className = method?.DeclaringType?.Name;
        var methodName = method?.Name;

        if (className != null && methodName != null)
        {
            return $"[{className}.{methodName}]";
        }
        else if (className != null)
        {
            return $"[{className}]";
        }
        else if (methodName != null)
        {
            return $"[{methodName}]";
        }
        return string.Empty;
    }
    private static string FormatMessage(string message, string? prefix = null)
    {
        var callerPrefix = prefix ?? GetCallerPrefix();
        return $"{callerPrefix} {message}";
    }
    public static void Verbose(string message, string? prefix = null, bool debugOnly = false)
    {
        LogSystem.Log(LogLevel.Verbose, message, prefix);
        if (debugOnly)
        {
#if DEBUG
            IceLog.Verbose(FormatMessage(message, prefix));
#endif
        }
        else
        {
            IceLog.Verbose(FormatMessage(message, prefix));
        }
    }
    public static void Debug(string message, string? prefix = null, bool debugOnly = false)
    {
        LogSystem.Log(LogLevel.Debug, message, prefix);
        if (debugOnly)
        {
#if DEBUG
            var formattedMessage = FormatMessage(message, prefix);
            IceLog.Debug(formattedMessage);
#endif
        }
        else
        {
            var formattedMessage = FormatMessage(message, prefix);
            IceLog.Debug(formattedMessage);
        }
    }
    public static void Info(string message, string? prefix = null, bool debugOnly = false)
    {
        LogSystem.Log(LogLevel.Info, message, prefix);
        if (debugOnly)
        {
#if DEBUG
            var formattedMessage = FormatMessage(message, prefix);
            IceLog.Information(formattedMessage);
#endif
        }
        else
        {
            var formattedMessage = FormatMessage(message, prefix);
            IceLog.Information(formattedMessage);
        }
    }
    public static void ChatInfo(string s, string? prefix = null)
    {
        LogSystem.Log(LogLevel.Info, s, prefix);
        if (prefix == null)
        {
            if (IceThrottler.Throttle($"Throttling chat message: {s}", 1000))
            {
                Svc.Chat.Print(s);
                IceLog.Information(s);
            }
        }
        else
        {
            if (IceThrottler.Throttle($"Throttling chat message: {s}", 1000))
            {
                Svc.Chat.Print($"{prefix} {s}");
                IceLog.Information($"{prefix} {s}");
            }
        }
    }
    public static void ChatError(string s, string? prefix = null)
    {
        LogSystem.Log(LogLevel.Error, s, prefix);
        if (prefix == null)
        {
            if (IceThrottler.Throttle($"Throttling chat message: {s}", 60000))
            {
                ChatPrinter.Red($"{s}");
                IceLog.Error(s);
            }
        }
        else
        {
            if (IceThrottler.Throttle($"Throttling chat message: {s}", 60000))
            {
                ChatPrinter.Red($"{prefix} {s}");
                IceLog.Error($"{prefix} {s}");
            }
        }
    }
    public static void Warning(string message, string? prefix = null)
    {
        LogSystem.Log(LogLevel.Warning, message, prefix);
        var formattedMessage = FormatMessage(message, prefix);
        IceLog.Warning(formattedMessage);
    }
    public static void Error(string message, string? prefix = null)
    {
        LogSystem.Log(LogLevel.Error, message, prefix);
        var formattedMessage = FormatMessage(message, prefix);
        IceLog.Error(formattedMessage);
    }
    public static void Fatal(string message, string? prefix = null)
    {
        LogSystem.Log(LogLevel.Error, message, prefix);
        var formattedMessage = FormatMessage(message, prefix);
        IceLog.Fatal(formattedMessage);
    }

    // Each of these needs to be its own bit, that way the log table can filter by any combo of them
    // Used to be 0,1,2,3,4 which made Warning = Debug + Info... so hiding Debug would also hide all the warnings
    [Flags]
    public enum LogLevel
    {
        Verbose = 1,
        Debug = 2,
        Info = 4,
        Warning = 8,
        Error = 16
    }

    public class LogEntry
    {
        public DateTime Timestamp { get; set; }
        public DateTime LastOccurrence { get; set; }
        public LogLevel Level { get; set; }
        public string Message { get; set; }
        public string? Category { get; set; }
        public int Count { get; set; } = 1;

        public LogEntry(LogLevel level, string message, string? category = null)
        {
            Timestamp = DateTime.Now;
            LastOccurrence = DateTime.Now;
            Level = level;
            Message = message;
            Category = category;
        }

        public bool IsRepeating => Count > 1;

        // Used to tell if two logs are the same thing
        public string GetKey() => $"{Level}|{Category ?? ""}|{Message}";
    }
    public class DestinationEntry
    {
        public DateTime Timestamp { get; set; }
        public Vector3 PlayerStart { get; set; }
        public Vector3 PlayerDestination { get; set; }
        public float Distance { get; set; }

        public DestinationEntry(Vector3 end)
        {
            Timestamp = DateTime.Now;
            PlayerStart = Player.Position;
            PlayerDestination = end;
            Distance = Vector3.Distance(Player.Position, end);
        }
    }
    public static class DestinationLogs
    {
        private static List<DestinationEntry> logs = new();
        private static int maxDestinationCount = 3000;

        public static IReadOnlyList<DestinationEntry> Logs => logs.AsReadOnly();
        public static void Log(Vector3 end)
        {
            logs.Add(new DestinationEntry(end));
            if (logs.Count > maxDestinationCount)
                logs.RemoveAt(0);
        }
    }
    public static class LogSystem
    {
        private static List<LogEntry> logs = new();
        private static Dictionary<string, LogEntry> recentLogs = new(); // keeps track of the recent ones, so duplicates can get clumped together
        private static int maxLogCount = 2000;
        private static TimeSpan consolidationWindow = TimeSpan.FromMilliseconds(250); // duplicates within 250ms of each other get clumped together

        // Loading things in the background + saving the config can log from outside the game thread, so need to lock this
        private static readonly object logLock = new();

        public static IReadOnlyList<LogEntry> Logs => logs.AsReadOnly();

        /// <summary>Goes up whenever a log is added (or they get cleared). That way the tables only rebuild when something actually changed</summary>
        public static int Version { get; private set; }

        /// <summary>Copy of all the current logs. Safe to go through even if something else is logging at the same time</summary>
        public static List<LogEntry> Snapshot()
        {
            lock (logLock)
                return new List<LogEntry>(logs);
        }

        public static void Log(LogLevel level, string message, string? category = null)
        {
            lock (logLock)
                LogInternal(level, message, category);
        }

        private static void LogInternal(LogLevel level, string message, string? category)
        {
            var key = $"{level}|{category ?? ""}|{message}";
            var now = DateTime.Now;

            // Check to see if this exact log already showed up recently
            if (recentLogs.TryGetValue(key, out var recentLog))
            {
                var timeSinceLastOccurrence = now - recentLog.LastOccurrence;

                // It did, so just adding to the count
                if (timeSinceLastOccurrence <= consolidationWindow)
                {
                    recentLog.Count++;
                    recentLog.LastOccurrence = now;
                    return; // already counted it, so no need for a new one
                }
                else
                {
                    // It's been too long, so treating this one as new
                    recentLogs.Remove(key);
                }
            }

            // Checking if the LAST log is the exact same one (for when it's the same thing over and over)
            if (logs.Count > 0)
            {
                var lastLog = logs[logs.Count - 1];

                if (lastLog.GetKey() == key)
                {
                    lastLog.Count++;
                    lastLog.LastOccurrence = now;
                    recentLogs[key] = lastLog; // need to update the recent one too
                    return;
                }
            }

            // Haven't seen this one, so adding it
            var newLog = new LogEntry(level, message, category);
            logs.Add(newLog);
            Version++;
            recentLogs[key] = newLog;

            // Getting rid of the old ones from the recent logs
            CleanupRecentLogs(now);

            // Too many logs, so getting rid of the oldest ones
            if (logs.Count > maxLogCount)
            {
                logs.RemoveAt(0);
            }
        }

        private static void CleanupRecentLogs(DateTime now)
        {
            // Anything that's been in here longer than the window can go
            var keysToRemove = recentLogs
                .Where(kvp => (now - kvp.Value.LastOccurrence) > consolidationWindow)
                .Select(kvp => kvp.Key)
                .ToList();

            foreach (var key in keysToRemove)
            {
                recentLogs.Remove(key);
            }
        }

        public static void Verbose(string message, string? category = null) => Log(LogLevel.Verbose, message, category);
        public static void Debug(string message, string? category = null) => Log(LogLevel.Debug, message, category);
        public static void Info(string message, string? category = null) => Log(LogLevel.Info, message, category);
        public static void Warning(string message, string? category = null) => Log(LogLevel.Warning, message, category);
        public static void Error(string message, string? category = null) => Log(LogLevel.Error, message, category);

        public static void Clear()
        {
            lock (logLock)
            {
                logs.Clear();
                recentLogs.Clear();
                Version++;
            }
        }

        public static void CopyToClipboard()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var log in Snapshot())
            {
                var countSuffix = log.Count > 1 ? $" (x{log.Count})" : "";
                var timeRange = log.Count > 1
                    ? $"{log.Timestamp:HH:mm:ss} - {log.LastOccurrence:HH:mm:ss}"
                    : $"{log.Timestamp:HH:mm:ss}";

                sb.AppendLine($"[{timeRange}] [{log.Level}] {(log.Category != null ? $"[{log.Category}] " : "")}{log.Message}{countSuffix}");
            }
            ImGui.SetClipboardText(sb.ToString());
        }
    }
}
