using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// 每帧把 Time.deltaTime 分发给状态图标的计时驱动（收割者基础计时、女巫/建筑师/萨满循环计时）。
/// </summary>
public sealed class StatusIconTickRunner : MonoBehaviour
{
    private readonly List<Action<float>> _ticks = new();

    public void Register(Action<float> tick) => _ticks.Add(tick);

    private void Update()
    {
        // 主菜单/加载中无玩家、暂停时时间不流动：玩法计时与骰子轮询都不需要跑，
        // 避免在菜单界面每帧做静态查询与 HUD 重排。
        if (HeroController.instance == null) return;
        if (Time.deltaTime <= 0f) return;

        var delta = Time.deltaTime;
        foreach (var tick in _ticks)
        {
            try
            {
                tick(delta);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[StatusIconTickRunner] tick failed: {ex}");
            }
        }
    }
}
