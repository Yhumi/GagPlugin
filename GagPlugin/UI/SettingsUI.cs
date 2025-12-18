using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using ECommons.DalamudServices;
using GagPlugin.Chat;
using System;
using System.Linq;
using System.Numerics;

namespace GagPlugin.UI;

public class SettingsUI : Window, IDisposable
{
    public SettingsUI() : base($"{P.Name} {P.GetType().Assembly.GetName().Version}###YhuGagPlugin")
    {
        SizeConstraints = new()
        {
            MinimumSize = new(540, 400),
        };

        Svc.Log.Debug($"Adding window to WS");
        P.ws.AddWindow(this);
    }

    public void Dispose() { }

    public override void Draw()
    {
        #region ReferenceBools
        var ge = P.Config.GagEnabled;
        var swu = P.Config.SafeWordUsed;
        var fallback = P.Config.FallbackChannel;
        #endregion

        #region Gag/SW
        ImGui.BeginDisabled(swu);
        if (ImGui.Checkbox("Gag Enabled###YhuGE", ref ge))
        {
            P.Config.GagEnabled = ge;
            ChatController.ForceFallbackChannel();
            P.Config.Save();
        }
        ImGui.EndDisabled();
        ImGui.SameLine();

        if (ImGui.Checkbox("Safe Word Used###YhuSWU", ref swu))
        {
            P.Config.SafeWordUsed = swu;

            if (swu)
                P.Config.GagEnabled = false;

            P.Config.Save();
        }
        #endregion

        var excludedLabel = string.Join(", ", P.Config.ExcludedChannels.Select(x => x.ToString()));
        if (ImGui.BeginCombo($"Excluded Channels###YhuEXC", excludedLabel))
        {
            foreach (var fbc in Enum.GetValues(typeof(FallbackChannel)).Cast<FallbackChannel>())
            {
                var selected = P.Config.ExcludedChannels.Contains(fbc);
                if (ImGui.Selectable($"{fbc.ToString()}###YhuFBC{fbc.ToString()}", selected))
                {
                    if (selected)
                        P.Config.ExcludedChannels.Remove(fbc);
                    else
                        P.Config.ExcludedChannels.Add(fbc);

                    P.Config.Save();
                }
            }

            ImGui.EndCombo();
        }

        if (ImGui.BeginCombo($"Fallback Channel###YhuFBC", P.Config.FallbackChannel.ToString()))
        {
            foreach (var fbc in Enum.GetValues(typeof(FallbackChannel)).Cast<FallbackChannel>())
            {
                if (ImGui.Selectable($"{fbc.ToString()}###YhuFBC{fbc.ToString()}", fallback == fbc))
                {
                    P.Config.FallbackChannel = fbc;
                    P.Config.Save();
                }
            }

            ImGui.EndCombo();
        }
    }
}
