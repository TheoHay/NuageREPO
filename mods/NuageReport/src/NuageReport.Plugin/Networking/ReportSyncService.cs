using System;
using System.Collections.Generic;
using System.Text;
using ExitGames.Client.Photon;
using NuageReport.Plugin.Config;
using NuageReport.Plugin.Infrastructure;
using NuageReport.Plugin.Reports;
using Photon.Pun;
using Photon.Realtime;
using PhotonHashtable = ExitGames.Client.Photon.Hashtable;

namespace NuageReport.Plugin.Networking;

internal sealed class ReportSyncService
{
    private const byte SyncEventCode = 173;
    private const string ProtocolKey = "protocol";
    private const string ProtocolValue = NuageReportPlugin.PluginGuid;
    private const string MessageTypeKey = "messageType";
    private const string MessageFinal = "final";
    private const string MessageLive = "live";
    private const string MessageRequest = "request";
    private const string RequestIncludeFinalKey = "includeFinal";
    private const string RequestIncludeLiveKey = "includeLive";
    private const int MaxSharedSnapshotPayloadBytes = 64 * 1024;
    private const double OutgoingRequestIntervalSeconds = 2;
    private const double RequestedSnapshotResendIntervalSeconds = 10;
    private readonly Dictionary<string, ReceivedSnapshotState> _receivedSnapshots =
        new Dictionary<string, ReceivedSnapshotState>(StringComparer.Ordinal);
    private readonly Dictionary<string, SentSnapshotState> _requestedSnapshotResponses =
        new Dictionary<string, SentSnapshotState>(StringComparer.Ordinal);
    private readonly Dictionary<string, DateTimeOffset> _sentRequests =
        new Dictionary<string, DateTimeOffset>(StringComparer.Ordinal);
    private readonly HashSet<string> _warnedRejectedSenders = new HashSet<string>(StringComparer.Ordinal);
    private string? _lastPublishedFinalHash;
    private string? _lastPublishedLiveHash;
    private Room? _activeRoom;
    private ReportSnapshot? _latestFinalReport;
    private ReportSnapshot? _latestLiveReport;
    private LoadBalancingClient? _subscribedClient;
    private bool _isSubscribed;

    public event Action<ReportSnapshot>? FinalReportReceived;

    public event Action<ReportSnapshot>? LiveReportReceived;

    public event Action? RoomStateReset;

    public ReportSnapshot? LatestFinalReport
    {
        get => _latestFinalReport;
    }

    public ReportSnapshot? LatestLiveReport
    {
        get => _latestLiveReport;
    }

    public bool IsRoomReady
    {
        get
        {
            RefreshRoomState();
            return CanUseNetwork();
        }
    }

    public void RefreshRoomState()
    {
        Room? currentRoom = PhotonNetwork.InRoom ? PhotonNetwork.CurrentRoom : null;
        if (ReferenceEquals(_activeRoom, currentRoom))
        {
            return;
        }

        _activeRoom = currentRoom;
        _latestFinalReport = null;
        _latestLiveReport = null;
        _lastPublishedFinalHash = null;
        _lastPublishedLiveHash = null;
        _receivedSnapshots.Clear();
        _requestedSnapshotResponses.Clear();
        _sentRequests.Clear();
        _warnedRejectedSenders.Clear();
        RoomStateReset?.Invoke();
    }

    public void EnsureSubscribed()
    {
        RefreshRoomState();
        if (!CanUseNetwork())
        {
            Dispose();
            return;
        }

        if (_isSubscribed)
        {
            if (ReferenceEquals(_subscribedClient, PhotonNetwork.NetworkingClient))
            {
                return;
            }

            Dispose();
        }

        LoadBalancingClient? client = PhotonNetwork.NetworkingClient;
        if (client == null)
        {
            return;
        }

        client.EventReceived += HandlePhotonEvent;
        _subscribedClient = client;
        _isSubscribed = true;
        NuageReportPlugin.Log.LogInfo($"Report sync initialized. PhotonEventCode={SyncEventCode}.");
    }

    public void Dispose()
    {
        if (!_isSubscribed)
        {
            return;
        }

        if (_subscribedClient != null)
        {
            _subscribedClient.EventReceived -= HandlePhotonEvent;
        }

        _subscribedClient = null;
        _isSubscribed = false;
    }

