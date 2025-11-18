using System.Collections.Generic;
using GG.Framework;
using GG.Framework.Conditions;
using Models.Events;
using Statics;
using VContainer;

namespace Features.Quests.Model.Events
{
    public class EventsQuestListSourceMapper : IQuestListSourceMapper
    {
        [Inject] private readonly IStatics _statics;
        [Inject] private readonly EventsModel _eventsModel;
        
        public bool TryGetQuestListSource(Id<StaticQuestList> questListId, out int sourceId, out DataProvider dataProvider)
        {
            sourceId = 0;
            dataProvider = null;

            if (!TryFindEventIdForQuestList(questListId, out var eventId))
                return false;

            var eventModel = _eventsModel.GetOrCreateEvent(eventId);
            sourceId = eventId;
            dataProvider = new DataProvider(eventModel);
            return true;
        }
        
        private bool TryFindEventIdForQuestList(Id<StaticQuestList> questListId, out Id<StaticEvent> eventId)
        {
            foreach (var staticEventId in _statics.GetIds<StaticEvent, IReadOnlyList<StaticEvent.Feature>>())
            {
                if (!_statics.TryGetComponent(staticEventId, out IReadOnlyList<StaticEvent.Feature> features))
                    continue;

                // ReSharper disable once ForCanBeConvertedToForeach
                for (var i = 0; i < features.Count; i++)
                {
                    var feature = features[i];
                    if (feature.featureId == questListId && feature.featureType == FeatureType.Quest)
                    {
                        eventId = staticEventId;
                        return true;
                    }

                    if (TryGetFeatureActivatorForQuest(questListId, feature))
                    {
                        eventId = staticEventId;
                        return true;
                    }
                }
            }

            eventId = default;
            return false;
        }

        private bool TryGetFeatureActivatorForQuest(Id<StaticQuestList> questListId, StaticEvent.Feature feature)
        {
            if (feature.featureType != FeatureType.FeatureActivator)
                return false;

            if (!_statics.TryGetComponent(new Id<StaticFeatureActivator>(feature.featureId), out StaticFeatureActivator.Basic featureActivator))
                return false;
            
            return featureActivator.featureId == questListId && featureActivator.featureType == FeatureType.Quest;
        }
    }
}