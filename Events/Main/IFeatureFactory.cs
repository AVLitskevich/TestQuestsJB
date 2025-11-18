using System.Threading;
using Cysharp.Threading.Tasks;
using GG.Framework.Views;
using Statics;

namespace Main.Features
{
    public interface IFeatureFactory
    {
        FeatureType FeatureType { get; }

        UniTask<IAbstractViewController> CreateAndInitController(FeatureControllerData data, CancellationToken cancellationToken);
    }
}