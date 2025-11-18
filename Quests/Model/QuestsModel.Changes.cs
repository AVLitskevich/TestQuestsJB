using System.Collections.Generic;
using GG.Framework;
using GG.Framework.Conditions;
using GG.Framework.Operations;
using Models.ResourceSnapshots;
using Statics;
using UnityEngine;

namespace Features.Quests.Model
{
    public partial class QuestsModel // Changes
    {
        internal void SetupChanges(List<DynUserQuestListChange> changes)
        {
            foreach (var questListChange in changes)
            {
                if (!TryGetQuestList(questListChange.StaticQuestListId, out var questList))
                    questList = CreateQuestList(questListChange.StaticQuestListId);

                SetQuestListFromChanges(questList, questListChange);
            }
        }

        private void SetQuestListFromChanges(DynUserQuestList questList, DynUserQuestListChange questListChange)
        {
            questList.RefreshCount = questListChange.RefreshCount;
            questList.LastRefreshTimestamp = questListChange.LastRefreshTimestamp;
            questList.TempSnapshotId = questListChange.TempSnapshotId.HasValue ? new ResourceSnapshotId(questListChange.TempSnapshotId.Value) : null;
            questList.PermanentSnapshotId = questListChange.PermanentSnapshotId.HasValue ? new ResourceSnapshotId(questListChange.PermanentSnapshotId.Value) : null;
            
            questList.Quests.ForEach(x => x.Dispose());
            questList.Quests.Clear();
            
            if (!_statics.TryGetComponent(questList.StaticId, out IReadOnlyList<StaticQuestList.Quest> quests))
            {
                _logMember.Error($"[QuestsModel] Can't get quests list from static id {questList.StaticId}");
                return;
            }

            foreach (var questChange in questListChange.Quests)
            {
                if (!_statics.TryGetComponent(new Id<StaticQuest>(questChange.StaticQuestId), out StaticQuest.Basic _))
                {
                    _logMember.Error($"[QuestsModel] Received quest {questChange.StaticQuestId} without quest_base component, quest list: s{questList.StaticId}");
                    continue;
                }
                
                var refreshType = StaticQuestList.QuestItemRefreshType.ResetAll;
                // ReSharper disable once ForCanBeConvertedToForeach
                for (var i = 0; i < quests.Count; i++)
                {
                    var quest = quests[i];
                    if (quest.questId == questChange.StaticQuestId)
                        refreshType = quest.refreshType;
                }

                var dynQuest = new DynQuest
                {
                    StaticId = questChange.StaticQuestId,
                    IsCollected = questChange.Collected,
                    KeepOnRefresh = questChange.KeepOnRefresh
                };
                
                if (questChange.HeroChallengeChange != null)
                {
                    if (dynQuest.HeroChallenge == null)
                        dynQuest.HeroChallenge = new DynHeroChallenge();

                    dynQuest.HeroChallenge.StartTimestamp = questChange.HeroChallengeChange.StartTimestamp;
                    dynQuest.HeroChallenge.HeroStaticIds = questChange.Collected ? 
                        new List<int>() : questChange.HeroChallengeChange.HeroStaticIds;
                }
                
                _objectResolver.Inject(dynQuest);
                dynQuest.Initialize(questList, refreshType);
                questList.Quests.Add(dynQuest);
            }
            
            questList.TriggerQuestsUpdated();
        }
    }
}