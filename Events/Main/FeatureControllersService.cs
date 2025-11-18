using System;
using System.Collections.Generic;
using System.Linq;
using GG.Framework;
using GG.Framework.Rx;
using Main.Widgets;
using Statics;
using VContainer;

namespace Main.Features
{
    public sealed class FeatureControllersService
    {
        [Inject] private readonly IStatics _statics;
        
        private readonly Dictionary<FeatureType, IFeatureController> _featureControllers;
        
        public FeatureControllersService(IReadOnlyList<IFeatureController> eventFeatures) => 
            _featureControllers = eventFeatures.ToDictionary(x => x.FeatureType, x => x);

        public void StartFeature(FeatureType featureType, int featureId, long mailTemplateId)
        {
            if (_featureControllers.TryGetValue(featureType, out var controller) && !controller.IsFeatureActive(featureId))
                controller.Start(featureId, mailTemplateId);
        }

        public bool IsFeatureActive(FeatureType featureType, int featureId)
        {
            if (featureType == FeatureType.FeatureActivator)
            {
                if (!_statics.TryGetComponent(new Id<StaticFeatureActivator>(featureId), out StaticFeatureActivator.Basic featureActivator))
                    return false;
                
                featureId = featureActivator.featureId;
                featureType = featureActivator.featureType;
            }
            
            return _featureControllers.TryGetValue(featureType, out var controller) && controller.IsFeatureActive(featureId);
        }
        
        public void UpdateFeature(FeatureType featureType, int featureId, long mailTemplateId)
        {
            if (_featureControllers.TryGetValue(featureType, out var controller))
                controller.Update(featureId, mailTemplateId);
        }

        public void CompleteFeature(FeatureType featureType, int featureId, long mailTemplateId)
        {            
            if (_featureControllers.TryGetValue(featureType, out var controller))
                controller.Complete(featureId, mailTemplateId);
        }
        
        public RedDotState GetRedDotState(FeatureType featureType, int featureId)
        {
            if (featureType == FeatureType.FeatureActivator)
            {
                if (!_statics.TryGetComponent(new Id<StaticFeatureActivator>(featureId), out StaticFeatureActivator.Basic featureActivator))
                    return new();
                
                featureId = featureActivator.featureId;
                featureType = featureActivator.featureType;
            }
            
            if (_featureControllers.TryGetValue(featureType, out var controller) is false) return new RedDotState();
            return controller.GetRedDotState(featureId);
        }

        public IDisposable SubscribeFeatureStateChange(FeatureType featureType, int featureId, Action action)
        {
            if (featureType == FeatureType.FeatureActivator)
            {
                if (!_statics.TryGetComponent(new Id<StaticFeatureActivator>(featureId), out StaticFeatureActivator.Basic featureActivator))
                    return Unsubscriber.Empty;
                
                featureId = featureActivator.featureId;
                featureType = featureActivator.featureType;
            }
            
            if (_featureControllers.TryGetValue(featureType, out var controller) is false) return Unsubscriber.Empty;
            return controller.SubscribeFeatureStateChange(featureId, action);
        }

        public bool IsAvailable(FeatureType featureType, int featureId)
        {
            if (_featureControllers.TryGetValue(featureType, out var controller))
                return controller.IsAvailable(featureId);

            return true;
        }

        public bool CanContinue(FeatureType featureType, int featureId)
        {
            if (_featureControllers.TryGetValue(featureType, out var controller))
                return controller.IsFeatureCanContinue(featureId);

            return false;
        }
    }
}