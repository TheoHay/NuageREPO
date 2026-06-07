using System;
using System.Collections.Generic;
using System.Globalization;
using NuageReport.Plugin.Infrastructure;
using NuageReport.Plugin.Reports;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NuageReport.Plugin.UI;

internal sealed class ReportOverlayPage : MonoBehaviour
{
    private const float FallbackFontSize = 18f;
    private const float HeaderHeight = 64f;
    private const float FooterHeight = 42f;
    private const float StackSpacing = 12f;
    private RectTransform? _contentRect;
    private RectTransform? _viewportRect;
    private RectTransform? _scrollTrackRect;
    private RectTransform? _scrollThumbRect;
    private Image? _scrollTrackImage;
    private Image? _scrollThumbImage;
    private TextMeshProUGUI? _titleText;
    private TextMeshProUGUI? _footerText;
    private TextMeshProUGUI? _fallbackText;
    private LayoutElement? _fallbackLayout;
    private ButtonVisual? _summaryTab;
    private ButtonVisual? _liveTab;
    private Action<ReportUiTab>? _tabSelected;
    private Action? _closed;
    private bool _isClosing;
    private bool _layoutDirty;
    private float _scrollOffset;
    private float _maxScrollOffset;
    private CursorLockMode _previousCursorLockState;
    private bool _previousCursorVisible;
    private ReportUiTab _selectedTab;
    private bool _summaryEnabled;
    private bool _liveEnabled;

    public static ReportOverlayPage Create(
        ReportUiTab selectedTab,
        bool summaryEnabled,
        bool liveEnabled,
        ReportSnapshot? snapshot,
        string fallbackText,
        string footer,
        Action<ReportUiTab> tabSelected,
        Action closed)
    {
        GameObject root = new GameObject("NuageReport Report Overlay");
        try
        {
            DontDestroyOnLoad(root);

            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 6000;

            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            root.AddComponent<GraphicRaycaster>();

            CanvasGroup group = root.AddComponent<CanvasGroup>();
            group.alpha = 1f;
            group.interactable = true;
            group.blocksRaycasts = true;

            ReportOverlayPage page = root.AddComponent<ReportOverlayPage>();
            page._tabSelected = tabSelected;
            page._closed = closed;
            page.CaptureCursorState();
            page.Build(root.transform);
            page.SetContent(selectedTab, summaryEnabled, liveEnabled, snapshot, fallbackText, footer);
            return page;
        }
        catch
        {
            Destroy(root);
            throw;
        }
    }

    public void SetContent(
        ReportUiTab selectedTab,
        bool summaryEnabled,
        bool liveEnabled,
        ReportSnapshot? snapshot,
        string fallbackText,
        string footer)
    {
        bool tabChanged = _selectedTab != selectedTab;
        _selectedTab = selectedTab;
        _summaryEnabled = summaryEnabled;
        _liveEnabled = liveEnabled;
        _fallbackText = null;
        _fallbackLayout = null;

        if (_titleText != null)
        {
            _titleText.text = "NuageReport";
        }

        if (_footerText != null)
        {
            _footerText.text = footer;
        }

        ClearContent();
        if (snapshot != null && ReportUiData.TryParse(snapshot.JsonPayload, out ReportUiData? data) && data != null)
        {
            BuildStructuredContent(snapshot, data);
        }
        else
        {
            BuildFallbackContent(string.IsNullOrWhiteSpace(fallbackText) ? "No report data." : fallbackText);
        }

        if (tabChanged)
        {
            _scrollOffset = 0f;
        }

        UpdateTabVisuals();
        _layoutDirty = true;
    }

    public void Close()
    {
        if (_isClosing)
        {
            return;
        }

        _isClosing = true;
        _closed?.Invoke();
        Destroy(gameObject);
    }

    private void Build(Transform root)
    {
        GameObject background = CreatePanel(root, "Background", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        background.GetComponent<Image>().color = new Color(0.01f, 0.012f, 0.014f, 0.88f);

        GameObject window = CreatePanel(root, "Window", Vector2.zero, Vector2.one, new Vector2(64f, 54f), new Vector2(-64f, -54f));
        Image windowImage = window.GetComponent<Image>();
        windowImage.color = new Color(0.035f, 0.043f, 0.048f, 0.96f);
        Outline windowOutline = window.AddComponent<Outline>();
        windowOutline.effectColor = new Color(0.23f, 0.34f, 0.37f, 0.62f);
        windowOutline.effectDistance = new Vector2(1f, -1f);

        GameObject header = CreatePanel(window.transform, "Top Bar", new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -HeaderHeight), Vector2.zero);
        header.GetComponent<Image>().color = new Color(0.055f, 0.067f, 0.072f, 0.98f);

        _titleText = CreateText(header.transform, "Title", 22f, TextAlignmentOptions.MidlineLeft);
        RectTransform titleRect = _titleText.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 0f);
        titleRect.anchorMax = new Vector2(0f, 1f);
        titleRect.pivot = new Vector2(0f, 0.5f);
        titleRect.anchoredPosition = new Vector2(24f, 0f);
        titleRect.sizeDelta = new Vector2(250f, 0f);
        _titleText.fontStyle = FontStyles.Bold;
        _titleText.color = new Color(0.93f, 0.98f, 1f, 1f);
        _titleText.enableWordWrapping = false;
        _titleText.overflowMode = TextOverflowModes.Ellipsis;

