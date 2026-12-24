using ChillCore.Services;
using Dalamud.Interface.ImGuiNotification;

namespace ChillCore.Gui;

/// <summary>Dalamud toast notifications titled with the plugin's name.</summary>
public static class Notify
{
    public static void Success(string s) => Add(s, NotificationType.Success);
    public static void Info(string s) => Add(s, NotificationType.Info);
    public static void Warning(string s) => Add(s, NotificationType.Warning);
    public static void Error(string s) => Add(s, NotificationType.Error);
    public static void Plain(string s) => Add(s, NotificationType.None);

    private static void Add(string content, NotificationType type)
    {
        // Run on the framework thread: safe to call from tasks/IPC callbacks too.
        Svc.Framework.RunOnFrameworkThread(() =>
            Svc.NotificationManager.AddNotification(new Notification
            {
                Content = content,
                Title = Svc.PluginInterface.Manifest.Name,
                Type = type,
            }));
    }
}
