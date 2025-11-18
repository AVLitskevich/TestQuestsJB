using System;
using GG.Framework;
using GG.Framework.Conditions;
using Models;
using Models.ResourceSnapshots;
using Statics;
using VContainer;

namespace Features.Quests.Model
{
    public class DynQuest : IDisposable
    {
        public event Action OnQuestUpdated;
        
        public Id<StaticQuest> StaticId;
        public bool IsCollected;
        public bool KeepOnRefresh;
        
        public bool ReadyToCollect => _canCollectFromCondition && _canCollectFromResource || CanCollectCustom;
        public bool CanCollectCustom;

        private bool _canCollectFromCondition;
        private bool _canCollectFromResource;

        public DynHeroChallenge HeroChallenge;

        public StaticQuest.Basic StaticQuest { get; private set; }
        public DynResource TargetResource { get; private set; }
        public DynUserQuestList QuestList { get; private set; }
        public StaticQuestList.QuestItemRefreshType RefreshType { get; private set; }

        [Inject] private readonly IStatics _statics;
        [Inject] private readonly ILogMember _logMember;
        [Inject] private readonly ICondition _condition;
        [Inject] private readonly ITimeService _timeService;
        [Inject] private readonly UserEntitiesModel _userEntitiesModel;
        [Inject] private readonly ResourceSnapshotModel _resourceSnapshotModel;

        private DataProvider _dataProvider;
        private object[] _datas;
        
        internal void Initialize(DynUserQuestList questList, StaticQuestList.QuestItemRefreshType refreshType)
        {
            QuestList = questList;
            RefreshType = refreshType;
            
            if (!_statics.TryGetComponent(StaticId, out StaticQuest.Basic staticQuest))
            {
                _logMember.Error($"[DynQuest] Can't get quest_base component for quest id {StaticId}");
                return;
            }

            StaticQuest = staticQuest;
            SetupResource();

            if (string.IsNullOrEmpty(StaticQuest.completionCondition))
            {
                _canCollectFromCondition = true;
            }
            else
            {
                int baseLength = questList.DataProvider?.Data?.Length ?? 0;
                _datas = new object[baseLength + 2];
                for (int i = 0; i < baseLength; i++)
                {
                    _datas[i] = questList.DataProvider!.Data![i];
                }
                
                _datas[^2] = this;
                _datas[^1] = _timeService.Now;
                _dataProvider ??= new DataProvider(_datas);
                _canCollectFromCondition = _condition.IsConditionMet(staticQuest.completionCondition, _dataProvider);
            }
            
            _canCollectFromResource = TargetResource == null;
            CanCollectCustom = false;
        }

        private void SetupResource()
        {
            TargetResource = null;
            if (!_statics.TryGetComponent(StaticQuest.targetResourceId, out StaticEntity.Resource _))
                return;

            TargetResource = _userEntitiesModel.GetOrCreateResourceFromMainInventory(StaticQuest.targetResourceId);
            if (TargetResource != null && !IsCollected)
            {
                TargetResource.OnAmountChanged += OnResourceAmountChanged;
            }
        }

        public void Dispose()
        {
            if (TargetResource != null)
                TargetResource.OnAmountChanged -= OnResourceAmountChanged;
        }

        public void CheckResourceAmount()
        {
            if (TargetResource != null && !IsCollected)
                UpdateResourceCollectState(TargetResource.Amount);
        }

        public void CheckCondition()
        {
            if (!IsCollected)
                SetReadyToCollectState(canCollectFromCondition: IsConditionMet(_timeService.Now));
        }

        internal bool IsConditionMet(UtcTimestamp timestamp)
        {
            if (string.IsNullOrWhiteSpace(StaticQuest.completionCondition))
                return true;
            
            _datas[^1] = timestamp;
            return _condition.IsConditionMet(StaticQuest.completionCondition, _dataProvider);
        }

        internal void TriggerQuestUpdated()
        {
            OnQuestUpdated?.Invoke();
        }

        private void OnResourceAmountChanged(DynResource resource, long oldAmount, long newAmount)
        {
            if (!IsCollected)
                UpdateResourceCollectState(newAmount);
        }

        private void UpdateResourceCollectState(long newAmount)
        {
            var currentAmount = newAmount;
            if (StaticQuest.targetResourceFromSnapshot)
            {
                var snapshotId = RefreshType != StaticQuestList.QuestItemRefreshType.None && QuestList.TempSnapshotId.HasValue
                    ? QuestList.TempSnapshotId
                    : QuestList.PermanentSnapshotId;
                
                if (snapshotId.HasValue)
                    currentAmount = newAmount - _resourceSnapshotModel.GetFixedResourceAmount(snapshotId.Value, StaticQuest.targetResourceId);
            }

            SetReadyToCollectState(canCollectFromResource: currentAmount >= StaticQuest.targetResourceGoal);
        }

        private void SetReadyToCollectState(bool? canCollectFromCondition = null, bool? canCollectFromResource = null)
        {
            var wasReady = ReadyToCollect;
            if (canCollectFromCondition.HasValue)
                _canCollectFromCondition = canCollectFromCondition.Value;
            
            if (canCollectFromResource.HasValue)
                _canCollectFromResource = canCollectFromResource.Value;
            
            if (wasReady != ReadyToCollect)
                TriggerQuestUpdated();
        }
    }
}