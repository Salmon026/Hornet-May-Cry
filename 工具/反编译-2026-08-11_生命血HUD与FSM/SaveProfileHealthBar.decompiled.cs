using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SaveProfileHealthBar : MonoBehaviour
{
	private enum CrestTypes
	{
		Hunter,
		Hunter_v2,
		Hunter_v3,
		Cloakless,
		Cursed,
		Reaper,
		Spell,
		Toolmaster,
		Wanderer,
		Warrior,
		Witch
	}

	[Serializable]
	private struct CrestTypeInfo
	{
		public Sprite SpoolImage;

		public Sprite SpoolImageSteel;
	}

	[SerializeField]
	[ArrayForEnum(typeof(CrestTypes))]
	private CrestTypeInfo[] crests;

	[Space]
	[SerializeField]
	private Image spoolImage;

	[SerializeField]
	private Image healthTemplate;

	private readonly List<Image> healthImages = new List<Image>(10);

	private void OnValidate()
	{
		ArrayForEnumAttribute.EnsureArraySize(ref crests, typeof(CrestTypes));
	}

	private void Awake()
	{
		OnValidate();
		healthTemplate.gameObject.SetActive(value: false);
	}

	public void ShowHealth(int numberToShow, bool steelsoulMode, string crestId)
	{
		if (Enum.TryParse<CrestTypes>(crestId, out var result))
		{
			CrestTypeInfo crestTypeInfo = crests[(int)result];
			spoolImage.sprite = (steelsoulMode ? crestTypeInfo.SpoolImageSteel : crestTypeInfo.SpoolImage);
		}
		else
		{
			Debug.LogError("Could not parse crest id " + crestId, this);
		}
		for (int num = numberToShow - healthImages.Count; num > 0; num--)
		{
			healthImages.Add(UnityEngine.Object.Instantiate(healthTemplate, healthTemplate.transform.parent));
		}
		for (int i = 0; i < healthImages.Count; i++)
		{
			healthImages[i].gameObject.SetActive(i < numberToShow);
		}
	}
}
