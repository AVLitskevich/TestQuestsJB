using System;
using Features.Quests.Model;
using GG.Framework;
using Statics;
using UnityEngine;
using VContainer;

namespace Features.Quests.Main
{
    public class QuestsUtils
    {
        [Inject] private readonly IStatics _statics;
        [Inject] private readonly QuestsModel _questsModel;
        [Inject] private readonly ITimeService _timeService;

        public bool TryGetAvailableRewardsFromQuests(Id<StaticEvent> eventId, out int rewards)
        {
            rewards = 0;
            // ReSharper disable once ForCanBeConvertedToForeach
            for (var i = 0; i < _questsModel.UserQuests.Count; i++)
            {
                var userQuestList = _questsModel.UserQuests[i];
                if (userQuestList.SourceId != eventId)
                    continue;
                
                // ReSharper disable once ForCanBeConvertedToForeach
                for (var j = 0; j < userQuestList.ReadOnlyQuests.Count; j++)
                {
                    var dynQuest = userQuestList.ReadOnlyQuests[j];
                    if (dynQuest.ReadyToCollect && !dynQuest.IsCollected)
                        rewards++;
                }
            }

            return rewards > 0;
        }

        public bool TryGetRefreshPrice(Id<StaticQuestList> questListId, out Id<StaticPrice> priceId)
        {
            priceId = Id<StaticPrice>.Invalid;
            if (_questsModel.TryGetQuestList(questListId, out var questList) == false)
                return false;

            var priceIndexInList = questList.RefreshCount;
            var prices = questList.StaticQuestList.refreshPriceIds;
            
            if (prices == null || prices.Count == 0)
                return false;
            
            priceIndexInList = Mathf.Clamp(priceIndexInList, 0, prices.Count - 1);
            priceId = prices[priceIndexInList];
            return true;
        }

        public bool TryGetHeroChallengeTimestamps(DynQuest dynQuest, 
            out UtcTimestamp startTime, out UtcTimestamp endTime, out TimeSpan passedTime)
        {
            startTime = default;
            endTime = default;
            passedTime = TimeSpan.Zero;
            
            if (_statics.TryGetComponent<StaticQuest, StaticQuest.HeroChallenge>(dynQuest.StaticId,
                    out var heroChallenge) == false)
                return false;
            
            startTime = dynQuest.HeroChallenge.StartTimestamp;
            endTime = startTime + heroChallenge.duration;
            passedTime = _timeService.Now - startTime;
            return _timeService.Now < endTime;
        }
    }
}