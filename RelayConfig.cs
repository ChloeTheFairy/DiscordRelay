using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace DiscordRelay;

public class RelayConfig : ModConfig
{
    public static RelayConfig i;

    RelayConfig()
    {
        i = this;
    }

    public override ConfigScope Mode => ConfigScope.ClientSide;

    [ReloadRequired]
    [DefaultValue(DiscordRelay.RelayType.None)]
    public DiscordRelay.RelayType RelayType;
    
    [ReloadRequired]
    public string BotToken;

    [ReloadRequired]
    public ulong ChannelID;

    [DefaultValue(true)]
    public bool SendWorldMessages;
}