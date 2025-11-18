using System;
using GG.Framework;
using GG.Framework.Conditions;
using GG.Framework.Extensions;
using GG.Framework.Rx;
using Main.Features;
using Statics;
using VContainer;

namespace Features.FeatureActivator.Main
{
    public class FeatureActivatorService : IDisposable
    {
        private struct FeatureContainer
        {
            public Id<StaticFeatureActivator> ActivatorId;
            public long MailTemplateId;
        }
        
        [Inject] private readonly IStatics _statics;
        [Inject] private readonly ICondition _condition;
        [Inject] private readonly IClientTriggers _clientTrigger;
        [Inject] private readonly FeatureControllersService _featureControllersService;
        
        private readonly CompositeDisposable _disposable = new();

        public void StartActivator(Id<StaticFeatureActivator> featureActivatorId, long mailTemplateId)
        {
            if (!_statics.TryGetComponent(featureActivatorId, out StaticFeatureActivator.Basic featureActivator))
                return;
            
            if (_featureControllersService.IsFeatureActive(featureActivator.featureType, featureActivator.featureId))
            {
                if (featureActivator.completeCondition.IsNullOrEmpty())
                    return;
                
                if (_condition.IsConditionMet(featureActivator.completeCondition))
                    _featureControllersService.CompleteFeature(featureActivator.featureType, featureActivator.featureId, mailTemplateId);
                else if (!featureActivator.completeTrigger.IsNullOrEmpty())
                    SubscribeToTrigger(featureActivatorId, mailTemplateId, CompleteFeatureOnTrigger, featureActivator.completeTrigger);
                    
                return;
            }
            
            if (_condition.IsConditionMet(featureActivator.startCondition))
                _featureControllersService.StartFeature(featureActivator.featureType, featureActivator.featureId, mailTemplateId);
            else
                SubscribeToTrigger(featureActivatorId, mailTemplateId, StartFeatureOnTrigger, featureActivator.startTrigger);
        }

        private void SubscribeToTrigger(Id<StaticFeatureActivator> featureActivatorId, long mailTemplateId, Func<FeatureContainer, ClientTriggerExecuteBehavior> callback, string trigger)
        {
            var container = new FeatureContainer
            {
                ActivatorId = featureActivatorId,
                MailTemplateId = mailTemplateId,
            };
            ContextTriggerListener<FeatureContainer>
                .Create(_clientTrigger, callback, container, trigger)
                .AddTo(_disposable);
        }

        private ClientTriggerExecuteBehavior StartFeatureOnTrigger(FeatureContainer container)
        {
            if (!_statics.TryGetComponent(container.ActivatorId, out StaticFeatureActivator.Basic featureActivator))
                return ClientTriggerExecuteBehavior.Resubscribe;
            
            if (!_condition.IsConditionMet(featureActivator.startCondition))
                return ClientTriggerExecuteBehavior.Resubscribe;
            
            _featureControllersService.StartFeature(featureActivator.featureType, featureActivator.featureId, container.MailTemplateId);
            return ClientTriggerExecuteBehavior.Complete;
        }

        private ClientTriggerExecuteBehavior CompleteFeatureOnTrigger(FeatureContainer container)
        {
            if (!_statics.TryGetComponent(container.ActivatorId, out StaticFeatureActivator.Basic featureActivator))
                return ClientTriggerExecuteBehavior.Resubscribe;
            
            if (!_condition.IsConditionMet(featureActivator.completeCondition))
                return ClientTriggerExecuteBehavior.Resubscribe;
            
            _featureControllersService.CompleteFeature(featureActivator.featureType, featureActivator.featureId, container.MailTemplateId);
            return ClientTriggerExecuteBehavior.Complete;
        }

        public void CompleteActivator(Id<StaticFeatureActivator> featureActivatorId, long mailTemplateId)
        {
            if (!_statics.TryGetComponent(featureActivatorId, out StaticFeatureActivator.Basic featureActivator))
                return;
            
            _featureControllersService.CompleteFeature(featureActivator.featureType, featureActivator.featureId, mailTemplateId);
        }

        public void Dispose()
        {
            _disposable?.Dispose();
        }
    }
}