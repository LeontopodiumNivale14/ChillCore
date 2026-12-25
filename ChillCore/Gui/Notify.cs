using ChillCore.Services;
using Dalamud.Interface.ImGuiNotification;

namespace ChillCore.Gui;

/// <summary>The little Dalamud popups in the corner, with your plugin's name as the title</summary>
public static class Notify
{
    public static void Success(string s) => Add(s, NotificationType.Success);
    public static void Info(string s) => Add(s, NotificationType.Info);
    public static void Warning(string s) => Add(s, NotificationType.Warning);
    public static void Error(string s) => Add(s, NotificationType.Error);
    public static void Plain(string s) => Add(s, NotificationType.None);

    private static void Add(string content, NotificationType type)
    {
        // Throwing this on the framework thread, that way you can call it from tasks/IPC and it's fine
        Svc.Framework.RunOnFrameworkThread(() =>
            Svc.NotificationManager.AddNotification(new Notification
            {
                Content = content,
                Title = Svc.PluginInterface.Manifest.Name,
                Type = type,
            }));
    }
}
