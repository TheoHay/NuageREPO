using System;
using System.Globalization;
using BepInEx.Configuration;
using NuageReport.Plugin.Config;
using NuageReport.Plugin.Networking;
using NuageReport.Plugin.Reports;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NuageReport.Plugin.UI;

internal sealed class ReportUiController
{
    private enum ReportKey
    {
        None,
        Menu,
        Escape
    }

    private sealed class PageContent
    {
        public PageContent(ReportSnapshot? snapshot, string fallbackText, string footer)
        {
            Snapshot = snapshot;
            FallbackText = fallbackText;
            Footer = footer;
        }

        public ReportSnapshot? Snapshot { get; }

        public string FallbackText { get; }

        public string Footer { get; }
    }

    private readonly ReportSyncService _syncService;
    private readonly Func<ReportSnapshot?> _liveReportProvider;
    private ReportSnapshot? _latestFinalReport;
    private ReportSnapshot? _latestLiveReport;
    private ReportOverlayPage? _overlay;
    private int _lastHandledFrame = -1;
    private ReportKey _lastHandledKey;
    private InputAction? _menuAction;
    private bool _menuActionWasHeld;
    private bool _waitingForShortcutRelease;
    private float _shortcutReleaseWaitStartedAt;
    private float _ignoreHotkeysUntil;
    private int _suppressGameMenuInputFrame = -1;
    private ReportUiTab _selectedTab = ReportUiTab.Summary;

    public ReportUiController(ReportSyncService syncService, Func<ReportSnapshot?> liveReportProvider)
    {
        _syncService = syncService ?? throw new ArgumentNullException(nameof(syncService));
        _liveReportProvider = liveReportProvider ?? throw new ArgumentNullException(nameof(liveReportProvider));
        _syncService.RoomStateReset += HandleRoomStateReset;
    }

    public void Initialize()
    {
        RebuildInputActions();
        NuageReportPlugin.Log.LogInfo(
            $"Report UI initialized. MenuShortcut={PluginConfig.Instance.EffectiveReportMenuShortcut()}, " +
            $"SelectedTab={_selectedTab}, LiveEnabled={PluginConfig.Instance.IsLiveReportEnabled()}, " +
            $"MenuInputAction={_menuAction != null}");
    }

    public void Tick(string source = "Update")
    {
        if (!PluginConfig.Instance.IsModActive())
        {
            Deactivate();
            return;
        }

        KeepOpenMenuValid();

        if (HotkeysAreSuppressed())
        {
            return;
        }

        bool menuActionDown = ActionIsDown(_menuAction, ref _menuActionWasHeld);
        if (PluginConfig.Instance.EffectiveReportMenuShortcut().IsDown() || menuActionDown)
        {
            HandleMenuKey(menuActionDown ? source + "/InputAction" : source + "/KeyboardShortcut");
        }
    }

    public bool HandleKeyEvent(KeyCode keyCode, string source)
    {
        if (!PluginConfig.Instance.IsModActive())
        {
            Deactivate();
            return false;
        }

        if (keyCode == KeyCode.None)
        {
            return false;
        }

        if (keyCode == KeyCode.Escape && TryConsumeEscapeMenuInput(source))
        {
            return true;
        }

        if (HotkeysAreSuppressed())
        {
            return false;
        }

        if (IsMenuKey(keyCode))
        {
            return HandleMenuKey(source);
        }

        return false;
    }

    public void Deactivate()
    {
        CloseOpenPage();
        _menuActionWasHeld = false;
        _waitingForShortcutRelease = false;
    }

    public bool TryConsumeEscapeMenuInput(string source)
    {
        if (_suppressGameMenuInputFrame == Time.frameCount)
        {
            return true;
        }

        if (_overlay == null)
        {
            return false;
        }

        if (!TryMarkHandled(ReportKey.Escape))
        {
            SuppressGameMenuInputThisFrame();
            return true;
        }

        NuageReportPlugin.Log.LogInfo($"Report overlay escape close detected via {source}.");
        CloseOpenPage();
        SuppressHotkeysUntilReleased();
        SuppressGameMenuInputThisFrame();
        return true;
    }

    public void SetLatestFinalReport(ReportSnapshot snapshot)
    {
        _latestFinalReport = snapshot ?? throw new ArgumentNullException(nameof(snapshot));

        RefreshOpenTab(ReportUiTab.Summary);
    }

    public void SetLatestLiveReport(ReportSnapshot snapshot)
    {
        _latestLiveReport = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
        RefreshOpenTab(ReportUiTab.Live);
    }

    private void HandleRoomStateReset()
    {
        _latestFinalReport = null;
        _latestLiveReport = null;
        CloseOpenPage();
    }

    private bool HandleMenuKey(string source)
    {
        if (!TryMarkHandled(ReportKey.Menu))
        {
            return false;
        }

        NuageReportPlugin.Log.LogInfo(
            $"Report menu key detected via {source}. enabledTabs=summary:{IsTabEnabled(ReportUiTab.Summary)} live:{IsTabEnabled(ReportUiTab.Live)} " +
            $"shortcut={PluginConfig.Instance.EffectiveReportMenuShortcut()} hasFinal={HasFinalReport()} hasLive={HasLiveReport()}");

        if (_overlay != null)
        {
            CloseOpenPage();
            SuppressHotkeysUntilReleased();
            return true;
        }

        try
        {
            OpenReportMenu();
        }
        finally
        {
            SuppressHotkeysUntilReleased();
        }

        return true;
    }

