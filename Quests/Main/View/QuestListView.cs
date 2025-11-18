using Common;
using GG.Framework.Views;
using Main.Widgets;
using UnityEngine;

namespace Features.Quests.Main
{
    public class QuestListView : UiView
    {
        [field: SerializeField] public RedDotView RedDotView { get; private set; }
        [field: SerializeField] public QuestItemView SingleItemView { get; private set; }
        [field: SerializeField] public UiButtonView ClaimAllButton { get; private set; }
        [field: SerializeField] public SerializableComponentPool<QuestItemView> ItemsPool { get; private set; }
        [field: SerializeField] public int FrameDelayBetweenViews { get; private set; } = 3;
    }
}