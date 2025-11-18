using Cysharp.Threading.Tasks;
using GG.Framework.Factory;
using Main.Views;
using VContainer;

namespace Features.Quests.Main
{
    public class QuestItemTooltipViewController : QuestItemSimpleViewController
    {
        [Inject] private readonly ISingleFactory<RewardsTooltipViewController> _rewardsTooltipViewControllerFactory;
        
        private RewardsTooltipViewController _rewardsTooltipViewController;

        protected override bool CanGetGoDestination() => true;

        protected override void OnGoPressed()
        {
            _rewardsTooltipViewController ??= _rewardsTooltipViewControllerFactory.Create();
            _rewardsTooltipViewController.Init(new RewardsTooltip(DynQuest.StaticQuest.rewardListId, MutableView.GoButton), Disposables).Forget();
        }
    }
}