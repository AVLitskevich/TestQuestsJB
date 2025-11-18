using System;
using System.Collections.Generic;
using Features.Quests.Model;
using Features.Quests.Model.Commands;
using GG.Framework;
using GG.Framework.Conditions;
using GG.Framework.Factory;
using GG.Framework.Views;
using GG.Framework.Windows;
using Main.Extensions;
using Main.Utils;
using Main.Views;
using Main.Widgets;
using Main.Windows.ObtainMore;
using Models.Commands;
using Models.ResourceSnapshots;
using Statics;
using VContainer;

namespace Features.Quests.Main
{
    public interface IQuestItemInitData
    {
        public DynQuest DynQuest { get; }
    }

    public interface IQuestItemViewController : IDisposable, IAbstractViewController
    {
        public bool IsCollected { get; }
        public bool CanCollect { get; }
        public int Rarity { get; }
        public int Order { get; }
    }

    public abstract class QuestItemBaseViewController<T> : ExternalViewController<QuestItemView, T>, IQuestItemViewController
        where T : struct, IQuestItemInitData
    {
        public bool IsCollected => DynQuest.IsCollected;
        public bool CanCollect => DynQuest.ReadyToCollect;
        public int Rarity => DynQuest.StaticQuest.rarityId;
        public int Order => DynQuest.StaticQuest.order;
        
        protected virtual bool CanShowButtons => true;

        [Inject] private readonly IStatics _statics;
        [Inject] private readonly IPerformer _performer;
        [Inject] private readonly ILogMember _logMember;
        [Inject] private readonly ICondition _condition;
        [Inject] private readonly Announcement _announcement;
        [Inject] private readonly ILocalization _localization;
        [Inject] private readonly IWindowHandler _windowHandler;
        [Inject] private readonly MoveToCommandUtils _moveToCommandUtils;
        [Inject] private readonly ResourceSnapshotModel _resourceSnapshotModel;
        [Inject] private readonly ISingleFactory<UiIconViewController> _uiIconViewControllerFactory;
        [Inject] private readonly ISingleFactory<UiRarityViewController> _uiRarityViewControllerFactory;
        [Inject] private readonly ISingleFactory<RewardListViewController> _rewardListViewControllerFactory;

        private bool _canGetGoDestination;
        protected DynQuest DynQuest;
        
        protected override bool HandleInit(T initData)
        {
            DynQuest = initData.DynQuest;
            InitView();
            
            Disposables.Add(MutableView.CollectButton.Subscribe(Collect));
            
            if (MutableView.GoButton != null)
            {
                _canGetGoDestination = CanGetGoDestination();
                if (_canGetGoDestination)
                {
                    MutableView.GoButton.SetActive(true);
                    Disposables.Add(MutableView.GoButton.Subscribe(OnGoPressed));
                }
                else
                {
                    MutableView.GoButton.SetActive(false);
                }
            }

            DynQuest.OnQuestUpdated += Refresh;
            return base.HandleInit(initData);
        }

        protected override void HandleDestroy()
        {
            DynQuest.OnQuestUpdated -= Refresh;
            DynQuest = null;
            base.HandleDestroy();
        }

        private void InitView()
        {
            var quest = DynQuest.StaticQuest;
            if (MutableView.NameText != null)
            {
                MutableView.NameText.text = GetKeyWithParameters(
                    quest.nameKey,
                    quest.nameParameters);
            }

            if (MutableView.DescriptionText != null)
            {
                MutableView.DescriptionText.text = GetKeyWithParameters(
                    quest.descriptionKey,
                    quest.descriptionParameters);
            }

            if (MutableView.Icon != null)
            {
                if (string.IsNullOrWhiteSpace(quest.iconName))
                {
                    _logMember.Error($"[QuestItemView] has icon view, but quest {DynQuest.StaticId} doesn't have icon name");
                }
                else
                {
                    _uiIconViewControllerFactory.Create()
                        .Init(MutableView.Icon, new UiIconViewController.Image(quest.iconName),
                            Disposables);
                }
            }

            if (MutableView.RarityView != null)
            {
                _uiRarityViewControllerFactory.Create()
                    .Init(MutableView.RarityView, new UiRarityViewController.InitData(quest.rarityId),
                        Disposables);
            }

            if (MutableView.RewardListView != null)
            {
                _rewardListViewControllerFactory.Create()
                    .Init(MutableView.RewardListView, new RewardListViewController.InitData(quest.rewardListId),
                        Disposables);
            }
            
            InitProgressView();
        }

        private void InitProgressView()
        {
            if (MutableView.ProgressText == null && MutableView.ProgressSlider == null)
            {
                if (MutableView.ProgressPanel != null)
                    MutableView.ProgressPanel.SetActive(false);

                return;
            }

            if (!TryGetCurrentProgress(out var currentProgress, out var targetProgress))
            {
                if (MutableView.ProgressPanel != null)
                    MutableView.ProgressPanel.SetActive(false);

                return;
            }
            
            if (MutableView.ProgressPanel != null)
                MutableView.ProgressPanel.SetActive(true);

            if (MutableView.ProgressSlider != null && targetProgress > 0)
            {
                var progressValue = currentProgress * 1f / targetProgress;
                MutableView.ProgressSlider.value = progressValue;
            }

            if (MutableView.ProgressText != null && targetProgress > 0)
                MutableView.ProgressText.text = $"{currentProgress.ToStringNumber()}/{targetProgress.ToStringNumber()}";

            //TODO костыль под релиз.
            if (DynQuest.StaticQuest.completionCondition == "true")
                MutableView.ProgressText.text = "";
        }

        protected override void HandleRefresh()
        {
            base.HandleRefresh();
            
            var canShowButtons = CanShowButtons;
            MutableView.CollectButton.SetActive(CanCollect && !IsCollected && canShowButtons);
            
            if (MutableView.GoButton != null)
                MutableView.GoButton.SetActive(!CanCollect && !IsCollected && canShowButtons && _canGetGoDestination);
            
            if (MutableView.CollectedView != null)
                MutableView.CollectedView.SetActive(IsCollected && canShowButtons);
        }

        private string GetKeyWithParameters(string key, IReadOnlyList<string> parameters)
        {
            if (parameters == null || parameters.Count == 0)
                return _localization.GetText(key);
            
            if (parameters.Count == 1)
                return _localization.GetText(key, ("value", GetParameterValue(parameters[0])));
            
            if (parameters.Count == 2)
                return _localization.GetText(key,
                    ("value1", GetParameterValue(parameters[0])),
                    ("value2", GetParameterValue(parameters[1])));
            
            if (parameters.Count == 3)
                return _localization.GetText(key,
                    ("value1", GetParameterValue(parameters[0])),
                    ("value2", GetParameterValue(parameters[1])),
                    ("value3", GetParameterValue(parameters[2])));
            
            return _localization.GetText(key,
                ("value1", GetParameterValue(parameters[0])),
                ("value2", GetParameterValue(parameters[1])),
                ("value3", GetParameterValue(parameters[2])),
                ("value4", GetParameterValue(parameters[3])));
        }

        private string GetParameterValue(string parameter)
        {
            if (long.TryParse(parameter, out var longValue))
                return longValue.ToStringShortNumber();

            return _localization.GetText(parameter);
        }

        private void Collect()
        {
            Refresh();
            if (IsCollected || !CanCollect)
            {
                MutableView.CollectButton.SetActive(false);
                return;
            }
            
            try
            {
                var command = new CollectQuestRewardOperationCommand(DynQuest);
                _performer.Perform(command);
                _performer.PerformAsync(new ShowReceivedRewardsCommand(command.ResultReward, RewardSourceName.Quest));
            }
            catch (Exception e)
            {
                _logMember.Error($"[QuestItemView] Error while collecting mini quest reward for quest {DynQuest.StaticId}: {e}");
            }
        }

        protected virtual bool CanGetGoDestination()
        {
            if (_statics.TryGetComponent(DynQuest.StaticQuest.moveToActionId, out StaticMoveToAction.Base moveToAction))
            {
                if (_moveToCommandUtils.TryGetMoveCommand(moveToAction.destination, moveToAction.destinationIds, out _))
                    return true;
            }
            
            if (DynQuest.TargetResource == null)
                return false;
            
            return DynQuest.TargetResource.Static.token == null
                   || _moveToCommandUtils.TryGetMoveCommandForToken(DynQuest.TargetResource.StaticId, out _);
        }

        protected virtual void OnGoPressed()
        {
            if (_statics.TryGetComponent(DynQuest.StaticQuest.moveToActionId, out StaticMoveToAction.Base moveToAction))
            {
                if (_moveToCommandUtils.TryGetMoveCommand(moveToAction.destination, moveToAction.destinationIds, out var moveCommand))
                {
                    _performer.PerformAsync(moveCommand);
                    return;
                }
            }
            
            if (DynQuest.TargetResource == null)
            {
                _announcement.Show(_statics.GetConfig<ConfigToast>().NotAvailable);
                return;
            }
            
            if (DynQuest.TargetResource.Static.token != null)
            {
                if (_moveToCommandUtils.TryGetMoveCommandForToken(DynQuest.TargetResource.StaticId, out var moveCommand))
                    _performer.PerformAsync(moveCommand);
                else
                    _announcement.Show(_statics.GetConfig<ConfigToast>().NotAvailable);
            }
            else
            {
                _windowHandler.Open(new ObtainMoreWindow(DynQuest.TargetResource.StaticId));
            }
        }

        private bool TryGetCurrentProgress(out long currentProgress, out long targetProgress)
        {
            currentProgress = 0;
            targetProgress = 0;

            if (!string.IsNullOrWhiteSpace(DynQuest.StaticQuest.completionCondition))
            {
                var conditionData = _condition.GetConditionData(DynQuest.StaticQuest.completionCondition);
                conditionData.GetProgress(DynQuest.QuestList.DataProvider, out currentProgress, out targetProgress);
                return true;
            }

            if (DynQuest.TargetResource != null && DynQuest.StaticQuest.targetResourceGoal != 0)
            {
                GetProgressFromTargetResource(out currentProgress, out targetProgress);
                return true;
            }

            return false;
        }

        private void GetProgressFromTargetResource(out long currentProgress, out long targetProgress)
        {
            targetProgress = DynQuest.StaticQuest.targetResourceGoal;
            currentProgress = DynQuest.TargetResource.Amount;
            if (DynQuest.StaticQuest.targetResourceFromSnapshot)
            {
                var snapshotId = DynQuest.RefreshType != StaticQuestList.QuestItemRefreshType.None && DynQuest.QuestList.TempSnapshotId.HasValue
                    ? DynQuest.QuestList.TempSnapshotId
                    : DynQuest.QuestList.PermanentSnapshotId;
                
                if (snapshotId.HasValue)
                    currentProgress = DynQuest.TargetResource.Amount - _resourceSnapshotModel.GetFixedResourceAmount(snapshotId.Value, DynQuest.StaticQuest.targetResourceId);
            }
        }
    }
}