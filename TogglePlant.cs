using System;
using EFT;
using EFT.Interactive;
using EFT.Quests;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;

namespace TogglePlacingObjectives;

internal static class TogglePlant
{
    private static PlantPlayerState? _activeState;
    private static bool _suppressReleaseCancel;
    private static bool _forceCancel;

    internal static bool IsArmed => IsUsable(_activeState) && IsLocalPlantState(_activeState!);

    internal static bool IsActive(PlantPlayerState state) => IsUsable(state) && IsUsable(_activeState) && SameObject(_activeState!, state) && IsLocalPlantState(state);

    internal static bool IsActiveFor(Player player) =>
        player != null && IsUsable(_activeState) && SameObject(player.MovementContext, _activeState!.MovementContext) && player.CurrentState?.TryCast<PlantPlayerState>() != null;

    internal static void Arm(IdlePlayerState idleState, bool multitool, float plantTime)
    {
        if (!Plugin.ToggleEnabled.Value)
        {
            return;
        }

        Player player = GamePlayerOwner.MyPlayer;
        if (player == null || !SameObject(player.MovementContext, idleState.MovementContext))
        {
            return;
        }

        PlantPlayerState? plantState = player.CurrentState?.TryCast<PlantPlayerState>();
        if (plantState == null)
        {
            return;
        }

        PlaceItemTrigger? zone = player.PlaceItemZone;
        if (zone == null)
        {
            return;
        }

        ConditionLeaveItemAtLocation? condition = FindLeaveItemCondition(player, zone.Id);
        if (condition == null)
        {
            // Not a hide/plant objective:
            // leave the original hold-to-plant
            return;
        }

        _activeState = plantState;
        _suppressReleaseCancel = false;
        _forceCancel = false;

        Plugin.LogSource.LogDebug($"Armed toggle plant: zone={zone.Id}, time={condition.plantTime:0.##}s, multitool={multitool}, requestedTime={plantTime:0.##}s.");
    }

    internal static void Disarm(PlantPlayerState state)
    {
        if (!SameObject(_activeState, state))
        {
            return;
        }

        _activeState = null;
        _suppressReleaseCancel = false;
        _forceCancel = false;
    }

    // True while the key release cancel must be ignored
    internal static bool ShouldSuppressCancel(PlantPlayerState state) => IsActive(state) && _suppressReleaseCancel && !_forceCancel;

    internal static void BeginReleaseCancelWindow() => _suppressReleaseCancel = true;

    internal static void EndReleaseCancelWindow() => _suppressReleaseCancel = false;

    internal static void CancelActive()
    {
        PlantPlayerState? state = _activeState;
        if (!IsUsable(state) || !IsActive(state!))
        {
            return;
        }

        _forceCancel = true;
        try
        {
            state!.Cancel();
        }
        finally
        {
            _forceCancel = false;
            _suppressReleaseCancel = false;
        }
    }

    private static ConditionLeaveItemAtLocation? FindLeaveItemCondition(Player player, string zoneId)
    {
        QuestController? controller = player.QuestController;
        QuestBook? quests = controller != null ? controller.Quests : null;
        if (quests == null)
        {
            return null;
        }

        foreach (ConditionProgressChecker handler in quests.GetConditionHandlersByZone<ConditionZone>(zoneId))
        {
            Condition? condition = handler.Condition;
            ConditionLeaveItemAtLocation? leaveItem = condition?.TryCast<ConditionLeaveItemAtLocation>();
            if (leaveItem != null && handler.CurrentValue < condition!.value)
            {
                return leaveItem;
            }
        }

        return null;
    }

    private static bool IsLocalPlantState(PlantPlayerState state)
    {
        Player player = GamePlayerOwner.MyPlayer;
        if (player == null)
        {
            return false;
        }

        PlantPlayerState? current = player.CurrentState?.TryCast<PlantPlayerState>();
        return current != null && SameObject(current, state) && SameObject(player.MovementContext, state.MovementContext);
    }

    private static bool IsUsable(Il2CppObjectBase? obj) => obj is not null && !obj.WasCollected;

    private static bool SameObject(Il2CppObjectBase? a, Il2CppObjectBase? b)
    {
        if (a is null || b is null)
        {
            return false;
        }

        return !a.WasCollected && !b.WasCollected && a.Pointer == b.Pointer;
    }
}
