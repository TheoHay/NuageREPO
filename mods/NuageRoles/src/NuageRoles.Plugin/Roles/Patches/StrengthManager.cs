using Photon.Pun;
using NuageRoles.Roles;
using UnityEngine;

namespace NuageRoles.Roles.Patches
{
    public class StrengthManager : MonoBehaviour
    {
        internal PhotonView photonView = null!;
        private bool warnedRejectedRpc;

        private void Start()
        {
            photonView = ((Component)this).GetComponent<PhotonView>();
        }

        [PunRPC]
        internal void setStrengthRPC(string steamID, float newStrength, PhotonMessageInfo info)
        {
            if (!PhotonAuthority.SenderOwnsSteamId(info.Sender, steamID))
            {
                if (!warnedRejectedRpc)
                {
                    warnedRejectedRpc = true;
                    NuageRolesPlugin.Logger.LogWarning($"Rejected setStrengthRPC from actor {info.Sender?.ActorNumber} for unowned steamID={steamID}. Further warnings are suppressed.");
                }
                return;
            }

            PlayerAvatar val = SemiFunc.PlayerAvatarGetFromSteamID(steamID);
            if (val != null)
            {
                val.physGrabber.grabStrength = Mathf.Max(0f, newStrength);
            }
        }
    }
}
