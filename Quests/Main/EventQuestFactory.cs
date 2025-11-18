using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Features.Events.HeroChallenge.Main;
using Features.Quests.Model;
using GG.Framework.Views;
using Main.Features;
using Main.Services.Events;
using Models.Events;
using Statics;
using VContainer;

namespace Features.Quests.Main
{
    public class EventQuestFactory : IEventFeatureFactory
    {
        [Inject] private readonly EventsModel _eventsModel;
        [Inject] private readonly QuestsModel _questsModel;
        [Inject] private readonly IViewControllerFactory _factory;
        
        public FeatureType FeatureType => FeatureType.Quest;
        public UniTask<IAbstractViewController> CreateAndInitController(EventFeatureControllerData data, 
            CancellationToken ct)
        {
            var eventModel = _eventsModel.GetEvent(data.EventId);
            if (_questsModel.TryGetQuestList(data.FeatureId, out var questList) == false)
                throw new Exception($"DynUserQuestList not found for FeatureId: {data.FeatureId}");
            
            switch (data.MutableView)
            {
                case HeroChallengeQuestListView heroChallengeView:
                {
                    var controller = _factory.Create<HeroChallengeEventQuestListViewController>();
                    controller.Init(heroChallengeView, new QuestListEventInitData(questList, eventModel));
                    return UniTask.FromResult<IAbstractViewController>(controller);
                }
                case QuestListView view:
                {
                    var controller = _factory.Create<QuestListEventCommonViewController>();
                    controller.Init(view, new QuestListEventInitData(questList, eventModel));
                    return UniTask.FromResult<IAbstractViewController>(controller);
                }

                default:
                    throw new Exception($"Unsupported view type: {data.MutableView?.GetType().Name}");
            }
        }
    }
}