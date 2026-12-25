using FFXIVClientStructs.FFXIV.Client.System.String;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.Shell;
using System.Text;

namespace ChillCore.Automation;

// Ported from ECommons (MIT, NightmareXIV).
// Sends things through the chat box like you typed it yourself. Mainly used for game commands like /automove

public static unsafe class Chat
{
    /// <summary>
    /// Sends the raw bytes to the chat box. <b>This does NOT check anything, so it can send whatever to the server. Be careful with it</b>
    /// </summary>
    public static void SendMessageUnsafe(byte[] message)
    {
        var terminated = new byte[message.Length + 1];
        message.CopyTo(terminated, 0);
        var mes = Utf8String.FromSequence(terminated);
        UIModule.Instance()->ProcessChatBoxEntry(mes);
        mes->Dtor(true);
    }

    /// <summary>
    /// Sends a message to the chat box. Throws if it's empty, over 500 bytes, or has characters in it that the game wouldn't allow
    /// </summary>
    public static void SendMessage(string message)
    {
        var bytes = Encoding.UTF8.GetBytes(message);
        if (bytes.Length == 0)
            throw new ArgumentException("message is empty", nameof(message));
        if (bytes.Length > 500)
            throw new ArgumentException("message is longer than 500 bytes", nameof(message));
        if (message.Length != SanitiseText(message).Length)
            throw new ArgumentException("message contained invalid characters", nameof(message));

        SendMessageUnsafe(bytes);
    }

    /// <summary>Gets rid of anything that the chat box wouldn't take</summary>
    public static string SanitiseText(string text)
    {
        var uText = Utf8String.FromString(text);
        uText->SanitizeString((AllowedEntities)0x27F);
        var sanitised = uText->ToString();
        uText->Dtor(true);
        return sanitised;
    }

    /// <summary>Runs a slash command (game or plugin), just like if you typed it in chat</summary>
    public static void ExecuteCommand(string message)
    {
        if (!message.StartsWith('/'))
            throw new InvalidOperationException($"Attempted to execute command but was not prefixed with a slash: {message}");
        SendMessage(message);
    }
}
