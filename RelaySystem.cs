
using System;
using System.Diagnostics;
using System.Threading;
using Discord;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace DiscordRelay;

public class RelaySystem : ModSystem
{
    private static Timer? _sendMessagesTimer = null;
    public override void AddRecipes()
    {
         // Fixes errors by preventing going into worlds while the bot is loading.
        // Evil, I'm sorry.
        // Have a 15 second stopwatch to prevent freezing.
        var sw = Stopwatch.StartNew();
        while (DiscordRelay.NeedsWaiting && sw.ElapsedMilliseconds < 15000) {
            Thread.Sleep(1);
        }
    }
    
    public override void OnWorldLoad()
    {
        if (DiscordRelay.Client == null || !DiscordRelay.BotLoaded)
            return;

        string type;
        if (Main.dedServ)
            type = "Server";
        else if (Main.netMode == NetmodeID.SinglePlayer)
            type = "Singleplayer";
        else
            type = "MultiplayerClient";
        
        DiscordRelay.Client.SetStatusAsync(Discord.UserStatus.Online);
        DiscordRelay.Client.SetActivityAsync(new CustomStatusGame(RelayHelper.GetTextValue("General.Status" + type, [Main.worldName])));
        if (DiscordRelay.Config.SendWorldMessages)
            DiscordRelay.Channel.SendMessageAsync(RelayHelper.GetTextValue("General.Message" + type, [Main.worldName]));

        if (DiscordRelay.Config.WorldLoadTime > 0) {
            DiscordRelay.DontSendMessages = true;
            static void SendMessages(object state) {
                DiscordRelay.DontSendMessages = false;
                _sendMessagesTimer = null;
            }
            _sendMessagesTimer = new Timer(SendMessages, null, DiscordRelay.Config.WorldLoadTime, 0);
        }
    }

    public override void OnWorldUnload()
    {
        if (DiscordRelay.Client == null || !DiscordRelay.BotLoaded)
            return;

        DiscordRelay.Client.SetStatusAsync(Discord.UserStatus.Idle);
        DiscordRelay.Client.SetActivityAsync(new CustomStatusGame(""));
        if (DiscordRelay.Config.SendWorldMessages)
            DiscordRelay.Channel.SendMessageAsync(RelayHelper.GetTextValue("General.LeftWorld"));
    }
}