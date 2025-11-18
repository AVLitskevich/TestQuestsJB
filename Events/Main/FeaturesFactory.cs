using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using GG.Framework.Views;
using Main.Views;
using Statics;
using VContainer;

namespace Main.Features
{
    public sealed class FeaturesFactory
    {
        private readonly Dictionary<FeatureType, IFeatureFactory> _featuresFactories;
        [Inject] private readonly IViewControllerFactory _factory;

        public FeaturesFactory(IReadOnlyList<IFeatureFactory> factories) => 
            _featuresFactories = factories.ToDictionary(x => x.FeatureType, x => x);

        public UniTask<IAbstractViewController> Create(
            FeatureType featureType, int featureId,
            IView mutableView, CancellationToken ct)
        {
            return Create(featureType, new FeatureControllerData(featureId, mutableView), ct);
        }
        
        public async UniTask<IAbstractViewController> Create(
            FeatureType featureType, 
            FeatureControllerData data, 
            CancellationToken ct)
        {
            if (_featuresFactories.TryGetValue(featureType, out var featureFactory))
            {
                return await featureFactory.CreateAndInitController(data, ct);
            }
            
            var controller = _factory.Create<DefaultFeatureViewController>();
            controller.Init(data.MutableView as EventFeatureView);
            return controller;
        }
    }
}