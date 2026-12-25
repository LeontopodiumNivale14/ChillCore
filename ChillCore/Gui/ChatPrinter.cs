using ChillCore.Services;
using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling;

namespace ChillCore.Gui;

/// <summary>Prints things to chat w/ color. The color ids are the rows from the UIColor sheet</summary>
public static class ChatPrinter
{
    public const ushort ColorRed = 17;
    public const ushort ColorOrange = 500;
    public const ushort ColorYellow = 514;
    public const ushort ColorGreen = 45;

    public static void Red(string text) => PrintColored(ColorRed, text);
    public static void Orange(string text) => PrintColored(ColorOrange, text);
    public static void Yellow(string text) => PrintColored(ColorYellow, text);
    public static void Green(string text) => PrintColored(ColorGreen, text);

    public static void PrintColored(ushort uiColor, string text)
    {
        Svc.Chat.Print(new XivChatEntry
        {
            Message = new SeStringBuilder().AddUiForeground(text, uiColor).Build(),
        });
    }
}
