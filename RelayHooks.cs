using System;
using System.Collections.Frozen;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Chat;
using Terraria.ID;
using Terraria.Localization;

namespace DiscordRelay;

// Hooks for messages.
// NOTE: This will need changing a bit in the 1.4.5/6 port.
public static class RelayHooks
{
    // Might still be in the 1.4.5/6 port for backwards compatibility.
    private static readonly FrozenSet<Color> _eventColors = new Color[] {
        new(175, 75, 255),
        new(50, 125, 255),
        new(255, 25, 25),
        new(175, 75, 255),
        Color.Green,
        Color.Red,
        Color.Yellow,
        new(175, 75, 255),
        new(255, 165, 0),
        new(250, 250, 0),
        new(50, 255, 130),
        new(225, 25, 25),
        new(115, 194, 147),
        new(255, 0, 160),
        new(175, 75, 255),
        new(255, 0, 160)
    }.ToFrozenSet();

    public static void Load_OnHooks()
    {
        On_ChatHelper.BroadcastChatMessageAs += On_BroadcastChatMessageAs;
        On_ChatCommandProcessor.CreateOutgoingMessage += On_CreateOutgoingMessage;
        On_Main.NewText_string_byte_byte_byte += On_NewText;
    }

    private static ChatMessage On_CreateOutgoingMessage(On_ChatCommandProcessor.orig_CreateOutgoingMessage orig, ChatCommandProcessor self, string text)
    {
        if (!Main.dedServ)
            DiscordRelay.AddMessage(255, text);

        return orig.Invoke(self, text);
    }

    private static void On_NewText(On_Main.orig_NewText_string_byte_byte_byte orig, string newText, byte R, byte G, byte B)
    {
        if (Main.netMode != NetmodeID.SinglePlayer)
            return;

        Console.WriteLine("Color: " + R + ", " + G + ", " + B);
        if (_eventColors.Contains(new Color(R, G, B)))
            DiscordRelay.AddMessage(-1, newText);

        orig.Invoke(newText, R, G, B);
    }

    private static void On_BroadcastChatMessageAs(On_ChatHelper.orig_BroadcastChatMessageAs orig, byte messageAuthor, NetworkText text, Color color, int excludedPlayer)
    {
        if (Main.dedServ)
            DiscordRelay.AddMessage(messageAuthor, text.ToString());

        orig.Invoke(messageAuthor, text, color, excludedPlayer);
    }
}