    private void OpenReportMenu()
    {
        ReportUiTab preferredTab = _selectedTab;
        ReportUiTab? tab = ChooseAvailableTab(preferredTab);
        if (!tab.HasValue)
        {
            NuageReportPlugin.Log.LogInfo("Report menu did not open because both report tabs are disabled.");
            return;
        }

        _selectedTab = tab.Value;
        PageContent content = ContentFor(_selectedTab);
        CloseOpenPage();
        try
        {
            _overlay = ReportOverlayPage.Create(
                _selectedTab,
                IsTabEnabled(ReportUiTab.Summary),
                IsTabEnabled(ReportUiTab.Live),
                content.Snapshot,
                content.FallbackText,
                content.Footer,
                SelectTabFromOverlay,
                () => _overlay = null);
        }
        catch (Exception ex)
        {
            _overlay = null;
            NuageReportPlugin.Log.LogError($"Failed to open report overlay: {ex}");
        }
    }

    private void SelectTabFromOverlay(ReportUiTab tab)
    {
        SelectTab(tab);
    }

    private void SelectTab(ReportUiTab tab)
    {
        if (!IsTabEnabled(tab))
        {
            KeepOpenMenuValid();
            return;
        }

        _selectedTab = tab;
        UpdateOpenMenuContent();
    }

    private void KeepOpenMenuValid()
    {
        if (_overlay == null || IsTabEnabled(_selectedTab))
        {
            return;
        }

        ReportUiTab? fallbackTab = ChooseAvailableTab(OtherTab(_selectedTab));
        if (!fallbackTab.HasValue)
        {
            CloseOpenPage();
            return;
        }

        SelectTab(fallbackTab.Value);
    }

    private void RefreshOpenTab(ReportUiTab tab)
    {
        if (_overlay != null && _selectedTab == tab && IsTabEnabled(tab))
        {
            UpdateOpenMenuContent();
        }
    }

    private void UpdateOpenMenuContent()
    {
        if (_overlay == null)
        {
            return;
        }

        PageContent content = ContentFor(_selectedTab);
        _overlay.SetContent(
            _selectedTab,
            IsTabEnabled(ReportUiTab.Summary),
            IsTabEnabled(ReportUiTab.Live),
            content.Snapshot,
            content.FallbackText,
            content.Footer);
    }

    private PageContent ContentFor(ReportUiTab tab)
    {
        return tab == ReportUiTab.Live ? LiveContent() : SummaryContent();
    }

    private PageContent SummaryContent()
    {
        ReportSnapshot? snapshot = _latestFinalReport ?? _syncService.LatestFinalReport;
        if (snapshot == null)
        {
            _syncService.RequestLatestReport(includeFinalReport: true, includeLiveReport: false);
            return new PageContent(
                null,
                "No completed level report is available yet.",
                "Summary | No completed report");
        }

        return new PageContent(snapshot, snapshot.DisplayText, FooterForSnapshot(snapshot, "Summary"));
    }

    private PageContent LiveContent()
    {
        ReportSnapshot? snapshot = _liveReportProvider() ?? _latestLiveReport ?? _syncService.LatestLiveReport;
        if (snapshot == null)
        {
            _syncService.RequestLatestReport(includeFinalReport: false, includeLiveReport: true);
            return new PageContent(
                null,
                "No live report is available.",
                "Live | Waiting for an active shared report");
        }

        return new PageContent(snapshot, snapshot.DisplayText, FooterForSnapshot(snapshot, "Live"));
    }

    private bool HasFinalReport()
    {
        return _latestFinalReport != null || _syncService.LatestFinalReport != null;
    }

    private bool HasLiveReport()
    {
        return _latestLiveReport != null || _syncService.LatestLiveReport != null;
    }

    private static ReportUiTab? ChooseAvailableTab(ReportUiTab preferredTab)
    {
        if (IsTabEnabled(preferredTab))
        {
            return preferredTab;
        }

        ReportUiTab fallbackTab = OtherTab(preferredTab);
        return IsTabEnabled(fallbackTab) ? fallbackTab : (ReportUiTab?)null;
    }

    private static bool IsTabEnabled(ReportUiTab tab)
    {
        return tab == ReportUiTab.Live
            ? PluginConfig.Instance.IsLiveReportEnabled()
            : true;
    }

    private static ReportUiTab OtherTab(ReportUiTab tab)
    {
        return tab == ReportUiTab.Live ? ReportUiTab.Summary : ReportUiTab.Live;
    }

    private void RebuildInputActions()
    {
        _menuAction?.Disable();
        _menuAction = CreateInputAction("NuageReport Menu", PluginConfig.Instance.EffectiveReportMenuShortcut().MainKey);
        _menuActionWasHeld = false;
    }

