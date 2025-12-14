using Dalamud.Configuration;
using ECommons.DalamudServices;
using GagPlugin.Chat;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;

namespace GagPlugin;

[Serializable]
public class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 0;

    //Default states
    public bool SafeWordUsed { get; set; } = true; //When true the GagEnabled cannot be changed. Default to true so they have to enable/consent to the plugin with /greenlight or via the Settings menu.
    public bool GagEnabled { get; set; } = false; //When true, speaking in non-overriden channels is disabled.

    public List<FallbackChannel> ExcludedChannels { get; set; } = []; //These channels you can talk in regardless of Gag status.

    public FallbackChannel FallbackChannel = FallbackChannel.Party;

    // The below exists just to make saving less cumbersome
    public void Save()
    {
        Svc.Log.Info($"Saving config.");
        Svc.PluginInterface.SavePluginConfig(this);
    }

    public static Configuration Load()
    {
        try
        {
            var contents = File.ReadAllText(Svc.PluginInterface.ConfigFile.FullName);
            var json = JObject.Parse(contents);
            var version = (int?)json["Version"] ?? 0;
            return json.ToObject<Configuration>() ?? new();
        }
        catch (Exception e)
        {
            Svc.Log.Error($"Failed to load config from {Svc.PluginInterface.ConfigFile.FullName}: {e}");
            return new();
        }
    }
}
