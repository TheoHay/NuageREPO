using NuageReport.Plugin.Config;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NuageReport.Plugin.Infrastructure;

internal sealed class PollingRunner : MonoBehaviour
{
    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
        NuageReportPlugin.LogVerbose("NuageReport polling runner Awake.");
    }

    private void Start()
    {
        NuageReportPlugin.LogVerbose("NuageReport polling runner Start.");
    }

    private void Update()
    {
        NuageReportPlugin.TickSurvivingSystems("PollingRunner.Update");
    }

    private void OnGUI()
    {
        Event current = Event.current;
        if (!PluginConfig.Instance.IsModActive() ||
            current == null ||
            current.type != EventType.KeyDown)
        {
            return;
        }

        if (NuageReportPlugin.ReportUi != null &&
            NuageReportPlugin.ReportUi.HandleKeyEvent(current.keyCode, "PollingRunner.OnGUI"))
        {
            current.Use();
        }
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        NuageReportPlugin.LogVerbose("NuageReport polling runner destroyed.");
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        NuageReportPlugin.LogVerbose($"NuageReport scene loaded: {scene.name} ({mode}).");
        NuageReportPlugin.TickSurvivingSystems("PollingRunner.OnSceneLoaded", forcePoll: true);
    }
}