    private static InputAction? CreateInputAction(string name, KeyCode keyCode)
    {
        string? bindingPath = BindingPathFor(keyCode);
        if (bindingPath == null)
        {
            return null;
        }

        InputAction action = new InputAction(name, InputActionType.Button, bindingPath);
        action.Enable();
        return action;
    }

    private static bool ActionIsDown(InputAction? action, ref bool wasHeld)
    {
        if (action == null)
        {
            return false;
        }

        bool isHeld = action.ReadValue<float>() > 0.5f;
        bool isDown = isHeld && !wasHeld;
        wasHeld = isHeld;
        return isDown;
    }

    private bool TryMarkHandled(ReportKey key)
    {
        if (_lastHandledFrame == Time.frameCount && _lastHandledKey == key)
        {
            return false;
        }

        _lastHandledFrame = Time.frameCount;
        _lastHandledKey = key;
        return true;
    }

    private static bool IsMenuKey(KeyCode keyCode)
    {
        KeyboardShortcut shortcut = PluginConfig.Instance.EffectiveReportMenuShortcut();
        return keyCode == shortcut.MainKey;
    }

    private bool HotkeysAreSuppressed()
    {
        if (Time.unscaledTime < _ignoreHotkeysUntil)
        {
            return true;
        }

        if (!_waitingForShortcutRelease)
        {
            return false;
        }

        if (Time.unscaledTime - _shortcutReleaseWaitStartedAt > 2f)
        {
            _waitingForShortcutRelease = false;
            return false;
        }

        if (AnyReportShortcutPressed())
        {
            return true;
        }

        _waitingForShortcutRelease = false;
        return false;
    }

    private void SuppressHotkeysUntilReleased()
    {
        _waitingForShortcutRelease = true;
        _shortcutReleaseWaitStartedAt = Time.unscaledTime;
        _ignoreHotkeysUntil = Time.unscaledTime + 0.15f;
        _menuActionWasHeld = IsActionPressed(_menuAction);
    }

    private void SuppressGameMenuInputThisFrame()
    {
        _suppressGameMenuInputFrame = Time.frameCount;
    }

    private bool AnyReportShortcutPressed()
    {
        return PluginConfig.Instance.EffectiveReportMenuShortcut().IsPressed() ||
               IsActionPressed(_menuAction);
    }

    private static bool IsActionPressed(InputAction? action)
    {
        return action != null && action.ReadValue<float>() > 0.5f;
    }

    private static string? BindingPathFor(KeyCode keyCode)
    {
        return keyCode switch
        {
            KeyCode.F1 => "<Keyboard>/f1",
            KeyCode.F2 => "<Keyboard>/f2",
            KeyCode.F3 => "<Keyboard>/f3",
            KeyCode.F4 => "<Keyboard>/f4",
            KeyCode.F5 => "<Keyboard>/f5",
            KeyCode.F6 => "<Keyboard>/f6",
            KeyCode.F7 => "<Keyboard>/f7",
            KeyCode.F8 => "<Keyboard>/f8",
            KeyCode.F9 => "<Keyboard>/f9",
            KeyCode.F10 => "<Keyboard>/f10",
            KeyCode.F11 => "<Keyboard>/f11",
            KeyCode.F12 => "<Keyboard>/f12",
            KeyCode.Alpha0 => "<Keyboard>/0",
            KeyCode.Alpha1 => "<Keyboard>/1",
            KeyCode.Alpha2 => "<Keyboard>/2",
            KeyCode.Alpha3 => "<Keyboard>/3",
            KeyCode.Alpha4 => "<Keyboard>/4",
            KeyCode.Alpha5 => "<Keyboard>/5",
            KeyCode.Alpha6 => "<Keyboard>/6",
            KeyCode.Alpha7 => "<Keyboard>/7",
            KeyCode.Alpha8 => "<Keyboard>/8",
            KeyCode.Alpha9 => "<Keyboard>/9",
            KeyCode.O => "<Keyboard>/o",
            KeyCode.BackQuote => "<Keyboard>/backquote",
            KeyCode.LeftBracket => "<Keyboard>/leftBracket",
            KeyCode.RightBracket => "<Keyboard>/rightBracket",
            KeyCode.Minus => "<Keyboard>/minus",
            KeyCode.Equals => "<Keyboard>/equals",
            KeyCode.Space => "<Keyboard>/space",
            _ => null
        };
    }

    private void CloseOpenPage()
    {
        if (_overlay == null)
        {
            return;
        }

        ReportOverlayPage overlay = _overlay;
        _overlay = null;
        overlay.Close();
    }

    private static string FooterForSnapshot(ReportSnapshot snapshot, string header)
    {
        string level = string.IsNullOrWhiteSpace(snapshot.LevelName) ? "Unknown level" : snapshot.LevelName!;
        string kind = snapshot.ReportKind == ReportKind.Live ? "Live" : "Complete";
        return string.Format(
            CultureInfo.InvariantCulture,
            "{0} | {1} | {2} | Run {3} | Generated {4:u}",
            header,
            kind,
            level,
            snapshot.RunId,
            snapshot.GeneratedAtUtc);
    }
}
