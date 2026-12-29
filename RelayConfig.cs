using System.Collections.Generic;
using System.ComponentModel;
using Microsoft.Xna.Framework;
using Terraria.ModLoader.Config;

namespace DiscordRelay;

public class RelayConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ClientSide;

    [ReloadRequired]
    [DefaultValue(DiscordRelay.RelayType.All)]
    public DiscordRelay.RelayType RelayType;
    
    [ReloadRequired]
    public string BotToken;

    public ulong ChannelID;

    [DefaultValue(true)]
    public bool SendWorldMessages;

    public HashSet<Color> BlacklistedColors = [
        Color.White,
        new(255, 240, 20), // Housing stuff.
        new(255, 69, 0) // tModLoader debug messages
    ];

    [DefaultValue(0)]
    [Range(0, int.MaxValue)]
    public int WorldLoadTime;
}