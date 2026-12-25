using ChillCore.Services;

namespace ChillCore.Logging;

/// <summary>Just a shorter way to get to <see cref="IPluginLog"/></summary>
public static class IceLog
{
    public static void Verbose(string s) => Svc.Log.Verbose(s);
    public static void Debug(string s) => Svc.Log.Debug(s);
    public static void Information(string s) => Svc.Log.Information(s);
    public static void Info(string s) => Svc.Log.Information(s);
    public static void Warning(string s) => Svc.Log.Warning(s);
    public static void Error(string s) => Svc.Log.Error(s);
    public static void Fatal(string s) => Svc.Log.Fatal(s);

    public static void Log(this Exception e) => Svc.Log.Error($"{e.Message}\n{e.StackTrace ?? ""}");
    public static void LogWarning(this Exception e) => Svc.Log.Warning($"{e.Message}\n{e.StackTrace ?? ""}");
}