        _summaryTab = CreateButton(header.transform, "Summary", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(318f, 0f), new Vector2(126f, 38f), 16f);
        _summaryTab.Button.onClick.AddListener(() => _tabSelected?.Invoke(ReportUiTab.Summary));

        _liveTab = CreateButton(header.transform, "Live", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(450f, 0f), new Vector2(104f, 38f), 16f);
        _liveTab.Button.onClick.AddListener(() => _tabSelected?.Invoke(ReportUiTab.Live));

        ButtonVisual closeButton = CreateButton(header.transform, "X", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-38f, 0f), new Vector2(44f, 38f), 18f);
        closeButton.Button.onClick.AddListener(Close);
        ApplyButtonStyle(closeButton, enabled: true, selected: false, compact: true);

        GameObject contentPanel = CreatePanel(
            window.transform,
            "Content",
            Vector2.zero,
            Vector2.one,
            new Vector2(24f, FooterHeight + 18f),
            new Vector2(-24f, -HeaderHeight - 18f));
        contentPanel.GetComponent<Image>().color = new Color(0.018f, 0.023f, 0.026f, 0.92f);

        GameObject viewport = new GameObject("Viewport");
        viewport.transform.SetParent(contentPanel.transform, worldPositionStays: false);
        _viewportRect = viewport.AddComponent<RectTransform>();
        _viewportRect.anchorMin = Vector2.zero;
        _viewportRect.anchorMax = Vector2.one;
        _viewportRect.offsetMin = new Vector2(22f, 16f);
        _viewportRect.offsetMax = new Vector2(-38f, -16f);
        viewport.AddComponent<RectMask2D>();

        GameObject contentStack = new GameObject("Content Stack");
        contentStack.transform.SetParent(viewport.transform, worldPositionStays: false);
        _contentRect = contentStack.AddComponent<RectTransform>();
        _contentRect.anchorMin = new Vector2(0f, 1f);
        _contentRect.anchorMax = new Vector2(1f, 1f);
        _contentRect.pivot = new Vector2(0f, 1f);
        _contentRect.anchoredPosition = Vector2.zero;
        _contentRect.sizeDelta = new Vector2(0f, 800f);

        VerticalLayoutGroup layout = contentStack.AddComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childForceExpandWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;
        layout.spacing = StackSpacing;
        layout.padding = new RectOffset(0, 0, 0, 0);

        GameObject scrollTrack = CreatePanel(
            contentPanel.transform,
            "Scroll Track",
            new Vector2(1f, 0f),
            Vector2.one,
            new Vector2(-17f, 18f),
            new Vector2(-12f, -18f));
        _scrollTrackRect = scrollTrack.GetComponent<RectTransform>();
        _scrollTrackImage = scrollTrack.GetComponent<Image>();
        _scrollTrackImage.color = new Color(0.16f, 0.21f, 0.23f, 0.55f);

        GameObject scrollThumb = CreatePanel(scrollTrack.transform, "Scroll Thumb", new Vector2(0f, 1f), Vector2.one, Vector2.zero, Vector2.zero);
        _scrollThumbRect = scrollThumb.GetComponent<RectTransform>();
        _scrollThumbRect.anchorMin = new Vector2(0f, 1f);
        _scrollThumbRect.anchorMax = new Vector2(1f, 1f);
        _scrollThumbRect.pivot = new Vector2(0.5f, 1f);
        _scrollThumbRect.sizeDelta = new Vector2(0f, 80f);
        _scrollThumbImage = scrollThumb.GetComponent<Image>();
        _scrollThumbImage.color = new Color(0.45f, 0.72f, 0.74f, 0.9f);

        GameObject footer = CreatePanel(window.transform, "Footer", Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, FooterHeight));
        footer.GetComponent<Image>().color = new Color(0.055f, 0.067f, 0.072f, 0.98f);

        _footerText = CreateText(footer.transform, "Footer Text", 13f, TextAlignmentOptions.Center);
        RectTransform footerRect = _footerText.rectTransform;
        footerRect.anchorMin = Vector2.zero;
        footerRect.anchorMax = Vector2.one;
        footerRect.offsetMin = new Vector2(24f, 0f);
        footerRect.offsetMax = new Vector2(-24f, 0f);
        _footerText.color = new Color(0.66f, 0.78f, 0.8f, 1f);
        _footerText.enableWordWrapping = false;
        _footerText.overflowMode = TextOverflowModes.Ellipsis;
    }

    private void BuildStructuredContent(ReportSnapshot snapshot, ReportUiData data)
    {
        if (_contentRect == null || data.global == null)
        {
            return;
        }

        ReportUiGlobal global = data.global;
        ReportUiPlayer[] players = data.players ?? Array.Empty<ReportUiPlayer>();
        ReportUiCosmeticObjects? cosmeticObjects = data.cosmeticObjects;
        string reportTitle = snapshot.ReportKind == ReportKind.Live ? "Live Report" : "Post Game Summary";
        string reportState = snapshot.ReportKind == ReportKind.Live ? "In progress" : "Complete";

        CreateHero(reportTitle, reportState, snapshot.LevelName);

        GameObject kpis = CreateHorizontalGroup("KPI Row", 94f, 10f);
        AddStatTile(kpis.transform, "Extracted value", Money(global.objectsExtractedValue), CountDetail(global.objectsExtracted, "object"), new Color(0.22f, 0.64f, 0.42f, 1f));
        AddStatTile(kpis.transform, "Value lost", Money(global.objectsValueLost), CountDetail(global.objectsDestroyed, "destroyed"), new Color(0.74f, 0.28f, 0.25f, 1f));
        AddStatTile(kpis.transform, "Detected", Percent(global.objectsDetectedPercent), global.objectsDetected + " / " + global.objectsAtStart, new Color(0.33f, 0.56f, 0.86f, 1f));
        AddStatTile(kpis.transform, "Players hurt", Number(global.playerDamageTaken), "total damage", new Color(0.77f, 0.56f, 0.26f, 1f));

        CreateSectionTitle("Valuables");
        CreateMetricRows(
            new Metric("Map value", Money(global.objectsAtStartValue), CountDetail(global.objectsAtStart, "object")),
            new Metric("Extracted", Money(global.objectsExtractedValue), CountDetail(global.objectsExtracted, "object")),
            new Metric("Missed", Number(global.objectsMissed), "not detected"),
            new Metric("Damaged", Number(global.objectsDamaged), "valuable objects"),
            new Metric("Destroyed", Number(global.objectsDestroyed), Money(global.objectsValueLost) + " lost"),
            new Metric("Detection", Percent(global.objectsDetectedPercent), global.objectsDetected + " found"));

        CreateSectionTitle("Extras and Combat");
        CreateMetricRows(
            new Metric("Monster loot", Money(global.orbsExtractedValue), CountDetail(global.orbsCollected, "orb")),
            new Metric("Loot lost", Money(global.orbsLostValue), CountDetail(global.orbsDestroyed, "orb")),
            new Metric("Cosmetics found", Number(global.cosmeticObjectsFound), CountDetail(global.cosmeticObjectsExisting, "known")),
            new Metric("Monsters killed", Number(global.monstersKilled), Number(global.monsterDamageTaken) + " damage"),
            new Metric("Player damage", Number(global.playerDamageTaken), "taken by crew"));

        CreateSectionTitle("Players");
        if (players.Length == 0)
        {
            CreateEmptyState("No player-specific stats recorded yet.");
        }
        else
        {
            foreach (ReportUiPlayer player in players)
            {
                CreatePlayerRow(player);
            }
        }

        int existingCosmetics = cosmeticObjects?.existing?.Length ?? global.cosmeticObjectsExisting;
        int foundCosmetics = cosmeticObjects?.found?.Length ?? global.cosmeticObjectsFound;
        if (existingCosmetics > 0 || foundCosmetics > 0)
        {
            CreateSectionTitle("Cosmetic Objects");
            CreateMetricRows(
                new Metric("Existing", Number(existingCosmetics), "seen by recorder"),
                new Metric("Found", Number(foundCosmetics), "extracted or found"));
        }
    }

    private void BuildFallbackContent(string text)
    {
        if (_contentRect == null)
        {
            return;
        }

        string normalizedText = text.Replace("\r\n", "\n");
        CreateHero("Text Report", "Compatibility fallback", null);

        string[] lines = normalizedText.Split('\n');
        if (lines.Length <= 1)
        {
            CreateEmptyState(normalizedText);
            return;
        }

        string currentTitle = "Report";
        List<string> sectionLines = new List<string>();
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].TrimEnd();
            if (IsLegacySectionHeader(lines, i))
            {
                FlushFallbackSection(currentTitle, sectionLines);
                sectionLines.Clear();
                currentTitle = TitleCase(line);
                i++;
                continue;
            }

            if (!string.IsNullOrWhiteSpace(line))
            {
                sectionLines.Add(line);
            }
        }

        FlushFallbackSection(currentTitle, sectionLines);
    }

    private void FlushFallbackSection(string title, List<string> lines)
    {
        if (lines.Count == 0)
        {
            return;
        }

        CreateSectionTitle(title);
        GameObject panel = CreateContentPanel(title + " Fallback Rows", Math.Max(54f, 16f + (lines.Count * 34f)), new Color(0.03f, 0.04f, 0.045f, 0.95f));
        VerticalLayoutGroup layout = panel.AddComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childForceExpandWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandHeight = false;
        layout.spacing = 0f;
        layout.padding = new RectOffset(14, 14, 8, 8);

        foreach (string line in lines)
        {
            AddFallbackLine(panel.transform, line);
        }
    }

    private void AddFallbackLine(Transform parent, string line)
    {
        GameObject row = new GameObject("Fallback Row");
        row.transform.SetParent(parent, worldPositionStays: false);
        RectTransform rect = row.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        LayoutElement layout = row.AddComponent<LayoutElement>();
        layout.preferredHeight = 34f;
        layout.minHeight = 34f;

        int separator = line.IndexOf(':');
        if (separator <= 0)
        {
            TextMeshProUGUI text = CreateText(row.transform, "Text", 15f, TextAlignmentOptions.MidlineLeft);
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;
            text.text = line.Trim();
            text.fontStyle = line.StartsWith("  ", StringComparison.Ordinal) ? FontStyles.Normal : FontStyles.Bold;
            text.color = new Color(0.86f, 0.94f, 0.95f, 1f);
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Ellipsis;
            return;
        }

        string label = line.Substring(0, separator).Trim();
        string value = line.Substring(separator + 1).Trim();

        TextMeshProUGUI labelText = CreateText(row.transform, "Label", 13f, TextAlignmentOptions.MidlineLeft);
        SetAnchors(labelText.rectTransform, Vector2.zero, new Vector2(0.48f, 1f), Vector2.zero, new Vector2(-8f, 0f));
        labelText.text = label;
        labelText.color = new Color(0.62f, 0.72f, 0.74f, 1f);
        labelText.enableWordWrapping = false;
        labelText.overflowMode = TextOverflowModes.Ellipsis;

        TextMeshProUGUI valueText = CreateText(row.transform, "Value", 15f, TextAlignmentOptions.MidlineRight);
        SetAnchors(valueText.rectTransform, new Vector2(0.48f, 0f), Vector2.one, new Vector2(8f, 0f), Vector2.zero);
        valueText.text = value;
        valueText.fontStyle = FontStyles.Bold;
        valueText.color = new Color(0.92f, 0.97f, 0.98f, 1f);
        valueText.enableWordWrapping = false;
        valueText.overflowMode = TextOverflowModes.Ellipsis;
    }

    private static bool IsLegacySectionHeader(string[] lines, int index)
    {
        if (index + 1 >= lines.Length)
        {
            return false;
        }

        string header = lines[index].Trim();
        string rule = lines[index + 1].Trim();
        return header.Length > 0 &&
               header.ToUpperInvariant() == header &&
               rule.Length >= 8 &&
               rule.Trim('-').Length == 0;
    }

    private static string TitleCase(string value)
    {
        string lower = value.ToLowerInvariant();
        return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(lower);
    }

    private void CreateHero(string title, string state, string? levelName)
    {
        GameObject hero = CreateContentPanel("Report Header", 64f, new Color(0.045f, 0.058f, 0.064f, 0.98f));
        TextMeshProUGUI titleText = CreateText(hero.transform, "Report Title", 22f, TextAlignmentOptions.MidlineLeft);
        RectTransform titleRect = titleText.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 0f);
        titleRect.anchorMax = new Vector2(0.55f, 1f);
        titleRect.offsetMin = new Vector2(18f, 0f);
        titleRect.offsetMax = new Vector2(-8f, 0f);
        titleText.text = title;
        titleText.fontStyle = FontStyles.Bold;
        titleText.color = new Color(0.95f, 0.99f, 1f, 1f);
        titleText.enableWordWrapping = false;
        titleText.overflowMode = TextOverflowModes.Ellipsis;

        TextMeshProUGUI metaText = CreateText(hero.transform, "Report Meta", 15f, TextAlignmentOptions.MidlineRight);
        RectTransform metaRect = metaText.rectTransform;
        metaRect.anchorMin = new Vector2(0.55f, 0f);
        metaRect.anchorMax = Vector2.one;
        metaRect.offsetMin = new Vector2(8f, 0f);
        metaRect.offsetMax = new Vector2(-18f, 0f);
        metaText.text = string.IsNullOrWhiteSpace(levelName) ? state : state + " | " + levelName;
        metaText.color = new Color(0.62f, 0.78f, 0.8f, 1f);
        metaText.enableWordWrapping = false;
        metaText.overflowMode = TextOverflowModes.Ellipsis;
    }

    private void CreateSectionTitle(string title)
    {
        GameObject section = CreateContentPanel(title + " Title", 30f, new Color(0f, 0f, 0f, 0f));
        Image image = section.GetComponent<Image>();
        image.enabled = false;

        TextMeshProUGUI text = CreateText(section.transform, "Title", 16f, TextAlignmentOptions.MidlineLeft);
        text.rectTransform.offsetMin = new Vector2(2f, 0f);
        text.rectTransform.offsetMax = Vector2.zero;
        text.text = title.ToUpperInvariant();
        text.fontStyle = FontStyles.Bold;
        text.color = new Color(0.5f, 0.72f, 0.74f, 1f);
        text.characterSpacing = 0f;
        text.enableWordWrapping = false;
    }

    private GameObject CreateHorizontalGroup(string name, float height, float spacing)
    {
        GameObject row = CreateContentPanel(name, height, new Color(0f, 0f, 0f, 0f));
        row.GetComponent<Image>().enabled = false;
        HorizontalLayoutGroup layout = row.AddComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childForceExpandWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandHeight = true;
        layout.spacing = spacing;
        return row;
    }

    private void AddStatTile(Transform parent, string label, string value, string detail, Color accent)
    {
        GameObject tile = CreateChildPanel(parent, label + " Tile", new Color(0.03f, 0.04f, 0.045f, 0.98f));
        LayoutElement layout = tile.AddComponent<LayoutElement>();
        layout.flexibleWidth = 1f;
        layout.preferredHeight = 94f;

        GameObject accentBar = CreatePanel(tile.transform, "Accent", new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(4f, 0f));
        accentBar.GetComponent<Image>().color = accent;

        TextMeshProUGUI labelText = CreateText(tile.transform, "Label", 13f, TextAlignmentOptions.TopLeft);
        SetOffsets(labelText.rectTransform, new Vector2(16f, 52f), new Vector2(-12f, -10f));
        labelText.text = label;
        labelText.color = new Color(0.62f, 0.72f, 0.74f, 1f);
        labelText.enableWordWrapping = false;
        labelText.overflowMode = TextOverflowModes.Ellipsis;

        TextMeshProUGUI valueText = CreateText(tile.transform, "Value", 28f, TextAlignmentOptions.MidlineLeft);
        SetOffsets(valueText.rectTransform, new Vector2(16f, 18f), new Vector2(-12f, -24f));
        valueText.text = value;
        valueText.fontStyle = FontStyles.Bold;
        valueText.color = new Color(0.95f, 0.99f, 1f, 1f);
        valueText.enableWordWrapping = false;
        valueText.overflowMode = TextOverflowModes.Ellipsis;

        TextMeshProUGUI detailText = CreateText(tile.transform, "Detail", 12f, TextAlignmentOptions.BottomLeft);
        SetOffsets(detailText.rectTransform, new Vector2(16f, 6f), new Vector2(-12f, -62f));
        detailText.text = detail;
        detailText.color = new Color(0.55f, 0.64f, 0.66f, 1f);
        detailText.enableWordWrapping = false;
        detailText.overflowMode = TextOverflowModes.Ellipsis;
    }

    private void CreateMetricRows(params Metric[] metrics)
    {
        for (int i = 0; i < metrics.Length; i += 2)
        {
            GameObject row = CreateHorizontalGroup("Metric Row", 54f, 10f);
            AddMetricCell(row.transform, metrics[i]);
            if (i + 1 < metrics.Length)
            {
                AddMetricCell(row.transform, metrics[i + 1]);
            }
            else
            {
                AddMetricCell(row.transform, new Metric(string.Empty, string.Empty, string.Empty), visible: false);
            }
        }
    }

    private void AddMetricCell(Transform parent, Metric metric, bool visible = true)
    {
        GameObject cell = CreateChildPanel(parent, "Metric", visible ? new Color(0.028f, 0.035f, 0.039f, 0.96f) : new Color(0f, 0f, 0f, 0f));
        cell.GetComponent<Image>().enabled = visible;
        LayoutElement layout = cell.AddComponent<LayoutElement>();
        layout.flexibleWidth = 1f;
        layout.preferredHeight = 54f;

        if (!visible)
        {
            return;
        }

        TextMeshProUGUI label = CreateText(cell.transform, "Label", 13f, TextAlignmentOptions.MidlineLeft);
        SetOffsets(label.rectTransform, new Vector2(14f, 0f), new Vector2(-260f, 0f));
        label.text = metric.Label;
        label.color = new Color(0.64f, 0.74f, 0.76f, 1f);
        label.enableWordWrapping = false;
        label.overflowMode = TextOverflowModes.Ellipsis;

        TextMeshProUGUI value = CreateText(cell.transform, "Value", 18f, TextAlignmentOptions.MidlineRight);
        SetOffsets(value.rectTransform, new Vector2(145f, 0f), new Vector2(-130f, 0f));
        value.text = metric.Value;
        value.fontStyle = FontStyles.Bold;
        value.color = new Color(0.93f, 0.97f, 0.98f, 1f);
        value.enableWordWrapping = false;
        value.overflowMode = TextOverflowModes.Ellipsis;

        TextMeshProUGUI detail = CreateText(cell.transform, "Detail", 12f, TextAlignmentOptions.MidlineRight);
        SetOffsets(detail.rectTransform, new Vector2(270f, 0f), new Vector2(-14f, 0f));
        detail.text = metric.Detail;
        detail.color = new Color(0.5f, 0.6f, 0.62f, 1f);
        detail.enableWordWrapping = false;
        detail.overflowMode = TextOverflowModes.Ellipsis;
    }

    private void CreatePlayerRow(ReportUiPlayer player)
    {
        string playerName = string.IsNullOrWhiteSpace(player.displayName) ? player.playerId : player.displayName;
        GameObject row = CreateContentPanel("Player Row", 82f, new Color(0.03f, 0.039f, 0.043f, 0.98f));

        TextMeshProUGUI name = CreateText(row.transform, "Name", 18f, TextAlignmentOptions.MidlineLeft);
        SetAnchors(name.rectTransform, new Vector2(0f, 0f), new Vector2(0.28f, 1f), new Vector2(16f, 0f), new Vector2(-8f, 0f));
        name.text = playerName;
        name.fontStyle = FontStyles.Bold;
        name.color = new Color(0.95f, 0.99f, 1f, 1f);
        name.enableWordWrapping = false;
        name.overflowMode = TextOverflowModes.Ellipsis;

        AddPlayerStat(row.transform, new Vector2(0.30f, 0f), new Vector2(0.48f, 1f), "Cart/cashout", CountAndMoney(player.objectsPutInCartOrCashout, player.objectsPutInCartOrCashoutValue));
        AddPlayerStat(row.transform, new Vector2(0.50f, 0f), new Vector2(0.66f, 1f), "Extracted weight", Weight(player.extractedObjectWeight));
        AddPlayerStat(row.transform, new Vector2(0.68f, 0f), new Vector2(0.84f, 1f), "Detected", CountAndMoney(player.objectsDetected, player.objectsDetectedValue));
        AddPlayerStat(row.transform, new Vector2(0.86f, 0f), new Vector2(1f, 1f), "Damage taken", Number(player.damageTaken));
    }

    private void AddPlayerStat(Transform parent, Vector2 anchorMin, Vector2 anchorMax, string label, string value)
    {
        GameObject group = new GameObject(label);
        group.transform.SetParent(parent, worldPositionStays: false);
        RectTransform rect = group.AddComponent<RectTransform>();
        SetAnchors(rect, anchorMin, anchorMax, Vector2.zero, Vector2.zero);

        TextMeshProUGUI labelText = CreateText(group.transform, "Label", 11f, TextAlignmentOptions.BottomLeft);
        SetAnchors(labelText.rectTransform, new Vector2(0f, 0.50f), Vector2.one, new Vector2(0f, 0f), new Vector2(-8f, -8f));
        labelText.text = label;
        labelText.color = new Color(0.54f, 0.64f, 0.66f, 1f);
        labelText.enableWordWrapping = false;
        labelText.overflowMode = TextOverflowModes.Ellipsis;

        TextMeshProUGUI valueText = CreateText(group.transform, "Value", 17f, TextAlignmentOptions.TopLeft);
        SetAnchors(valueText.rectTransform, Vector2.zero, new Vector2(1f, 0.55f), new Vector2(0f, 8f), new Vector2(-8f, 0f));
        valueText.text = value;
        valueText.fontStyle = FontStyles.Bold;
        valueText.color = new Color(0.87f, 0.94f, 0.95f, 1f);
        valueText.enableWordWrapping = false;
        valueText.overflowMode = TextOverflowModes.Ellipsis;
    }

    private void CreateEmptyState(string text)
    {
        GameObject panel = CreateContentPanel("Empty State", 58f, new Color(0.028f, 0.035f, 0.039f, 0.96f));
        TextMeshProUGUI label = CreateText(panel.transform, "Text", 15f, TextAlignmentOptions.MidlineLeft);
        label.rectTransform.offsetMin = new Vector2(16f, 0f);
        label.rectTransform.offsetMax = new Vector2(-16f, 0f);
        label.text = text;
        label.color = new Color(0.62f, 0.72f, 0.74f, 1f);
        label.enableWordWrapping = false;
        label.overflowMode = TextOverflowModes.Ellipsis;
    }

    private void LateUpdate()
    {
        KeepModalInputState();

        if (!_layoutDirty)
        {
            return;
        }

        RefreshContentHeight();
        _layoutDirty = false;
    }

    private void Update()
    {
        KeepModalInputState();

        float wheel = Input.mouseScrollDelta.y;
        if (Mathf.Abs(wheel) > 0.01f)
        {
            _scrollOffset = Mathf.Clamp(_scrollOffset - (wheel * 58f), 0f, _maxScrollOffset);
            ApplyScrollOffset();
        }
    }

    private void RefreshContentHeight()
    {
        if (_contentRect == null || _viewportRect == null)
        {
            return;
        }

        Canvas.ForceUpdateCanvases();
        float viewportHeight = Mathf.Max(300f, _viewportRect.rect.height);
        if (_fallbackText != null && _fallbackLayout != null)
        {
            float width = Mathf.Max(300f, _viewportRect.rect.width - 36f);
            Vector2 preferred = _fallbackText.GetPreferredValues(_fallbackText.text, width, 0f);
            _fallbackLayout.preferredHeight = Mathf.Max(viewportHeight, preferred.y + 36f);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(_contentRect);
        float contentHeight = Mathf.Max(viewportHeight, LayoutUtility.GetPreferredHeight(_contentRect));
        _contentRect.sizeDelta = new Vector2(0f, contentHeight);
        _maxScrollOffset = Mathf.Max(0f, contentHeight - viewportHeight);
        _scrollOffset = Mathf.Clamp(_scrollOffset, 0f, _maxScrollOffset);
        ApplyScrollOffset();
    }

    private void ApplyScrollOffset()
    {
        if (_contentRect == null)
        {
            return;
        }

        _contentRect.anchoredPosition = new Vector2(0f, _scrollOffset);
        UpdateScrollThumb();
    }

    private void UpdateScrollThumb()
    {
        if (_viewportRect == null ||
            _scrollTrackRect == null ||
            _scrollThumbRect == null ||
            _scrollTrackImage == null ||
            _scrollThumbImage == null)
        {
            return;
        }

        bool scrollable = _maxScrollOffset > 1f;
        _scrollTrackImage.enabled = scrollable;
        _scrollThumbImage.enabled = scrollable;
        if (!scrollable)
        {
            return;
        }

        float trackHeight = Mathf.Max(1f, _scrollTrackRect.rect.height);
        float viewportHeight = Mathf.Max(1f, _viewportRect.rect.height);
        float bodyHeight = viewportHeight + _maxScrollOffset;
        float thumbHeight = Mathf.Clamp(trackHeight * (viewportHeight / bodyHeight), 42f, trackHeight);
        float travel = Mathf.Max(0f, trackHeight - thumbHeight);
        float normalizedOffset = _scrollOffset / _maxScrollOffset;
        _scrollThumbRect.sizeDelta = new Vector2(0f, thumbHeight);
        _scrollThumbRect.anchoredPosition = new Vector2(0f, -normalizedOffset * travel);
    }

    private void UpdateTabVisuals()
    {
        if (_summaryTab != null)
        {
            ApplyButtonStyle(_summaryTab, _summaryEnabled, _selectedTab == ReportUiTab.Summary, compact: false);
        }

        if (_liveTab != null)
        {
            ApplyButtonStyle(_liveTab, _liveEnabled, _selectedTab == ReportUiTab.Live, compact: false);
        }
    }

    private void ClearContent()
    {
        if (_contentRect == null)
        {
            return;
        }

        for (int i = _contentRect.childCount - 1; i >= 0; i--)
        {
            Destroy(_contentRect.GetChild(i).gameObject);
        }
    }

    private void OnDestroy()
    {
        RestoreCursorState();

        if (_isClosing)
        {
            return;
        }

        _isClosing = true;
        _closed?.Invoke();
    }

    private void CaptureCursorState()
    {
        _previousCursorLockState = Cursor.lockState;
        _previousCursorVisible = Cursor.visible;
        KeepModalInputState();
    }

    private void KeepModalInputState()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        InputManager? inputManager = InputManager.instance;
        if (inputManager == null)
        {
            return;
        }

        GameAccess.SetFloatFieldAtLeast(inputManager, "disableAimingTimer", 0.25f);
        GameAccess.SetFloatFieldAtLeast(inputManager, "disableMovementTimer", 0.25f);
    }

    private void RestoreCursorState()
    {
        Cursor.lockState = _previousCursorLockState;
        Cursor.visible = _previousCursorVisible;
    }

    private GameObject CreateContentPanel(string name, float height, Color color)
    {
        if (_contentRect == null)
        {
            throw new InvalidOperationException("Content root has not been built.");
        }

        GameObject panel = CreateChildPanel(_contentRect, name, color);
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(0f, height);
        LayoutElement layout = panel.AddComponent<LayoutElement>();
        layout.preferredHeight = height;
        layout.minHeight = height;
        layout.flexibleWidth = 1f;
        return panel;
    }

    private static GameObject CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject panel = new GameObject(name);
        panel.transform.SetParent(parent, worldPositionStays: false);
        RectTransform rect = panel.AddComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        panel.AddComponent<Image>();
        return panel;
    }

    private static GameObject CreateChildPanel(Transform parent, string name, Color color)
    {
        GameObject panel = new GameObject(name);
        panel.transform.SetParent(parent, worldPositionStays: false);
        RectTransform rect = panel.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        Image image = panel.AddComponent<Image>();
        image.color = color;
        return panel;
    }

    private static TextMeshProUGUI CreateText(Transform parent, string name, float fontSize, TextAlignmentOptions alignment)
    {
        GameObject textObject = new GameObject(name);
        textObject.transform.SetParent(parent, worldPositionStays: false);
        RectTransform rect = textObject.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.text = string.Empty;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.richText = false;
        return text;
    }

    private static ButtonVisual CreateButton(Transform parent, string label, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 size, float fontSize)
    {
        GameObject buttonObject = new GameObject(label + " Button");
        buttonObject.transform.SetParent(parent, worldPositionStays: false);
        RectTransform rect = buttonObject.AddComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        Image image = buttonObject.AddComponent<Image>();
        image.color = new Color(0.09f, 0.12f, 0.13f, 0.96f);

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;

        TextMeshProUGUI text = CreateText(buttonObject.transform, "Label", fontSize, TextAlignmentOptions.Center);
        text.text = label;
        text.color = Color.white;
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Ellipsis;
        RectTransform textRect = text.rectTransform;
        textRect.offsetMin = new Vector2(8f, 0f);
        textRect.offsetMax = new Vector2(-8f, 0f);

        return new ButtonVisual(button, image, text);
    }

    private static void ApplyButtonStyle(ButtonVisual visual, bool enabled, bool selected, bool compact)
    {
        visual.Button.interactable = enabled;

        Color normal = selected
            ? new Color(0.13f, 0.45f, 0.46f, 0.98f)
            : new Color(0.075f, 0.095f, 0.105f, compact ? 0.7f : 0.96f);
        Color highlighted = selected
            ? new Color(0.16f, 0.55f, 0.56f, 1f)
            : new Color(0.13f, 0.18f, 0.19f, 0.98f);
        Color pressed = selected
            ? new Color(0.09f, 0.32f, 0.34f, 1f)
            : new Color(0.045f, 0.06f, 0.065f, 1f);
        Color disabled = new Color(0.06f, 0.065f, 0.07f, 0.55f);

        ColorBlock colors = visual.Button.colors;
        colors.normalColor = normal;
        colors.highlightedColor = highlighted;
        colors.pressedColor = pressed;
        colors.selectedColor = highlighted;
        colors.disabledColor = disabled;
        colors.fadeDuration = 0.08f;
        colors.colorMultiplier = 1f;
        visual.Button.colors = colors;

        visual.Background.color = enabled ? normal : disabled;
        visual.Label.color = enabled
            ? (selected ? new Color(0.98f, 1f, 1f, 1f) : new Color(0.74f, 0.84f, 0.86f, 1f))
            : new Color(0.42f, 0.49f, 0.5f, 1f);
        visual.Label.fontStyle = selected ? FontStyles.Bold : FontStyles.Normal;
    }

    private static void SetOffsets(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    private static void SetAnchors(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    private static string Money(int value)
    {
        return "$" + value.ToString("N0", CultureInfo.InvariantCulture);
    }

    private static string Number(int value)
    {
        return value.ToString("N0", CultureInfo.InvariantCulture);
    }

    private static string Percent(float value)
    {
        return value.ToString("0.##", CultureInfo.InvariantCulture) + "%";
    }

    private static string Weight(float value)
    {
        return value.ToString("0.##", CultureInfo.InvariantCulture);
    }

    private static string CountAndMoney(int count, int value)
    {
        return Number(count) + " / " + Money(value);
    }

    private static string CountDetail(int count, string singular)
    {
        return Number(count) + " " + singular + (count == 1 ? string.Empty : "s");
    }

    private sealed class Metric
    {
        public Metric(string label, string value, string detail)
        {
            Label = label;
            Value = value;
            Detail = detail;
        }

        public string Label { get; }

        public string Value { get; }

        public string Detail { get; }
    }

    private sealed class ButtonVisual
    {
        public ButtonVisual(Button button, Image background, TextMeshProUGUI label)
        {
            Button = button;
            Background = background;
            Label = label;
        }

        public Button Button { get; }

        public Image Background { get; }

        public TextMeshProUGUI Label { get; }
    }
}
