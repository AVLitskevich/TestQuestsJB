using System;
using System.Collections.Generic;
using Features.Quests.Model;
using Features.Quests.Model.Commands;
using GG.Framework;
using GG.Framework.Rx;
using Main.Features;
using Main.Widgets;
using Models.Events;
using Statics;
using VContainer;

namespace Features.Quests.Main.Events
{
    public class QuestsFeatureController : IFeatureController
    {
        public FeatureType FeatureType => FeatureType.Quest;

        [Inject] private readonly IStatics _statics;
        [Inject] private readonly IPerformer _performer;
        [Inject] private readonly ILogMember _logMember;
        [Inject] private readonly QuestsModel _questsModel;
        [Inject] private readonly EventsModel _eventsModel;
        [Inject] private readonly ITimeService _timeService;

        public void Start(int featureId, long mailTemplateId)
        {
            var questListId = new Id<StaticQuestList>(featureId); 
            if (!_statics.TryGetComponent(questListId, out StaticQuestList.Basic _))
            {
                _logMember.Error($"[QuestsEventFeatureController] Invalid event quest feature id {featureId} - no static questList_base component");
                return;
            }
            
            if (!_statics.TryGetComponent(questListId, out IReadOnlyList<StaticQuestList.Quest> _))
            {
                _logMember.Error($"[QuestsEventFeatureController] Invalid event quest feature id {featureId} - no static questList_quests component");
                return;
            }

            bool isNewQuest = false;
            if (!TryGetExistingQuestListOnStart(featureId, mailTemplateId, out var questList))
            {
                questList = _questsModel.CreateQuestList(questListId);
                isNewQuest = true;
            }

            if (!isNewQuest)
            {
                if (questList.StaticQuestList.refreshType != StaticQuestList.QuestListRefreshType.Time)
                    return;

                if ((_timeService.Now - questList.LastRefreshTimestamp).TotalSeconds < questList.StaticQuestList.refreshPeriodInSeconds)
                    return;
            }

            _performer.Perform(new RefreshQuestListOperationCommand(questList, true, mailTemplateId));
        }

        public void Update(int featureId, long mailTemplateId) => Start(featureId, mailTemplateId);

        public void Complete(int featureId, long mailTemplateId)
        {
            if (!_questsModel.TryGetQuestList(featureId, out var questList))
                return;
            
            if (!questList.StaticQuestList.saveProgressInNewStart)
                _performer.Perform(new CompleteQuestListOperationCommand(questList));
        }

        public bool IsFeatureActive(int featureId)
        {
            return _questsModel.TryGetQuestList(featureId, out _);
        }

        public bool IsFeatureCanContinue(int featureId)
        {
            return _questsModel.TryGetQuestList(featureId, out _);
        }

        public RedDotState GetRedDotState(int featureId)
        {
            if (!_questsModel.TryGetQuestList(featureId, out var questList))
                return default;

            var rewards = 0;
            // ReSharper disable once ForCanBeConvertedToForeach
            for (var i = 0; i < questList.ReadOnlyQuests.Count; i++)
            {
                var dynQuest = questList.ReadOnlyQuests[i];
                if (!dynQuest.IsCollected && dynQuest.ReadyToCollect)
                    rewards++;
            }

            return RedDotState.Create(rewards);
        }

        public IDisposable SubscribeFeatureStateChange(int featureId, Action callback)
        {
            if (!_questsModel.TryGetQuestList(featureId, out var questList))
                return Unsubscriber.Empty;

            questList.OnQuestListUpdated += callback;
            return new Unsubscriber(() =>
            {
                questList.OnQuestListUpdated -= callback;
            });
        }

        private bool TryGetExistingQuestListOnStart(int featureId, long mailTemplateId, out DynUserQuestList questList)
        {
            if (!_questsModel.TryGetQuestList(featureId, out questList))
                return false;

            if (!questList.StaticQuestList.saveProgressInNewStart)
            {
                Complete(featureId, mailTemplateId);
                return false;
            }

            return true;
        }
    }
}