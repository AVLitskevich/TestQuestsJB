using System;
using System.Collections.Generic;
using GG.Framework;
using GG.Framework.Conditions;
using JetBrains.Annotations;
using Models.ResourceSnapshots;
using Statics;

namespace Features.Quests.Model
{
    public class DynUserQuestList
    {
        public event Action OnQuestListUpdated;
        
        public IReadOnlyList<DynQuest> ReadOnlyQuests => Quests;
        
        public Id<StaticQuestList> StaticId;
        public StaticQuestList.Basic StaticQuestList;

        public int? SourceId;
        
        public int RefreshCount;
        public UtcTimestamp LastRefreshTimestamp;
        
        public ResourceSnapshotId? TempSnapshotId;
        public ResourceSnapshotId? PermanentSnapshotId;

        [CanBeNull]
        public DataProvider DataProvider;
        
        internal List<DynQuest> Quests;

        public void UpdateQuestsStatus()
        {
            foreach (var dynQuest in Quests)
            {
                dynQuest.CheckCondition();
            }
        }

        internal void TriggerQuestsUpdated()
        {
            OnQuestListUpdated?.Invoke();
        }
    }
}