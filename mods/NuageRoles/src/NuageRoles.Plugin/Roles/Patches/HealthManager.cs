using Photon.Pun;
using NuageRoles.Roles;
using UnityEngine;

namespace NuageRoles.Roles.Patches
{
    public class HealthManager : MonoBehaviour
    {
        internal PhotonView photonView = null!;
        private bool warnedRejectedRpc;

        private void Start()
        {
            photonView = ((Component)this).GetComponent<PhotonView>();
        }

        [PunRPC]
        internal void setHealthRPC(string steamID, int maxHealth, int health, PhotonMessageInfo info)
        {
            if (!PhotonAuthority.SenderOwnsSteamId(info.Sender, steamID))
            {
                if (!warnedRejectedRpc)
                {
                    warnedRejectedRpc = true;
                    NuageRolesPlugin.Logger.LogWarning($"Rejected setHealthRPC from actor {info.Sender?.ActorNumber} for unowned steamID={steamID}. Further warnings are suppressed.");
                }
                return;
            }

            PlayerAvatar val = SemiFunc.PlayerAvatarGetFromSteamID(steamID);
            if (val != null)
            {
                int safeMaxHealth = Mathf.Max(1, maxHealth);
                val.playerHealth.maxHealth = safeMaxHealth;
                val.playerHealth.health = Mathf.Clamp(health, 0, safeMaxHealth);
            }
        }
    }
}