    public void PublishFinalReport(ReportSnapshot snapshot)
    {
        if (snapshot == null)
        {
            throw new ArgumentNullException(nameof(snapshot));
        }

        RefreshRoomState();
        _latestFinalReport = snapshot;
        if (!CanShare() || !HostAuthority.IsAuthoritativeHost() || !CanUseNetwork())
        {
            return;
        }

        EnsureSubscribed();
        if (!ShouldPublishChanged(snapshot, ref _lastPublishedFinalHash))
        {
            return;
        }

        RaiseReportSnapshot(snapshot, MessageFinal, RaiseOthers(), SendOptions.SendReliable);
    }

    public void PublishLiveReport(ReportSnapshot snapshot)
    {
        if (snapshot == null)
        {
            throw new ArgumentNullException(nameof(snapshot));
        }

        RefreshRoomState();
        _latestLiveReport = snapshot;
        if (!CanShare() ||
            !PluginConfig.Instance.ShouldShareLiveReport() ||
            !HostAuthority.IsAuthoritativeHost() ||
            !CanUseNetwork())
        {
            return;
        }

        EnsureSubscribed();
        if (!ShouldPublishChanged(snapshot, ref _lastPublishedLiveHash))
        {
            return;
        }

        RaiseReportSnapshot(snapshot, MessageLive, RaiseOthers(), SendOptions.SendUnreliable);
    }

    public void RequestLatestReport()
    {
        RequestLatestReport(includeFinalReport: true, includeLiveReport: true);
    }

    public void RequestLatestReport(bool includeFinalReport, bool includeLiveReport)
    {
        RefreshRoomState();
        if (!CanShare() || !CanUseNetwork())
        {
            return;
        }

        EnsureSubscribed();
        if (!includeFinalReport && !includeLiveReport)
        {
            return;
        }

        if (!ShouldSendRequest(includeFinalReport, includeLiveReport))
        {
            return;
        }

        PhotonHashtable request = new PhotonHashtable
        {
            [ProtocolKey] = ProtocolValue,
            [MessageTypeKey] = MessageRequest,
            [RequestIncludeFinalKey] = includeFinalReport,
            [RequestIncludeLiveKey] = includeLiveReport
        };
        PatchSafety.LogHookHit(
            "ReportSyncService.RequestLatestReport",
            $"final={includeFinalReport} live={includeLiveReport}",
            10);
        Raise(request, RaiseMasterClient(), SendOptions.SendReliable);
    }

    private void HandlePhotonEvent(EventData eventData)
    {
        RefreshRoomState();
        if (eventData.Code != SyncEventCode || eventData.CustomData is not PhotonHashtable table)
        {
            return;
        }

        string? protocol = ReadString(table, ProtocolKey);
        if (!StringComparer.Ordinal.Equals(protocol, ProtocolValue))
        {
            return;
        }

        string? messageType = ReadString(table, MessageTypeKey);
        switch (messageType)
        {
            case MessageFinal:
                if (!IsMasterSender(eventData.Sender))
                {
                    WarnRejectedSender(MessageFinal, eventData.Sender);
                    return;
                }

                HandleFinalReportSync(table);
                break;
            case MessageLive:
                if (!IsMasterSender(eventData.Sender))
                {
                    WarnRejectedSender(MessageLive, eventData.Sender);
                    return;
                }

                HandleLiveReportSync(table);
                break;
            case MessageRequest:
                HandleRequestLatestReport(eventData.Sender, table);
                break;
            default:
                NuageReportPlugin.Log.LogWarning($"Received unknown NuageReport sync message type: {messageType ?? "null"}.");
                break;
        }
    }

    private void HandleFinalReportSync(PhotonHashtable table)
    {
        PatchSafety.Run("ReportSyncService.FinalReportSync", () =>
        {
            if (!ReportSnapshot.TryFromHashtable(table, out ReportSnapshot? snapshot) || snapshot == null)
            {
                NuageReportPlugin.Log.LogWarning("Received malformed NuageReport final report sync payload.");
                return;
            }

            if (!TryAcceptIncomingSnapshot(snapshot))
            {
                return;
            }

            _latestFinalReport = snapshot;
            FinalReportReceived?.Invoke(snapshot);
        });
    }

    private void HandleLiveReportSync(PhotonHashtable table)
    {
        PatchSafety.Run("ReportSyncService.LiveReportSync", () =>
        {
            if (!ReportSnapshot.TryFromHashtable(table, out ReportSnapshot? snapshot) ||
                snapshot == null)
            {
                NuageReportPlugin.Log.LogWarning("Received malformed NuageReport live report sync payload.");
                return;
            }

            if (!TryAcceptIncomingSnapshot(snapshot))
            {
                return;
            }

            _latestLiveReport = snapshot;
            if (PluginConfig.Instance.IsLiveReportEnabled())
            {
                LiveReportReceived?.Invoke(snapshot);
            }
        });
    }

