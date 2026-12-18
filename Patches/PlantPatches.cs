using EFT;
using HarmonyLib;

namespace TogglePlacingObjectives.Patches;

[HarmonyPatch(typeof(IdlePlayerState), nameof(IdlePlayerState.Plant))]
internal static class IdlePlayerStatePlantPatch
{
    [HarmonyPostfix]
    private static void Postfix(IdlePlayerState __instance, bool __1, float __2)
    {
        TogglePlant.Arm(__instance, __1, __2);
    }
}

[HarmonyPatch(typeof(PlantPlayerState))]
internal static class PlantPlayerStatePatches
{
    [HarmonyPatch(nameof(PlantPlayerState.Cancel))]
    [HarmonyPrefix]
    private static bool CancelPrefix(PlantPlayerState __instance)
    {
        return !TogglePlant.ShouldSuppressCancel(__instance);
    }

    [HarmonyPatch(nameof(PlantPlayerState.Exit))]
    [HarmonyPostfix]
    private static void ExitPostfix(PlantPlayerState __instance)
    {
        TogglePlant.Disarm(__instance);
    }

    [HarmonyPatch(nameof(PlantPlayerState.Plant))]
    [HarmonyPrefix]
    private static bool PlantPrefix(PlantPlayerState __instance)
    {
        if (!TogglePlant.IsActive(__instance))
        {
            return true;
        }

        TogglePlant.CancelActive();
        return false;
    }
}

[HarmonyPatch(typeof(GamePlayerOwner), nameof(GamePlayerOwner.ClearInteractionState))]
internal static class GamePlayerOwnerClearInteractionStatePatch
{
    [HarmonyPostfix]
    private static void Postfix(GamePlayerOwner __instance)
    {
        // After a placement finishes the game clears the interaction prompt.
        // Rebuild it right away so the next available place action shows
        // without opening and closing the inventory.
        Player player = __instance.Player;
        if (player == null || player.PlaceItemZone == null)
        {
            return;
        }

        __instance.InteractionsChangedHandler();
    }
}
