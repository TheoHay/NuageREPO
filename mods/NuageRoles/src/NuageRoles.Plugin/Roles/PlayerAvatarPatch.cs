using HarmonyLib;
using NuageRoles;
using NuageRoles.Roles.Patches;
using Unity.VisualScripting;
using UnityEngine;

namespace NuageRoles.Roles
{
    [HarmonyPatch(typeof(PlayerAvatar))]
    internal static class PlayerAvatarPatch
    {
        [HarmonyPostfix]
        [HarmonyPatch("Awake")]
        private static void Awake_Postfix(PlayerAvatar __instance)
        {
            // Ensure each avatar has a ReaperManager
            if (!__instance.gameObject.GetComponent<ReaperManager>())
            {
                __instance.gameObject.AddComponent<ReaperManager>();
                NuageRolesPlugin.Logger.LogInfo((object)$"[PrArPch]: Added ReaperManager to avatar steamID={__instance.steamID} pv={(__instance.photonView != null ? __instance.photonView.ViewID.ToString() : "null")}");
            }
            else
            {
                NuageRolesPlugin.Logger.LogInfo((object)$"[PrArPch]: avatar already has ReaperManager steamID={__instance.steamID} pv={(__instance.photonView != null ? __instance.photonView.ViewID.ToString() : "null")}");
            }

            if (!__instance.gameObject.GetComponent<EngineerManager>())
            {
                __instance.gameObject.AddComponent<EngineerManager>();
            }

            // Make sure event listener exists on every client
            ReaperEventListener.Ensure();
        }
    }
}
