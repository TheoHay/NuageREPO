using HarmonyLib;
using NuageRoles;
using Photon.Pun;
using UnityEngine;

namespace NuageRoles.Roles
{
    public class ReaperManager : MonoBehaviourPun
    {
        public bool isReaper;
        public int enemyDeathTimer = 0;
        private bool warnedRejectedStatusRpc;

        private void Start()
        {
            ReaperEventListener.Ensure();
        }

        private void OnDestroy()
        {
            try
            {
                if (photonView != null && photonView.IsMine && photonView.ViewID != 0)
                {
                    PhotonNetwork.RemoveRPCs(photonView);
                }
            }
            catch (System.Exception ex)
            {
                NuageRolesPlugin.Logger.LogWarning((object)$"[RpMr] OnDestroy: RemoveRPCs exception: {ex}");
            }
        }

        [PunRPC]
        public void setReaperStatusRPC(string steamID, bool isReaper, PhotonMessageInfo info)
        {
            if (!PhotonAuthority.SenderOwnsSteamId(info.Sender, steamID))
            {
                if (!warnedRejectedStatusRpc)
                {
                    warnedRejectedStatusRpc = true;
                    NuageRolesPlugin.Logger.LogWarning((object)$"[RpMr] Rejected setReaperStatusRPC from actor {info.Sender?.ActorNumber} for unowned steamID={steamID}. Further warnings are suppressed for this avatar.");
                }
                return;
            }

            if (RunManager.instance == null || RunManager.instance.levelCurrent == null)
            {
                NuageRolesPlugin.Logger.LogWarning((object)$"[RpMr] setReaperStatusRPC: RunManager/level null - ignoring for {steamID}");
                return;
            }
            if (!RunManager.instance.levels.Contains(RunManager.instance.levelCurrent))
            {
                NuageRolesPlugin.Logger.LogInfo((object)$"[RpMr] setReaperStatusRPC: not a runlevel - ignoring for {steamID}");
                return;
            }

            var avatar = SemiFunc.PlayerAvatarGetFromSteamID(steamID);
            if (avatar != null)
            {
                var rm = avatar.GetComponent<ReaperManager>();
                if (rm != null)
                {
                    if (rm.isReaper != isReaper)
                    {
                        NuageRolesPlugin.Logger.LogInfo((object)$"[RpMr] setReaperStatusRPC: received for {steamID}, setTo={isReaper}");
                        rm.isReaper = isReaper;
#if DEBUG
                        NuageRolesPlugin.Logger.LogInfo((object)$"[RpMr] setReaperStatusRPC: Applied isReaper={isReaper} to avatar steamID={steamID}");
#endif
                    }
                }
            }

            if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
            {
                ReaperEvents.RaiseReaperStatusChange(steamID, isReaper);
            }
            else
            {
                NuageRolesPlugin.Logger.LogWarning((object)$"[RpMr] setReaperStatusRPC: Not in room/connected - not notifying master for {steamID}");
            }
        }

        internal bool TryApplyBuff(PlayerAvatar avatar, int maxHealthBonus, int healAmountPerKill, int cooldownFrames)
        {
            if (avatar == null || avatar.playerHealth == null || enemyDeathTimer > 0)
            {
                return false;
            }

            int health = (int)AccessTools.Field(typeof(PlayerHealth), "health").GetValue(avatar.playerHealth);
            if (health <= 0)
            {
                return false;
            }

            int maxHealthBefore = (int)AccessTools.Field(typeof(PlayerHealth), "maxHealth").GetValue(avatar.playerHealth);
            long increasedMaxHealth = (long)maxHealthBefore + Mathf.Max(0, maxHealthBonus);
            int maxHealth = (int)System.Math.Min(int.MaxValue, increasedMaxHealth);
            AccessTools.Field(typeof(PlayerHealth), "maxHealth").SetValue(avatar.playerHealth, maxHealth);

            int healAmount = Mathf.Min(Mathf.Max(0, healAmountPerKill), Mathf.Max(0, maxHealth - health));
            if (healAmount > 0)
            {
                avatar.playerHealth.Heal(healAmount);
            }

            enemyDeathTimer = Mathf.Max(0, cooldownFrames);
#if DEBUG
            NuageRolesPlugin.Logger.LogInfo((object)$"[RpMr] Applied Reaper buff to {avatar.steamID} (health {health} -> {(int)AccessTools.Field(typeof(PlayerHealth), "health").GetValue(avatar.playerHealth)}, max {maxHealthBefore} -> {maxHealth})");
#endif
            return true;
        }

        private void Update()
        {
            if (enemyDeathTimer > 0) enemyDeathTimer--;
        }
    }
}
