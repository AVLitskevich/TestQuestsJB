using GG.Framework;
using GG.Framework.Views;
using Statics;

namespace Main.Features
{
    public struct FeatureControllerData
    {
        public readonly int FeatureId;
        public readonly IView MutableView;

        public FeatureControllerData(int featureId, IView view)
        {
            FeatureId = featureId;
            MutableView = view;
        }
    }
    
    public struct EventFeatureControllerData
    {
        public readonly Id<StaticEvent> EventId;
        public readonly int FeatureId;
        public readonly int TabIndex;
        public readonly IView MutableView;
        
        public EventFeatureControllerData(Id<StaticEvent> eventId, int featureId, int tabIndex, IView view)
        {
            EventId = eventId;
            FeatureId = featureId;
            TabIndex = tabIndex;
            MutableView = view;
        }
    }
    
    public struct DealFeatureControllerData
    {
        public readonly Id<StaticDeal> DealId;
        public readonly int FeatureId;
        public readonly int TabIndex;
        public readonly IView MutableView;
        
        public DealFeatureControllerData(Id<StaticDeal> dealId, int featureId, int tabIndex, IView view)
        {
            DealId = dealId;
            FeatureId = featureId;
            TabIndex = tabIndex;
            MutableView = view;
        }
    }
}