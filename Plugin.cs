using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace TogglePlacingObjectives;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public sealed class Plugin : BasePlugin
{
    internal const string PluginGuid = "com.harmonyzt.toggleplacingobjectives";
    internal const string PluginName = "Toggle Placing Objectives";
    internal const string PluginVersion = "2.0.0";

    internal static ManualLogSource LogSource { get; private set; } = null!;
    internal static ConfigEntry<bool> ToggleEnabled { get; private set; } = null!;
    internal static ConfigEntry<bool> CancelOnMovement { get; private set; } = null!;

    private Harmony? _harmony;

    public override void Load()
    {
        LogSource = base.Log;

        ToggleEnabled = Config.Bind("General", "Enable toggle planting", true,
            "Press the interact key once to start hiding/planting a quest item. Press interact again to cancel.");

        CancelOnMovement = Config.Bind("General", "Cancel when moving", true, "Abort planting as soon as you move");

        _harmony = new Harmony(PluginGuid);

        try
        {
            _harmony.PatchAll(typeof(Plugin).Assembly);
            LogSource.LogInfo($"{PluginName} {PluginVersion} loaded.");
        }
        catch (Exception ex)
        {
            LogSource.LogError($"Failed to apply patches: {ex}");
            _harmony.UnpatchSelf();
        }
    }

    public override bool Unload()
    {
        _harmony?.UnpatchSelf();
        _harmony = null;
        return true;
    }
}
