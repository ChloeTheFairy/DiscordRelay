using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Chat;
using Terraria.Localization;

namespace DiscordRelay;

public static class RelayHelper
{
    public static void Broadcast(string message, Color color)
	{
		if (Main.dedServ) {
			Console.WriteLine(message);
			ChatHelper.BroadcastChatMessage(NetworkText.FromLiteral(message), color);
		}
		else
			// For some reason calling Main.NewText directly doesn't work as a mp client?
			Main.chatMonitor.NewText(message, color.R, color.G,	color.B);
	}

	public static string GetTextValue(string key, object[] args = null)
        => args != null ? Language.GetText("Mods.DiscordRelay." + key).Format(args) : Language.GetTextValue("Mods.DiscordRelay." + key);
}