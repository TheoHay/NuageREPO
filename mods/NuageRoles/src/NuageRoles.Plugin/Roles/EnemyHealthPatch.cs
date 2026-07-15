using System.Collections.Generic;
using HarmonyLib;
using NuageRoles;
using Photon.Pun;
using UnityEngine;

namespace NuageRoles.Roles
{
    [HarmonyPatch(typeof(EnemyHealth))]
    internal static class EnemyHealthPatch
    {
        private const float ProcessedDeathExpirySeconds = 10f;
        private static readonly Dictionary<int, float> ProcessedDeaths = new Dictionary<int, float>();
        private static readonly List<int> ExpiredDeathIds = new List<int>();

        [HarmonyPostfix]
        [HarmonyPatch("DeathImpulseRPC")]
        public static void DeathImpulseRPC_Postfix(EnemyHealth __instance)
        {
            if (__instance == null || !__instance.dead)
            {
                return;
            }

            bool multiplayer = SemiFunc.IsMultiplayer();
            if (multiplayer && !PhotonNetwork.IsMasterClient)
            {
                return;
            }

            if (!TryMarkDeath(__instance))
            {
                return;
            }

            if (multiplayer)
            {
                string[] reapers = ReaperEventListener.GetMasterReapers();
                if (reapers.Length > 0)
                {
                    ReaperEvents.RaiseApplyBuffs(string.Empty, reapers);
                }

                return;
            }

            foreach (PlayerAvatar avatar in SemiFunc.PlayerGetAll())
            {
                if (avatar == null)
                {
                    continue;
                }

                ReaperManager reaper = avatar.GetComponent<ReaperManager>();
                if (reaper == null || !reaper.isReaper)
                {
                    continue;
                }

                reaper.TryApplyBuff(
                    avatar,
                    NuageRolesPlugin.Settings.ReaperMaxHealthBonusPerKill.Value,
                    NuageRolesPlugin.Settings.ReaperHealAmountPerKill.Value,
                    NuageRolesPlugin.Settings.ReaperBuffCooldownFrames.Value);
            }
        }

        private static bool TryMarkDeath(EnemyHealth enemyHealth)
        {
            float now = Time.realtimeSinceStartup;
            if (ProcessedDeaths.Count > 0)
            {
                ExpiredDeathIds.Clear();
                foreach (KeyValuePair<int, float> death in ProcessedDeaths)
                {
                    if (now - death.Value > ProcessedDeathExpirySeconds)
                    {
                        ExpiredDeathIds.Add(death.Key);
                    }
                }

                foreach (int key in ExpiredDeathIds)
                {
                    ProcessedDeaths.Remove(key);
                }
            }

            PhotonView photonView = enemyHealth.GetComponent<PhotonView>() ??
                enemyHealth.GetComponentInParent<PhotonView>();
            int runtimeId = photonView != null && photonView.ViewID != 0
                ? photonView.ViewID
                : enemyHealth.GetInstanceID();
            if (ProcessedDeaths.ContainsKey(runtimeId))
            {
                return false;
            }

            ProcessedDeaths[runtimeId] = now;
            return true;
        }
    }
}
