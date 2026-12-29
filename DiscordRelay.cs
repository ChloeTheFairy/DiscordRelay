using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Discord;
using Discord.WebSocket;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace DiscordRelay;

public partial class DiscordRelay : Mod
{
    public enum RelayType
    {
        ServerOnly,
        SingleplayerOnly,
        ClientOnly,
        All,
    }

    public static DiscordSocketClient Client;
    public static IMessageChannel Channel;
    public static bool NeedsWaiting = false;
    public static bool BotLoaded = false;
    public static bool DontSendMessages = false;

    private static SocketGuild _guild;
    private static readonly Dictionary<ulong, string> _userLookup = [];
    public static RelayConfig Config;

    private static bool ShouldRun()
    {
        return Config.RelayType switch {
            RelayType.ServerOnly => Main.dedServ,
            RelayType.SingleplayerOnly => Main.netMode == NetmodeID.SinglePlayer && !Main.gameMenu,
            RelayType.ClientOnly => !Main.dedServ && !Main.gameMenu,
            RelayType.All => true,
			_ => false,
		};
    }

    public override void Load()
    {
        Config = ModContent.GetInstance<RelayConfig>();
        if ((Config.RelayType == RelayType.ServerOnly && !Main.dedServ) || (Config.RelayType == RelayType.ClientOnly && Main.dedServ))
            return;

        RelayHooks.Load_OnHooks();
        Client = new(new DiscordSocketConfig{
            GatewayIntents = GatewayIntents.MessageContent | GatewayIntents.AllUnprivileged,
        });
        Client.Ready += async () =>
        {
            await Client.SetStatusAsync(Discord.UserStatus.Idle);
            NeedsWaiting = false;
            BotLoaded = true;
            await UpdateChannel();
        };
        Client.MessageReceived += async args =>
        {
            if (Channel.Id != Config.ChannelID)
                await UpdateChannel();

            if (args.Channel.Id == Channel.Id && !args.Author.IsBot && ShouldRun()) {
                if (_guild == null) {
                    var channel = args.Channel as SocketGuildChannel;
                    _guild = Client.GetGuild(channel.Guild.Id);
                }
                string content = await CleanupEmotesAndPings(args.Content);
                if (!_userLookup.TryGetValue(args.Author.Id, out var name)) {
                    name = await GenerateName(args.Author.Id);
                    _userLookup.Add(args.Author.Id, name);
                }

                if (args is SocketUserMessage userMessage && userMessage.ReferencedMessage is SocketMessage replyMessage) {
                    if (!_userLookup.TryGetValue(replyMessage.Author.Id, out var replyName)) {
                        replyName = await GenerateName(replyMessage.Author.Id);
                        _userLookup.Add(replyMessage.Author.Id, replyName);
                    }
                    RelayHelper.Broadcast(RelayHelper.GetTextValue("General.DiscordReplyMessage", [name, replyName, content]), Microsoft.Xna.Framework.Color.White);
                }
                else
                    RelayHelper.Broadcast(RelayHelper.GetTextValue("General.DiscordMessage", [name, content]), Microsoft.Xna.Framework.Color.White);
            }
        };
        DiscordBotLoop();
    }

    public override void Unload()
    {
        Client?.Dispose();
        BotLoaded = false;
    }

    private async static void DiscordBotLoop()
    {
        await Client.LoginAsync(TokenType.Bot, Config.BotToken);
        await Client.StartAsync();
        Client.Disconnected += async args =>
        {
            BotLoaded = false;
            if (NeedsWaiting) {
                NeedsWaiting = false;
                return;
            }
        };
        await Task.Delay(-1);
    }

    private async Task UpdateChannel()
    {
        var channel = await Client.GetChannelAsync(Config.ChannelID);
        if (channel is IMessageChannel messageChannel)
            Channel = messageChannel;
    }

    public static void AddMessage(int author, string contents)
    {
        if (DontSendMessages)
            return;

        // Don't send relay messages.
        if (Main.dedServ && author == 255 && contents.StartsWith("[", StringComparison.OrdinalIgnoreCase))
            return;

        if (author == -1)
            Channel.SendMessageAsync(RelayHelper.GetTextValue("General.GenericMessage", [contents]));
        if (author == 255 || (Main.dedServ && !Main.player.IndexInRange(author))) {
            if (Main.dedServ)
                Channel.SendMessageAsync(RelayHelper.GetTextValue("General.GenericMessage", [contents]));
            else if (!contents.StartsWith("/", StringComparison.OrdinalIgnoreCase))
                Channel.SendMessageAsync(RelayHelper.GetTextValue("General.PlayerMessage", [Main.LocalPlayer.name, contents]));
        }
        else if (Main.dedServ)
            Channel.SendMessageAsync(RelayHelper.GetTextValue("General.PlayerMessage", [Main.player[author].name, contents]));
    }

    public static async Task<string> CleanupEmotesAndPings(string input)
    {
        // Pings
        var matches = Regex.Matches(input, @"<@(?<UserID>\d+)>");
        foreach (Match match in matches)
        {
            if (ulong.TryParse(match.Groups["UserID"].Value, out var userID)) {
                if (!_userLookup.TryGetValue(userID, out var name)) {
                    name = await GenerateName(userID);
                    _userLookup.Add(userID, name);
                }
                input = input.Replace("<@" + userID + ">", name.Insert(name.IndexOf(':') + 1, "@"));
            }
        }
        // Emotes
        matches = Regex.Matches(input, @"<:(?<EmoteName>\w+):(?<EmoteID>\d+)>");
        foreach (Match match in matches)
        {
            string emoteName = match.Groups["EmoteName"].Value;
            string fullEmote = $"<:{emoteName}:{match.Groups["EmoteID"].Value}>";
            input = input.Replace(fullEmote, $":{emoteName}:");
        }
        return input;
    }

    public static async Task<string> GenerateName(ulong ID)
    {
        var user = _guild.GetUser(ID);

        var role = user.Roles.Where(r => r.Colors.PrimaryColor.RawValue != 0).OrderByDescending(r => r.Position).FirstOrDefault();
        string displayName = user.Nickname ?? user.GlobalName ?? user.Username;
        if (role != null)
            displayName = $"[c/{role.Colors.PrimaryColor.RawValue:X6}:{displayName}]";

        return displayName;
    }
}