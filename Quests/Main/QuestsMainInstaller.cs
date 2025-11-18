using Features.Quests.Main.Events;
using VContainer;

namespace Features.Quests.Main
{
    public static class QuestsMainInstaller
    {
        public static void Install(IContainerBuilder builder)
        {
            builder.Register<QuestsService>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<QuestsUtils>(Lifetime.Singleton);
            builder.Register<QuestsFeatureController>(Lifetime.Singleton).AsImplementedInterfaces();
        }
    }
}