using Photon.Pun;
using Photon.Realtime;

namespace NuageRoles.Roles
{
    internal static class PhotonAuthority
    {
        public static bool IsMaster(int actorNumber)
        {
            return actorNumber > 0 &&
                PhotonNetwork.MasterClient != null &&
                actorNumber == PhotonNetwork.MasterClient.ActorNumber;
        }

        public static bool SenderOwnsSteamId(Player? sender, string? steamId)
        {
            return sender != null && SenderOwnsSteamId(sender.ActorNumber, steamId);
        }

        public static bool SenderOwnsSteamId(int actorNumber, string? steamId)
        {
            if (actorNumber <= 0 || string.IsNullOrWhiteSpace(steamId))
            {
                return false;
            }

            PlayerAvatar avatar = SemiFunc.PlayerAvatarGetFromSteamID(steamId);
            return avatar != null &&
                avatar.photonView != null &&
                avatar.photonView.OwnerActorNr == actorNumber;
        }

    }
}
