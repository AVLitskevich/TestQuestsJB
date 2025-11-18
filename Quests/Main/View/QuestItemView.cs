using GG.Framework.Views;
using Main.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Features.Quests.Main
{
    public class QuestItemView : UiView
    {
        [field: Header("View")]
        [field: SerializeField] public TMP_Text NameText { get; private set; }
        [field: SerializeField] public TMP_Text DescriptionText { get; private set; }
        [field: SerializeField] public UiIconView Icon { get; private set; }
        [field: SerializeField] public UiRarityView RarityView { get; private set; }
        [field: SerializeField] public RewardListView RewardListView { get; private set; }

        [field: Header("Progress")]
        [field: SerializeField] public GameObject ProgressPanel { get; private set; }
        [field: SerializeField] public TMP_Text ProgressText { get; private set; }
        [field: SerializeField] public Slider ProgressSlider { get; private set; }

        [field: Header("Controls")]
        [field: SerializeField] public UiButtonView CollectButton { get; private set; }
        [field: SerializeField] public UiButtonView GoButton { get; private set; }
        [field: SerializeField] public GameObject CollectedView { get; private set; }
    }
}