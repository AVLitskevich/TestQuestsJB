using System.Collections.Generic;
using Features.Quests.Model;

namespace Features.Quests.Main
{
    public class QuestComparer : IComparer<DynQuest>
    {
        private enum QuestStatePriority
        {
            Done = 0,
            Timer = 1,
            Go = 2,
            Claim = 3
        }
        
        public static QuestComparer Instance { get; } = new ();
        
        public int Compare(DynQuest x, DynQuest y)
        {
            if (ReferenceEquals(x, y)) return 0;
            if (y is null) return 1;
            if (x is null) return -1;

            var xState = GetStatePriority(x);
            var yState = GetStatePriority(y);

            // Сначала сортировка по приоритету состояния
            var stateComparison = yState.CompareTo(xState);
            if (stateComparison != 0)
                return stateComparison;

            // Затем — по убыванию редкости (чем выше, тем раньше)
            var rarityComparison = y.StaticQuest.rarityId.CompareTo(x.StaticQuest.rarityId);
            if (rarityComparison != 0)
                return rarityComparison;

            // В конце — по порядку, если есть одинаковая редкость
            return x.StaticQuest.order.CompareTo(y.StaticQuest.order);
        }
        
        private QuestStatePriority GetStatePriority(DynQuest quest)
        {
            if (quest.ReadyToCollect && quest.IsCollected == false)
                return QuestStatePriority.Claim;
            
            if (quest.ReadyToCollect == false && quest.IsCollected == false && quest.KeepOnRefresh == false)
                return QuestStatePriority.Go;
            
            if (quest.KeepOnRefresh)
                return QuestStatePriority.Timer;
            
            return QuestStatePriority.Done;
        }
    }
}