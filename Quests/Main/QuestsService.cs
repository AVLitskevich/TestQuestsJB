using System;
using System.Collections.Generic;
using Features.Quests.Model;
using Features.Quests.Model.Commands;
using GG.Framework;
using GG.Framework.Operations;
using Statics;
using VContainer;
using VContainer.Unity;
using LifetimeScope = GG.Framework.LifetimeScope;

namespace Features.Quests.Main
{
    public class QuestsService : IInitializable, IDisposable, Timer.ITickable, Timer.ICompletable, IUserDataInitializer
    {
        private const float OneSecondTimer = 60f;
        private const float OneMinuteTimer = 60f;

        [Inject] private readonly IStatics _statics;
        [Inject] private readonly IPerformer _performer;
        [Inject] private readonly QuestsModel _questsModel;
        [Inject] private readonly ITimeService _timeService;
        [Inject] private readonly LifetimeScope _lifetimeScope;

        private Timer _timer;
        
        void IInitializable.Initialize()
        {
            _timer = _lifetimeScope.CreateTimer(this)
                .SetRepeatable(true)
                .SetTickInterval(OneSecondTimer)
                .Start(OneMinuteTimer);
        }

        void IUserDataInitializer.Initialize()
        {
            // ReSharper disable once ForCanBeConvertedToForeach
            for (var i = 0; i < _questsModel.UserQuests.Count; i++)
            {
                var questList = _questsModel.UserQuests[i];
                // ReSharper disable once ForCanBeConvertedToForeach
                for (var j = 0; j < questList.ReadOnlyQuests.Count; j++)
                {
                    var dynQuest = questList.ReadOnlyQuests[j];
                    dynQuest.CheckResourceAmount();
                }
            }
        }

        public void Dispose()
        {
            _timer?.Dispose();
        }

        public void HandleTick(TimeSpan timeLeft)
        {
            if (_questsModel.UserQuests.Count == 0)
                return;

            var currentTime = _timeService.Now;
            // ReSharper disable once ForCanBeConvertedToForeach
            for (var i = 0; i < _questsModel.UserQuests.Count; i++)
            {
                var questList = _questsModel.UserQuests[i];
                if (questList.StaticQuestList.refreshType == StaticQuestList.QuestListRefreshType.Time)
                {
                    var passedTime = currentTime - questList.LastRefreshTimestamp;
                    if (passedTime.TotalSeconds >= questList.StaticQuestList.refreshPeriodInSeconds)
                        _performer.Perform(new RefreshQuestListOperationCommand(questList));
                }
                else if (questList.StaticQuestList.refreshType == StaticQuestList.QuestListRefreshType.Empty)
                {
                    var passedTime = currentTime - questList.LastRefreshTimestamp;
                    if (passedTime.TotalSeconds < questList.StaticQuestList.refreshPeriodInSeconds)
                        continue;
                    
                    bool hasNotCollectedQuests = false;
                    // ReSharper disable once ForCanBeConvertedToForeach
                    for (var j = 0; j < questList.ReadOnlyQuests.Count; j++)
                    {
                        var dynQuest = questList.ReadOnlyQuests[j];
                        if (!dynQuest.IsCollected)
                            hasNotCollectedQuests = true;
                    }
                    
                    if (hasNotCollectedQuests)
                        continue;
                    
                    if (!_statics.TryGetComponent(questList.StaticId, out IReadOnlyList<StaticQuestList.Quest> quests))
                        continue;
                    
                    // Don't refresh if all quests were given to user
                    if (quests.Count <= questList.ReadOnlyQuests.Count)
                        continue;
                    
                    _performer.Perform(new RefreshQuestListOperationCommand(questList));
                }
            }
        }

        public void HandleComplete()
        {
            // ReSharper disable once ForCanBeConvertedToForeach
            for (var i = 0; i < _questsModel.UserQuests.Count; i++)
            {
                _questsModel.UserQuests[i].UpdateQuestsStatus();
            }
        }
    }
}