    private void HandleRequestLatestReport(int sender, PhotonHashtable request)
    {
        PatchSafety.Run("ReportSyncService.RequestLatestReport", () =>
        {
            if (!CanShare() || !HostAuthority.IsAuthoritativeHost() || !CanUseNetwork())
            {
                return;
            }

            ReadRequestKinds(request, out bool includeFinalReport, out bool includeLiveReport);
            RaiseEventOptions target = TargetForSender(sender);
            PatchSafety.LogHookHit(
                "ReportSyncService.HandleRequestLatestReport",
                $"sender={sender} final={includeFinalReport} live={includeLiveReport} hasFinal={LatestFinalReport != null} hasLive={LatestLiveReport != null}",
                20);
            if (includeFinalReport &&
                LatestFinalReport != null &&
                ShouldSendRequestedSnapshot(sender, MessageFinal, LatestFinalReport))
            {
                RaiseReportSnapshot(LatestFinalReport, MessageFinal, target, SendOptions.SendReliable);
            }

            if (includeLiveReport &&
                LatestLiveReport != null &&
                PluginConfig.Instance.ShouldShareLiveReport() &&
                ShouldSendRequestedSnapshot(sender, MessageLive, LatestLiveReport))
            {
                RaiseReportSnapshot(LatestLiveReport, MessageLive, target, SendOptions.SendReliable);
            }
        });
    }

    private static void RaiseReportSnapshot(ReportSnapshot snapshot, string messageType, RaiseEventOptions target, SendOptions sendOptions)
    {
        int payloadBytes = EstimatePayloadBytes(snapshot);
        if (payloadBytes > MaxSharedSnapshotPayloadBytes)
        {
            NuageReportPlugin.Log.LogWarning(
                $"Skipped NuageReport {messageType} sync because the payload is too large. " +
                $"bytes={payloadBytes} max={MaxSharedSnapshotPayloadBytes} runId={snapshot.RunId}");
            return;
        }

        PhotonHashtable table = snapshot.ToHashtable();
        table[ProtocolKey] = ProtocolValue;
        table[MessageTypeKey] = messageType;
        PatchSafety.LogHookHit(
            "ReportSyncService.RaiseReportSnapshot",
            $"type={messageType} runId={snapshot.RunId} level={snapshot.LevelName ?? "unknown"} bytes={payloadBytes} reliable={sendOptions.Reliability}",
            20);
        Raise(table, target, sendOptions);
    }

    private static void Raise(PhotonHashtable table, RaiseEventOptions target, SendOptions sendOptions)
    {
        PhotonNetwork.RaiseEvent(SyncEventCode, table, target, sendOptions);
    }

    private static RaiseEventOptions TargetForSender(int sender)
    {
        if (sender > 0)
        {
            return new RaiseEventOptions
            {
                TargetActors = new[] { sender }
            };
        }

        return RaiseOthers();
    }

    private static RaiseEventOptions RaiseOthers()
    {
        return new RaiseEventOptions
        {
            Receivers = ReceiverGroup.Others
        };
    }

    private static RaiseEventOptions RaiseMasterClient()
    {
        return new RaiseEventOptions
        {
            Receivers = ReceiverGroup.MasterClient
        };
    }

    private static void ReadRequestKinds(object? customData, out bool includeFinalReport, out bool includeLiveReport)
    {
        includeFinalReport = true;
        includeLiveReport = true;
        if (customData is not PhotonHashtable request)
        {
            return;
        }

        includeFinalReport = ReadBool(request, RequestIncludeFinalKey, defaultValue: true);
        includeLiveReport = ReadBool(request, RequestIncludeLiveKey, defaultValue: true);
    }

    private static bool ReadBool(PhotonHashtable table, string key, bool defaultValue)
    {
        if (!table.TryGetValue(key, out object? value))
        {
            return defaultValue;
        }

        return value is bool boolValue ? boolValue : defaultValue;
    }

    private bool TryAcceptIncomingSnapshot(ReportSnapshot snapshot)
    {
        string key = snapshot.ReportKind + ":" + snapshot.RunId;
        if (_receivedSnapshots.TryGetValue(key, out ReceivedSnapshotState previous))
        {
            if (StringComparer.Ordinal.Equals(previous.ContentHash, snapshot.ContentHash) ||
                snapshot.GeneratedAtUtc < previous.GeneratedAtUtc)
            {
                return false;
            }

            _receivedSnapshots[key] = new ReceivedSnapshotState(snapshot.ContentHash, snapshot.GeneratedAtUtc);
            return true;
        }

        _receivedSnapshots.Add(key, new ReceivedSnapshotState(snapshot.ContentHash, snapshot.GeneratedAtUtc));
        return true;
    }

