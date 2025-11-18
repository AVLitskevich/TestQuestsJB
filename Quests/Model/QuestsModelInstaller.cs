using Features.Quests.Model.Commands;
using Features.Quests.Model.Events;
using GG.Framework;
using VContainer;

namespace Features.Quests.Model
{
    public static class QuestsModelInstaller
    {
        public static void Install(IContainerBuilder builder)
        {
            builder.Register<QuestsModel>(Lifetime.Singleton).AsSelf();
            builder.Register<QuestsMapper>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<EventsQuestListSourceMapper>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            
            builder.BindSyncCommand<CollectQuestRewardOperationCommand, CollectQuestRewardOperationCommand.Handler>();
            builder.BindSyncCommand<RefreshQuestListOperationCommand, RefreshQuestListOperationCommand.Handler>();
            builder.BindSyncCommand<CreateQuestListPermanentSnapshotCommand, CreateQuestListPermanentSnapshotCommand.Handler>();
            builder.BindSyncCommand<CompleteQuestListOperationCommand, CompleteQuestListOperationCommand.Handler>();
        }
    }
}