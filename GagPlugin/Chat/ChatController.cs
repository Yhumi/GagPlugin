using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Hooking;
using ECommons.DalamudServices;
using FFXIVClientStructs.FFXIV.Client.System.String;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Client.UI.Shell;
using InteropGenerator.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static Dalamud.Interface.Utility.Raii.ImRaii;

namespace GagPlugin.Chat
{
    internal unsafe class ChatController : IDisposable
    {
        private Hook<RaptureShellModule.Delegates.ChangeChatChannel> ChangeChannelHook { get; init; }

        public ChatController()
        {
            ChangeChannelHook = Svc.Hook.HookFromAddress<RaptureShellModule.Delegates.ChangeChatChannel>(RaptureShellModule.MemberFunctionPointers.ChangeChatChannel, ChangeChannelNameDetour);
            ChangeChannelHook.Enable();
        }

        public void Dispose()
        {
            ChangeChannelHook?.Dispose();
        }

        private void ChangeChannelNameDetour(RaptureShellModule* thisPtr, int channel, uint linkshellIndex, Utf8String* target, bool setChatType)
        {
            Svc.Log.Info($"Attempted game target -- Channel: {channel}, lsidx: {linkshellIndex}, target: {target->ToString()}, setChatType: {setChatType}");

            //Default to in-game behaviour if Safe Worded/Not Gagged
            if (P.Config.SafeWordUsed || !P.Config.GagEnabled)
            {
                ChangeChannelHook!.Original(thisPtr, channel, linkshellIndex, target, setChatType);
                return;
            }

            switch (channel)
            {
                case (int)InputChat.CrossLinkshell:
                    HandleCWLS(thisPtr, channel, linkshellIndex, target, setChatType);
                    break;

                case (int)InputChat.Linkshell:
                    HandleLS(thisPtr, channel, linkshellIndex, target, setChatType);
                    break;

                default:
                    HandleChannel(thisPtr, channel, linkshellIndex, target, setChatType);
                    break;
            }

            return;
        }

        private void HandleCWLS(RaptureShellModule* thisPtr, int channel, uint linkshellIndex, Utf8String* target, bool setChatType)
        {
            var inputChannel = (FallbackChannel)(channel + linkshellIndex);
            if (P.Config.ExcludedChannels.Contains(inputChannel))
            {
                ChangeChannelHook!.Original(thisPtr, channel, linkshellIndex, target, setChatType);
                return;
            }

            SwitchToFallbackChannel(thisPtr, target, setChatType);
        }

        private void HandleLS(RaptureShellModule* thisPtr, int channel, uint linkshellIndex, Utf8String* target, bool setChatType)
        {
            var inputChannel = (FallbackChannel)(channel + linkshellIndex);
            if (P.Config.ExcludedChannels.Contains(inputChannel))
            {
                ChangeChannelHook!.Original(thisPtr, channel, linkshellIndex, target, setChatType);
                return;
            }

            SwitchToFallbackChannel(thisPtr, target, setChatType);
        }

        private void HandleChannel(RaptureShellModule* thisPtr, int channel, uint linkshellIndex, Utf8String* target, bool setChatType)
        {
            var inputChannel = (FallbackChannel)(channel);
            if (P.Config.ExcludedChannels.Contains(inputChannel))
            {
                ChangeChannelHook!.Original(thisPtr, channel, linkshellIndex, target, setChatType);
                return;
            }

            SwitchToFallbackChannel(thisPtr, target, setChatType);
        }

        private void SwitchToFallbackChannel(RaptureShellModule* thisPtr, Utf8String* target, bool setChatType)
        {
            var fallbackChannel = (int) P.Config.FallbackChannel;
            uint fallbackIndex = 0;

            //Cwls
            if (fallbackChannel >= 9 && fallbackChannel <= 16)
            {
                fallbackIndex = (uint) fallbackChannel - 9;
                fallbackChannel = 9;
            }

            //ls
            if (fallbackChannel >= 19 && fallbackChannel <= 26)
            {
                fallbackIndex = (uint) fallbackChannel - 19;
                fallbackChannel = 19;
            }

            Svc.Log.Info($"Player gagged, falling back to channel: {fallbackChannel}, lsidx: {fallbackIndex}");
            ChangeChannelHook!.Original(thisPtr, fallbackChannel, fallbackIndex, target, setChatType);
        }

        public static unsafe void ForceFallbackChannel()
        {
            Svc.Log.Info($"Forcing fallback channel.");
            var fallbackChannel = (int)P.Config.FallbackChannel;
            uint fallbackIndex = 0;

            //Cwls
            if (fallbackChannel >= 9 && fallbackChannel <= 16)
            {
                fallbackIndex = (uint)fallbackChannel - 9;
                fallbackChannel = 9;
            }

            //ls
            if (fallbackChannel >= 19 && fallbackChannel <= 26)
            {
                fallbackIndex = (uint)fallbackChannel - 19;
                fallbackChannel = 19;
            }

            var target = Utf8String.FromString("");
            RaptureShellModule.Instance()->ChangeChatChannel(fallbackChannel, fallbackIndex, target, false);
        }
    }
}
