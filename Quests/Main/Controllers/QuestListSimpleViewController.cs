using Features.Quests.Model;
using GG.Framework.Factory;
using VContainer;

namespace Features.Quests.Main
{
    public struct QuestListSimpleInitData : IQuestListInitData
    {
        public DynUserQuestList UserQuestList { get; }

        public QuestListSimpleInitData(DynUserQuestList userQuestList)
        {
            UserQuestList = userQuestList;
        }
    }
    
    public class QuestListSimpleViewController : QuestListBaseViewController<QuestListSimpleInitData>
    {
        [Inject] private readonly ISingleFactory<QuestItemSimpleViewController> _itemControllerFactory;
        
        protected override IQuestItemViewController InitController(QuestItemView view, DynQuest dynQuest)
        {
            var controller = _itemControllerFactory.Create();
            controller.Init(view, new QuestItemSimpleInitData(dynQuest));
            return controller;
        }
    }
}