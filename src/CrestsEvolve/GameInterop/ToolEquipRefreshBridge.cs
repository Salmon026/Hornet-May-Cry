using System.Collections;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Features.StatusIcons;
using UnityEngine;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// 换纹章时等一帧再重扫真实佩戴信息，避免把上一个纹章的工具算到新纹章上。
/// </summary>
public sealed class ToolEquipRefreshBridge : MonoBehaviour
{
    private GameEventHub? _events;
    private ToolEquipIconDriver? _driver;

    public void Initialize(GameEventHub events, ToolEquipIconDriver driver)
    {
        _events = events;
        _driver = driver;
        events.CrestChanged += OnCrestChanged;
        events.SceneChanged += OnSceneChanged;
    }

    private void OnDestroy()
    {
        if (_events == null) return;
        _events.CrestChanged -= OnCrestChanged;
        _events.SceneChanged -= OnSceneChanged;
    }

    private void OnCrestChanged(CrestChangedEvent e) => StartCoroutine(RefreshNextFrame());
    private void OnSceneChanged(string scene) => StartCoroutine(RefreshNextFrame());

    private IEnumerator RefreshNextFrame()
    {
        yield return null;
        _driver?.Refresh();
    }
}
