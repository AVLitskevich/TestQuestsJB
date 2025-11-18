using Features.Quests.Model;

namespace Features.Quests.Main
{
    public struct QuestItemSimpleInitData : IQuestItemInitData
    {
        public DynQuest DynQuest { get; }
        
        public QuestItemSimpleInitData(DynQuest dynQuest)
        {
            DynQuest = dynQuest;
        }
    }
    
    public class QuestItemSimpleViewController : QuestItemBaseViewController<QuestItemSimpleInitData> { }
}