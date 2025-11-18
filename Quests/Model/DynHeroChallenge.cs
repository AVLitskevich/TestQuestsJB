using System.Collections.Generic;
using GG.Framework;

namespace Features.Quests.Model
{
    public class DynHeroChallenge
    {
        public UtcTimestamp StartTimestamp;
        public IReadOnlyList<int> HeroStaticIds;
    }
}