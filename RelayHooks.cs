using System;
using System.Collections.Frozen;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Chat;
using Terraria.GameContent.UI.Chat;
using Terraria.ID;
using Terraria.Localization;

namespace DiscordRelay;

// Hooks for messages.
// NOTE: This will need changing a bit in the 1.4.5/6 port.
public static class RelayHooks
{
    // Might still be in the 1.4.5/6 port for backwards compatibility.
    private static readonly FrozenSet<Color> _blacklistColors = new Color[] {
        Color.White,
        new(255, 240, 20), // Housing stuff.
        new(255, 69, 0) // tModLoader debug messages.
    }.ToFrozenSet();

    public static void Load_OnHooks()
    {
        On_ChatHelper.BroadcastChatMessageAs += On_BroadcastChatMessageAs;
        On_ChatCommandProcessor.CreateOutgoingMessage += On_CreateOutgoingMessage;
        On_RemadeChatMonitor.AddNewMessage += On_AddNewMessage;
    }

    private static ChatMessage On_CreateOutgoingMessage(On_ChatCommandProcessor.orig_CreateOutgoingMessage orig, ChatCommandProcessor self, string text)
    {
        if (!Main.dedServ)
            DiscordRelay.AddMessage(255, text);

        return orig.Invoke(self, text);
    }

    private static void On_AddNewMessage(On_RemadeChatMonitor.orig_AddNewMessage orig, RemadeChatMonitor self, string text, Color color, int widthLimitInPixels)
    {
        if (Main.netMode == NetmodeID.SinglePlayer && !_blacklistColors.Contains(color))
            DiscordRelay.AddMessage(-1, text);

        orig.Invoke(self, text, color, widthLimitInPixels);
    }

    private static void On_BroadcastChatMessageAs(On_ChatHelper.orig_BroadcastChatMessageAs orig, byte messageAuthor, NetworkText text, Color color, int excludedPlayer)
    {
        if (Main.dedServ)
            DiscordRelay.AddMessage(messageAuthor, text.ToString());

        orig.Invoke(messageAuthor, text, color, excludedPlayer);
    }
}