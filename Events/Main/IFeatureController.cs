using System;
using Main.Widgets;
using Statics;

namespace Main.Features
{
    public interface IFeatureController
    {
        public FeatureType FeatureType { get; }
        public void Start(int featureId, long mailTemplateId);
        public void Update(int featureId, long mailTemplateId);
        public void Complete(int featureId, long mailTemplateId);
        public RedDotState GetRedDotState(int featureId);
        public bool IsAvailable(int featureId) => true;
        public bool IsFeatureActive(int featureId);
        public bool IsFeatureCanContinue(int featureId);
        
        /// Other classes can subscribe to feature change for updating their state
        /// <returns> Disposable that will unsubscribe </returns>
        public IDisposable SubscribeFeatureStateChange(int featureId, Action callback);
    }
}