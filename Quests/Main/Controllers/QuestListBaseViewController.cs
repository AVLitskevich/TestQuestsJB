using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Features.Quests.Model;
using Features.Quests.Model.Commands;
using GG.Framework;
using GG.Framework.Views;
using Models;
using Models.Commands;
using Statics;
using UnityEngine.Pool;
using VContainer;

namespace Features.Quests.Main
{
    public class QuestItemComparer : IComparer<IQuestItemViewController>
    {
        public static QuestItemComparer Instance { get; } = new ();
        
        public int Compare(IQuestItemViewController x, IQuestItemViewController y)
        {
            if (ReferenceEquals(x, y)) return 0;
            if (y is null) return 1;
            if (x is null) return -1;
            
            var isCollectedComparison = x.IsCollected.CompareTo(y.IsCollected);
            if (isCollectedComparison != 0)
                return isCollectedComparison;
            
            var canCollectComparison = x.CanCollect.CompareTo(y.CanCollect);
            if (canCollectComparison != 0)
                return -canCollectComparison;

            return x.Order.CompareTo(y.Order);
        }
    }
    
    public interface IQuestListInitData
    {
        public DynUserQuestList UserQuestList { get; }
    }
    
    public abstract class QuestListBaseViewController<T> : ExternalViewController<QuestListView, T>
        where T : struct, IQuestListInitData
    {
        [Inject] private readonly ILogMember _logMember;
        [Inject] private readonly ITimeService _timeService;
        [Inject] private readonly IPerformer _performer;
        [Inject] private readonly RewardUtils _rewardUtils;

        public DynUserQuestList QuestList { get; private set; }

        public virtual bool CanRefreshQuestList => _itemControllers.Exists(x => x.IsCollected == false && x.CanCollect == false); 
        protected virtual IComparer<IQuestItemViewController> GetListComparer() => QuestItemComparer.Instance;
        
        protected readonly List<DynQuest> SortedQuests = new();

        private CancellationTokenSource _createListCts;
        private UtcTimestamp? _lastSetupQuestsTimestamp;
        private List<IQuestItemViewController> _itemControllers;

        private bool _disableUpdate;

        protected override bool HandleInit(T initData)
        {
            _itemControllers = new List<IQuestItemViewController>();
            QuestList = initData.UserQuestList;
            QuestList.UpdateQuestsStatus();
            
            if (MutableView.RedDotView)
                MutableView.RedDotView.SetState(false);

            RecreateQuestList(MutableView.FrameDelayBetweenViews);

            if (MutableView.ClaimAllButton)
                Disposables.Add(MutableView.ClaimAllButton.Subscribe(HandleClaimAllClick));

            QuestList.OnQuestListUpdated += HandleQuestListUpdated;
            return base.HandleInit(initData);
        }

        protected override void HandleRefresh()
        {
            base.HandleRefresh();
            ReorderList();
        }

        protected override void HandleDestroy()
        {
            base.HandleDestroy();
            _createListCts?.Cancel();
            QuestList.OnQuestListUpdated -= HandleQuestListUpdated;
            _itemControllers.ForEach(x => x.Dispose());
            _itemControllers.Clear();
        }

        protected abstract IQuestItemViewController InitController(QuestItemView view, DynQuest dynQuest);

        protected void RecreateQuestList(int frameDelayBetweenViews = 0)
        {
            _createListCts?.Cancel();
            _createListCts = new CancellationTokenSource();
            RecreateQuestList(frameDelayBetweenViews, _createListCts.Token).Forget();
        }
        
        private async UniTaskVoid RecreateQuestList(int frameDelayBetweenViews, CancellationToken ct)
        {
            if (QuestList.ReadOnlyQuests.Count == 0)
            {
                _logMember.Error($"[QuestListView] No quests in quest list {QuestList.StaticId}");
                return;
            }
            
            if (MutableView.SingleItemView != null)
            {
                if (QuestList.ReadOnlyQuests.Count > 1)
                    _logMember.Error("[QuestListView] Single quest item setup, but more than one quest in list");

                var dynQuest = QuestList.ReadOnlyQuests.First();
                var controller = InitController(MutableView.SingleItemView, dynQuest);
                _itemControllers.Add(controller);
                return;
            }
            
            MutableView.ItemsPool.ReleaseAll();
            _itemControllers.ForEach(x => x.Dispose());
            _itemControllers.Clear();

            var quests = GetSortedQuests();
            // ReSharper disable once ForCanBeConvertedToForeach
            for (var i = 0; i < quests.Count; i++)
            {
                var item = MutableView.ItemsPool.Get();
                var controller = InitController(item, quests[i]);
                _itemControllers.Add(controller);
                await UniTask.DelayFrame(frameDelayBetweenViews, cancellationToken: ct);
            }
            
            ReorderList();
        }

        protected virtual IReadOnlyList<DynQuest> GetSortedQuests()
        {
            SortedQuests.Clear();
            SortedQuests.AddRange(QuestList.ReadOnlyQuests);
            SortedQuests.Sort(QuestComparer.Instance);
            return SortedQuests;
        }

        private void ReorderList()
        {
            bool reorderItems = _itemControllers.Count > 1;
            if (!reorderItems && MutableView.RedDotView == null)
                return;
            
            if (reorderItems)
                _itemControllers.Sort(GetListComparer());
            
            int collectableRewards = 0;
            for (int i = 0; i < _itemControllers.Count; i++)
            {
                var controller = _itemControllers[i];
                if (reorderItems)
                    controller.SetSiblingIndex(i);
                
                if (controller.CanCollect && !controller.IsCollected)
                    collectableRewards++;
            }
            
            if (MutableView.RedDotView)
                MutableView.RedDotView.SetState(collectableRewards);

            if (MutableView.ClaimAllButton)
                MutableView.ClaimAllButton.SetActive(collectableRewards >= 4);
        }

        private void HandleQuestListUpdated()
        {
            if (_disableUpdate) return;
            Refresh();
        }

        private async UniTaskVoid HandleClaimAllClick()
        {
            _disableUpdate = true;

            var rewards = ListPool<DynReward>.Get();
            rewards.Clear();
            foreach (var quest in QuestList.ReadOnlyQuests)
            {
                if (quest.ReadyToCollect)
                {
                    var command = new CollectQuestRewardOperationCommand(quest);
                    _performer.Perform(command);
                    rewards.Add(command.ResultReward);
                }
            }

            Refresh();

            var reward = _rewardUtils.Join(rewards);
            await _performer.PerformAsync(new ShowReceivedRewardsCommand(reward, RewardSourceName.Quest));

            _disableUpdate = false;
        }
    }
}