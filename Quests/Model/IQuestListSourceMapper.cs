using GG.Framework;
using GG.Framework.Conditions;
using Statics;

namespace Features.Quests.Model
{
    public interface IQuestListSourceMapper
    {
        public bool TryGetQuestListSource(Id<StaticQuestList> questListId, out int sourceId, out DataProvider dataProvider);
    }
}