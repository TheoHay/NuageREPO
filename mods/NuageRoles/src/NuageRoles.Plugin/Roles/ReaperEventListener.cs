using System.Collections.Generic;
using ExitGames.Client.Photon;
using NuageRoles;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

namespace NuageRoles.Roles
{
    internal class ReaperEventListener : MonoBehaviourPunCallbacks, IOnEventCallback
    {
        private static bool _created;
        private static readonly HashSet<string> masterReapers = new HashSet<string>();
        private static readonly HashSet<string> rejectedEventWarnings = new HashSet<string>();

        public static void Ensure()
        {
            if (_created) return;
            _created = true;
            var go = new GameObject("NuageRoles_ReaperEventListener");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<ReaperEventListener>();
            NuageRolesPlugin.Logger.LogInfo("ReaperEventListener created!");
        }

        public static string[] GetMasterReapers()
        {
            lock (masterReapers)
            {
                var arr = new string[masterReapers.Count];
                masterReapers.CopyTo(arr);
                return arr;
            }
        }

        public override void OnEnable() => PhotonNetwork.AddCallbackTarget(this);
        public override void OnDisable() => PhotonNetwork.RemoveCallbackTarget(this);

        private static int GetClampedInt(object[] data, int index, int fallback, int maximum)
        {
            if (index >= data.Length || data[index] == null)
            {
                return Mathf.Clamp(fallback, 0, maximum);
            }

            if (data[index] is int i)
            {
                return Mathf.Clamp(i, 0, maximum);
            }

            if (data[index] is short s)
            {
                return Mathf.Clamp(s, 0, maximum);
            }

            if (data[index] is byte b)
            {
                return b;
            }

            return Mathf.Clamp(fallback, 0, maximum);
        }

        private static void WarnRejectedEventOnce(string eventType, int actorNumber, string detail)
        {
            if (rejectedEventWarnings.Add(eventType + ":" + actorNumber))
            {
                NuageRolesPlugin.Logger.LogWarning($"[RpEsLr] Rejected {eventType} from actor {actorNumber}: {detail}. Further matching warnings are suppressed for this room.");
            }
        }

        public override void OnJoinedRoom()
        {
            lock (masterReapers) masterReapers.Clear();
            rejectedEventWarnings.Clear();
#if DEBUG
            NuageRolesPlugin.Logger.LogInfo("[RpEsLr] OnJoinedRoom: cleared master registry");
#endif
        }

        public override void OnLeftRoom()
        {
            lock (masterReapers) masterReapers.Clear();
            rejectedEventWarnings.Clear();
#if DEBUG
            NuageRolesPlugin.Logger.LogInfo("[RpEsLr] OnLeftRoom: cleared master registry");
#endif
        }

        public override void OnMasterClientSwitched(Player newMasterClient)
        {
            lock (masterReapers) masterReapers.Clear();
            rejectedEventWarnings.Clear();
#if DEBUG
            NuageRolesPlugin.Logger.LogInfo("[RpEsLr] OnMasterClientSwitched: cleared master registry (will repopulate by status events)");
#endif
        }

        public void OnEvent(EventData photonEvent)
        {
            if (photonEvent.Code == ReaperEvents.EV_REAPER_STATUS_CHANGE)
            {
                if (!PhotonNetwork.IsMasterClient ||
                    photonEvent.CustomData is not object[] data ||
                    data.Length < 2)
                    return;

                string? steam = data[0] as string;
                if (string.IsNullOrEmpty(steam))
                    return;

                if (!PhotonAuthority.SenderOwnsSteamId(photonEvent.Sender, steam))
                {
                    WarnRejectedEventOnce("Reaper status", photonEvent.Sender, $"unowned steamID={steam}");
                    return;
                }

                bool isReaper = false;

                if (data[1] is bool b)
                    isReaper = b;
                else if (data[1] is byte bt)
                    isReaper = bt != 0;
                else if (data[1] is int i)
                    isReaper = i != 0;
                else
                    return;

                lock (masterReapers)
                {
                    if (isReaper)
                    {
                        if (masterReapers.Add(steam))
                            NuageRolesPlugin.Logger.LogInfo($"[RpEsLr] Master: Registered reaper {steam}");
                    }
                    else
                    {
                        if (masterReapers.Remove(steam))
                            NuageRolesPlugin.Logger.LogInfo($"[RpEsLr] Master: Unregistered reaper {steam}");
                    }
                }
                return;
            }

            if (photonEvent.Code == ReaperEvents.EV_APPLY_REAPER_BUFFS)
            {
                try
                {
                    if (!PhotonAuthority.IsMaster(photonEvent.Sender) ||
                        photonEvent.CustomData is not object[] data ||
                        data.Length < 2)
                        return;

                    string killer = data[0] as string ?? string.Empty;

                    string[] reapers;
                    if (data[1] is string[] arr)
                        reapers = arr;
                    else
                        return;

                    int maxHealthBonus = GetClampedInt(data, 2, NuageRolesPlugin.Settings.ReaperMaxHealthBonusPerKill.Value, 1000);
                    int healAmountPerKill = GetClampedInt(data, 3, NuageRolesPlugin.Settings.ReaperHealAmountPerKill.Value, 1000);
                    int buffCooldownFrames = GetClampedInt(data, 4, NuageRolesPlugin.Settings.ReaperBuffCooldownFrames.Value, 10000);
#if DEBUG
                    NuageRolesPlugin.Logger.LogInfo($"[RpEsLr] giveReaperStatsRPC: received via event from killer={killer} reapersCount={reapers.Length}");
#endif
                    foreach (var rSteam in reapers)
                    {
                        var avatar = SemiFunc.PlayerAvatarGetFromSteamID(rSteam);
                        if (avatar == null)
                        {
                            NuageRolesPlugin.Logger.LogWarning($"[RpEsLr] giveReaperStatsRPC: cannot find avatar for steamID={rSteam} on this client");
                            continue;
                        }
                        var rm = avatar.GetComponent<ReaperManager>();
                        if (rm == null)
                        {
                            NuageRolesPlugin.Logger.LogWarning($"[RpEsLr] giveReaperStatsRPC: avatar {rSteam} has no ReaperManager on this client");
                            continue;
                        }

                        if (!rm.TryApplyBuff(avatar, maxHealthBonus, healAmountPerKill, buffCooldownFrames))
                        {
                            continue;
                        }
#if DEBUG
                        NuageRolesPlugin.Logger.LogInfo($"[RpEsLr] Applied host-authoritative Reaper buff to {rSteam}.");
#endif
                    }
                }
                catch (System.Exception ex)
                {
                    NuageRolesPlugin.Logger.LogError($"[RpEsLr]: Event handler exception: {ex}");
                }
            }
        }
    }
}
