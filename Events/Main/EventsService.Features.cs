using System.Collections.Generic;
using Features.FeatureActivator.Main;
using GG.Framework;
using Main.Features;
using Models.Events;
using Statics;
using VContainer;

namespace Main.Services
{
    public partial class EventsService
    {
        [Inject] private readonly FeatureActivatorService _featureActivatorService;
        [Inject] private readonly FeatureControllersService _featureControllersService;
        
        private void UpdateFeatures()
        {
            foreach (var eventId in _eventIds)
            {
                if (!_eventsModel.Events.TryGetValue(eventId, out var eventModel))
                    continue;

                if (!eventModel.StartTimestamp.HasValue || !eventModel.EndTimestamp.HasValue)
                    continue;
                
                if (eventModel.StartTimestamp > _timeService.Now)
                    continue;
                
                if (eventModel.EndTimestamp <= _timeService.Now)
                    continue;
                
                StartFeatures(eventId, eventModel.MailTemplateId);
            }
        }

        private void InitializeFeatureActivator()
        {
            foreach (var eventModel in _eventsModel.Events.Values)
            {
                if (eventModel.Status != EventStatus.Started)
                    continue;
                
                if (!_statics.TryGetComponent(eventModel.StaticId, out IReadOnlyList<StaticEvent.Feature> features))
                    continue;

                // ReSharper disable once ForCanBeConvertedToForeach
                for (var i = 0; i < features.Count; i++)
                {
                    var feature = features[i];
                    if (feature.featureType != FeatureType.FeatureActivator)
                        continue;
                    
                    _featureActivatorService.StartActivator(feature.featureId, eventModel.MailTemplateId);
                }
            }
        }
        
        private void StartFeatures(Id<StaticEvent> eventId, long mailTemplateId)
        {
            if (!_statics.TryGetComponent(eventId, out IReadOnlyList<StaticEvent.Feature> eventFeatures)) return;
            
            foreach (var eventFeature in eventFeatures)
            {
                if (eventFeature.featureType == FeatureType.FeatureActivator)
                {
                    _featureActivatorService.StartActivator(eventFeature.featureId, mailTemplateId);
                    continue;
                }
                
                _featureControllersService.StartFeature(eventFeature.featureType, eventFeature.featureId,
                    mailTemplateId);
            }
        }
        
        private void CompleteFeatures(Id<StaticEvent> eventId, long mailTemplateId)
        {
            if (!_statics.TryGetComponent(eventId, out IReadOnlyList<StaticEvent.Feature> eventFeatures)) return;
            
            foreach (var eventFeature in eventFeatures) 
            {
                if (eventFeature.featureType == FeatureType.FeatureActivator)
                {
                    _featureActivatorService.CompleteActivator(eventFeature.featureId, mailTemplateId);
                    continue;
                }
                
                _featureControllersService.CompleteFeature(eventFeature.featureType, eventFeature.featureId,
                    mailTemplateId);
            }
        }
    }
}