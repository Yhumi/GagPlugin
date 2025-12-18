using Dalamud.Game.Command;
using Dalamud.Interface.Style;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using ECommons;
using ECommons.DalamudServices;
using ECommons.SimpleGui;
using FFXIVClientStructs.FFXIV.Client.UI.Shell;
using GagPlugin.Chat;
using GagPlugin.UI;
using System.IO;

namespace GagPlugin;

public sealed class GagPlugin : IDalamudPlugin
{
    public string Name => "Gag Plugin";

    #region CommandStrings
    //Configure channels that are overriden
    public const string SettingsCommand = "/gagsettings";

    //Base usage
    public const string GagCommand = "/silence";
    public const string SpeakCommand = "/speak";

    //Safety
    public const string RedLightCommand = "/redlight";
    public const string GreenLightCommand = "/greenlight";
    #endregion

    internal static GagPlugin P = null;
    internal SettingsUI SettingsUI;

    internal WindowSystem ws;
    internal Configuration Config;
    internal StyleModel Style;

    internal ChatController ChatController;

    public GagPlugin(IDalamudPluginInterface pluginInterface)
    {
        ECommonsMain.Init(pluginInterface, this, Module.All);

        P = this;
        P.Config = Configuration.Load();

        ws = new();
        Config = P.Config;
        SettingsUI = new();

        ChatController = new();

        #region CommandHandlers

        Svc.Commands.AddHandler(SettingsCommand, new CommandInfo(OpenPluginUICmd)
        {
            HelpMessage = "Opens the Gag Settings UI.\n",
            ShowInHelp = true,
        });

        Svc.Commands.AddHandler(GagCommand, new CommandInfo(EnableGagCommand)
        {
            HelpMessage = "Enables the gag.\n",
            ShowInHelp = true,
        });

        Svc.Commands.AddHandler(SpeakCommand, new CommandInfo(DisableGagCommand)
        {
            HelpMessage = "Disables the gag.\n",
            ShowInHelp = true,
        });

        Svc.Commands.AddHandler(RedLightCommand, new CommandInfo(EnableSafeWord)
        {
            HelpMessage = "Enables the safe word.\n",
            ShowInHelp = true,
        });

        Svc.Commands.AddHandler(GreenLightCommand, new CommandInfo(DisableSafeWord)
        {
            HelpMessage = "Disables the safe word.\n",
            ShowInHelp = true,
        });

        #endregion

        Svc.PluginInterface.UiBuilder.OpenConfigUi += OpenPluginUI;
        Svc.PluginInterface.UiBuilder.Draw += ws.Draw;
        Svc.ClientState.Login += HandleLogin;

        Style = StyleModel.GetFromCurrent()!;
    }

    public void Dispose()
    {
        Svc.PluginInterface.UiBuilder.Draw -= ws.Draw;
        Svc.PluginInterface.UiBuilder.OpenConfigUi -= OpenPluginUI;

        GenericHelpers.Safe(() => Svc.Commands.RemoveHandler(SettingsCommand));
        GenericHelpers.Safe(() => Svc.Commands.RemoveHandler(RedLightCommand));
        GenericHelpers.Safe(() => Svc.Commands.RemoveHandler(GreenLightCommand));
        GenericHelpers.Safe(() => Svc.Commands.RemoveHandler(GagCommand));
        GenericHelpers.Safe(() => Svc.Commands.RemoveHandler(SpeakCommand));

        ChatController.Dispose();

        ws?.RemoveAllWindows();
        ws = null!;

        ECommonsMain.Dispose();
        P = null!;
    }

    public void HandleLogin()
    {
        P.Config.GagEnabled = false;
    }

    #region CommandHandlers
    private void OpenPluginUICmd(string command, string args) => OpenPluginUI();
    public void OpenPluginUI()
    {
        SettingsUI.IsOpen = true;
    }

    private unsafe void EnableGagCommand(string command, string args)
    {
        if (P.Config.SafeWordUsed)
            return;

        P.Config.GagEnabled = true;
        ChatController.ForceFallbackChannel();
    }

    private void DisableGagCommand(string command, string args)
    {
        P.Config.GagEnabled = false;
    }

    private void EnableSafeWord(string command, string args)
    {
        P.Config.SafeWordUsed = true;
        P.Config.GagEnabled = false;
    }

    private void DisableSafeWord(string command, string args)
    {
        P.Config.SafeWordUsed = false;
        P.Config.GagEnabled = false;
    }
    #endregion
}

