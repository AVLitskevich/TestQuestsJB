using Features.Quests.Model;
using GG.Framework.Factory;
using VContainer;

namespace Features.Quests.Main
{
    public class QuestListTooltipViewController : QuestListBaseViewController<QuestListSimpleInitData>
    {
        [Inject] private readonly ISingleFactory<QuestItemTooltipViewController> _itemControllerFactory;
        
        protected override IQuestItemViewController InitController(QuestItemView view, DynQuest dynQuest)
        {
            var controller = _itemControllerFactory.Create();
            controller.Init(view, new QuestItemSimpleInitData(dynQuest));
            return controller;
        }
    }
}