    private static bool ShouldPublishChanged(ReportSnapshot snapshot, ref string? lastPublishedHash)
    {
        if (StringComparer.Ordinal.Equals(lastPublishedHash, snapshot.ContentHash))
        {
            return false;
        }

        lastPublishedHash = snapshot.ContentHash;
        return true;
    }

    private bool ShouldSendRequest(bool includeFinalReport, bool includeLiveReport)
    {
        string key = includeFinalReport + ":" + includeLiveReport;
        DateTimeOffset now = DateTimeOffset.UtcNow;
        if (_sentRequests.TryGetValue(key, out DateTimeOffset lastSentAt) &&
            now - lastSentAt < TimeSpan.FromSeconds(OutgoingRequestIntervalSeconds))
        {
            PatchSafety.LogHookHit(
                "ReportSyncService.SkipRequestLatestReport",
                $"final={includeFinalReport} live={includeLiveReport}",
                20);
            return false;
        }

        _sentRequests[key] = now;
        return true;
    }

    private bool ShouldSendRequestedSnapshot(int sender, string messageType, ReportSnapshot snapshot)
    {
        string key = sender.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":" + messageType;
        DateTimeOffset now = DateTimeOffset.UtcNow;
        if (_requestedSnapshotResponses.TryGetValue(key, out SentSnapshotState previous) &&
            StringComparer.Ordinal.Equals(previous.ContentHash, snapshot.ContentHash) &&
            now - previous.SentAtUtc < TimeSpan.FromSeconds(RequestedSnapshotResendIntervalSeconds))
        {
            PatchSafety.LogHookHit(
                "ReportSyncService.SkipRequestedSnapshot",
                $"sender={sender} type={messageType} runId={snapshot.RunId}",
                20);
            return false;
        }

        _requestedSnapshotResponses[key] = new SentSnapshotState(snapshot.ContentHash, now);
        return true;
    }

    private static int EstimatePayloadBytes(ReportSnapshot snapshot)
    {
        int bytes = 512;
        bytes += Encoding.UTF8.GetByteCount(snapshot.ModVersion);
        bytes += Encoding.UTF8.GetByteCount(snapshot.RunId);
        bytes += Encoding.UTF8.GetByteCount(snapshot.LevelName ?? string.Empty);
        bytes += Encoding.UTF8.GetByteCount(snapshot.JsonPayload);
        bytes += Encoding.UTF8.GetByteCount(snapshot.DisplayText);
        bytes += Encoding.UTF8.GetByteCount(snapshot.ContentHash);
        return bytes;
    }

    private static bool CanShare()
    {
        return PluginConfig.Instance.ShouldShareReports();
    }

    private static bool CanUseNetwork()
    {
        return PhotonNetwork.NetworkingClient != null && PhotonNetwork.InRoom;
    }

    private static string? ReadString(PhotonHashtable table, string key)
    {
        return table.TryGetValue(key, out object? value) ? value as string : null;
    }

    private static bool IsMasterSender(int actorNumber)
    {
        return actorNumber > 0 &&
            PhotonNetwork.MasterClient != null &&
            actorNumber == PhotonNetwork.MasterClient.ActorNumber;
    }

    private void WarnRejectedSender(string messageType, int actorNumber)
    {
        if (_warnedRejectedSenders.Add(messageType + ":" + actorNumber))
        {
            NuageReportPlugin.Log.LogWarning(
                $"Rejected NuageReport {messageType} report from non-host actor {actorNumber}. Further matching warnings are suppressed for this room.");
        }
    }

    private readonly struct ReceivedSnapshotState
    {
        public ReceivedSnapshotState(string contentHash, DateTimeOffset generatedAtUtc)
        {
            ContentHash = contentHash;
            GeneratedAtUtc = generatedAtUtc;
        }

        public string ContentHash { get; }

        public DateTimeOffset GeneratedAtUtc { get; }
    }

    private readonly struct SentSnapshotState
    {
        public SentSnapshotState(string contentHash, DateTimeOffset sentAtUtc)
        {
            ContentHash = contentHash;
            SentAtUtc = sentAtUtc;
        }

        public string ContentHash { get; }

        public DateTimeOffset SentAtUtc { get; }
    }
}
