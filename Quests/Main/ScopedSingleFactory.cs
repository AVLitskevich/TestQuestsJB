using Features.Quests.Main;
using GG.Framework.Factory;

// ReSharper disable once CheckNamespace
namespace Main.Installers
{
    public partial class ScopedSingleFactory : ISingleFactory<QuestItemSimpleViewController>,
        ISingleFactory<QuestListSimpleViewController>,
        ISingleFactory<QuestItemEventViewController>,
        ISingleFactory<QuestListEventCommonViewController>,
        ISingleFactory<QuestListTooltipViewController>,
        ISingleFactory<QuestItemTooltipViewController>
    {
        
    }
}