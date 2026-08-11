using System;
using JetBrains.Annotations;
using UnityEngine;

namespace TeamCherry.SharedUtils;

[Serializable]
public struct MinMaxFloat(float start, float end)
{
	public float Start = start;

	public float End = end;

	[Pure]
	public float GetRandomValue()
	{
		return UnityEngine.Random.Range(Start, End);
	}

	public float GetLerpedValue(float t)
	{
		return Mathf.Lerp(Start, End, t);
	}

	public float GetLerpUnclampedValue(float t)
	{
		return Mathf.LerpUnclamped(Start, End, t);
	}

	public bool IsInRange(float value)
	{
		if (value >= Start)
		{
			return value <= End;
		}
		return false;
	}

	public float GetClampedBetween(float value)
	{
		return GetLerpedValue(GetTBetween(value));
	}

	public float GetTBetween(float value)
	{
		float num = End - Start;
		return (value - Start) / num;
	}
}
