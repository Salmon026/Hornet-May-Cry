using System.Collections;
using UnityEngine;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// 记忆晶石冰像出现动画期间会跟随 Hero；出现结束后把雕像移到 Hero 附近的不同偏移，
/// 避免多个受伤/回血生成的冰像完全堆在同一位置。
/// </summary>
public sealed class RevengeCrystalStatueOffsetter : MonoBehaviour
{
    private Transform? _hero;
    private Vector3 _offset;

    public void Init(Transform hero, Vector3 offset)
    {
        _hero = hero;
        _offset = offset;
        StartCoroutine(ApplyOffsetAfterAppear());
    }

    private IEnumerator ApplyOffsetAfterAppear()
    {
        yield return new WaitForSeconds(1.3f);
        if (_hero != null)
        {
            transform.position = _hero.position + _offset;
        }
    }
}
