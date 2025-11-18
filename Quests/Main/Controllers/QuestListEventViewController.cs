using Features.Quests.Model;
using GG.Framework.Factory;
using GG.Framework.Views;
using Models.Events;
using VContainer;

namespace Features.Quests.Main
{
    public struct QuestListEventInitData : IQuestListInitData
    {
        public DynUserQuestList UserQuestList { get; }
        public EventModel EventModel { get; }

        public QuestListEventInitData(DynUserQuestList userQuestList, EventModel eventModel)
        {
            UserQuestList = userQuestList;
            EventModel = eventModel;
        }
    }

    public class QuestListEventCommonViewController : QuestListEventViewController<QuestItemEventViewController> { }

    public class QuestListEventViewController<T> : QuestListBaseViewController<QuestListEventInitData> where T : QuestItemEventViewController
    {
        [Inject] private readonly IViewControllerFactory _viewControllerFactory;

        private EventModel _eventModel;
        
        protected override bool HandleInit(QuestListEventInitData initData)
        {
            _eventModel = initData.EventModel;
            return base.HandleInit(initData);
        }

        protected override IQuestItemViewController InitController(QuestItemView view, DynQuest dynQuest)
        {
            var controller = _viewControllerFactory.Create<T>();
            controller.Init(view, new QuestItemEventInitData(dynQuest, _eventModel));
            return controller;
        }
    }
}