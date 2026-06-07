using System.Collections.Generic;
using HarmonyLib;
using NuageReport.Core.Model;
using NuageReport.Plugin.Config;
using NuageReport.Plugin.Infrastructure;
using UnityEngine;

namespace NuageReport.Plugin.Patches;

[HarmonyPatch(typeof(PhysGrabCart), "ObjectsInCart")]
internal static class CartDetectionPatches
{
    private static readonly Dictionary<string, PendingCartItem> PendingItems = new Dictionary<string, PendingCartItem>(System.StringComparer.Ordinal);

    [HarmonyPostfix]
    private static void ObjectsInCart(PhysGrabCart __instance)
    {
        PatchSafety.Run("PhysGrabCart.ObjectsInCart", () => RecordObjectsInCart(__instance, "PhysGrabCart.ObjectsInCart"));
    }

    internal static int RecordObjectsInCartFromPolling(PhysGrabCart cart)
    {
        return PatchSafety.Try(
            "PollingRecorder.Carts",
            () => RecordObjectsInCart(cart, "PollingRecorder.Carts"),
            0);
    }

    private static int RecordObjectsInCart(PhysGrabCart __instance, string hookName)
    {
        if (__instance == null)
        {
            return 0;
        }

        int cartId = __instance.GetInstanceID();
        System.Collections.Generic.List<PhysGrabObject>? itemsInCart =
            GameAccess.Field<System.Collections.Generic.List<PhysGrabObject>>(__instance, "itemsInCart");
        if (itemsInCart == null || itemsInCart.Count == 0)
        {
            RemovePendingItemsNotInCart(cartId, new HashSet<string>(System.StringComparer.Ordinal));
            return 0;
        }

        PatchSafety.LogHookHit(
            hookName,
            $"items={itemsInCart.Count} active={NuageReportPlugin.Recorder.IsActive}",
            20);

        if (!NuageReportPlugin.EnsureRunActiveFromHook(hookName))
        {
            return 0;
        }

        float now = Time.time;
        float confirmationSeconds = Mathf.Max(0, PluginConfig.Instance.CartConfirmationSeconds.Value);
        HashSet<string> currentlyInThisCart = new HashSet<string>(System.StringComparer.Ordinal);
        int recordedEvents = 0;

        foreach (PhysGrabObject item in itemsInCart)
        {
            ValuableRef? valuable = GameObjectRefs.TryCreateValuableRef(item);
            if (valuable == null)
            {
                continue;
            }

            currentlyInThisCart.Add(valuable.RuntimeId);
            if (!PendingItems.TryGetValue(valuable.RuntimeId, out PendingCartItem pending) || pending.CartId != cartId)
            {
                pending = new PendingCartItem(cartId, now);
                PendingItems[valuable.RuntimeId] = pending;
            }

            if (now - pending.FirstSeenAt < confirmationSeconds)
            {
                continue;
            }

            PlayerRef? player = GameObjectRefs.TryCreatePlayerRef(item);
            bool recorded = NuageReportPlugin.Recorder.TryRecordFirstCarted(
                valuable,
                player,
                player == null ? ConfidenceLevel.High : ConfidenceLevel.Medium,
                RunLifecyclePatches.CurrentLevelName());
            PendingItems.Remove(valuable.RuntimeId);
            if (recorded)
            {
                recordedEvents++;
            }
        }

        RemovePendingItemsNotInCart(cartId, currentlyInThisCart);
        return recordedEvents;
    }

    private static void RemovePendingItemsNotInCart(int cartId, HashSet<string> currentlyInThisCart)
    {
        List<string> remove = new List<string>();
        foreach (KeyValuePair<string, PendingCartItem> item in PendingItems)
        {
            if (item.Value.CartId == cartId && !currentlyInThisCart.Contains(item.Key))
            {
                remove.Add(item.Key);
            }
        }

        foreach (string key in remove)
        {
            PendingItems.Remove(key);
        }
    }

    private readonly struct PendingCartItem
    {
        public PendingCartItem(int cartId, float firstSeenAt)
        {
            CartId = cartId;
            FirstSeenAt = firstSeenAt;
        }

        public int CartId { get; }

        public float FirstSeenAt { get; }
    }
}
