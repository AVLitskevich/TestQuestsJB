using Features.Quests.Model;
using Models.Events;

namespace Features.Quests.Main
{
    public struct QuestItemEventInitData : IQuestItemInitData
    {
        public DynQuest DynQuest { get; }
        public EventModel EventModel { get; }

        public QuestItemEventInitData(DynQuest dynQuest, EventModel eventModel)
        {
            DynQuest = dynQuest;
            EventModel = eventModel;
        }
    }
    
    public class QuestItemEventViewController : QuestItemBaseViewController<QuestItemEventInitData>
    {
        protected override bool CanShowButtons => _eventModel.Status == EventStatus.Started;

        private EventModel _eventModel;

        protected override bool HandleInit(QuestItemEventInitData initData)
        {
            _eventModel = initData.EventModel;
            return base.HandleInit(initData);
        }
    }
}