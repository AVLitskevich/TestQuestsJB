using System;
using System.Collections.Generic;
using GG.Framework;
using GG.Framework.Commands;
using Models.ResourceSnapshots;
using Statics;
using VContainer;

namespace Features.Quests.Model.Commands
{
    public class CreateQuestListPermanentSnapshotCommand : AbstractSyncCommand
    {
        private readonly DynUserQuestList _userQuestList;
        private IReadOnlyList<StaticQuestList.Quest> _quests;
        
        public CreateQuestListPermanentSnapshotCommand(DynUserQuestList userQuestList)
        {
            _userQuestList = userQuestList;
        }
        
        internal class Handler : GameSyncCommandHandler<CreateQuestListPermanentSnapshotCommand>
        {
            [Inject] private readonly IStatics _statics;
            [Inject] private readonly ResourceSnapshotModel _resourceSnapshotModel;

            public override void HandleValidate(CreateQuestListPermanentSnapshotCommand command)
            {
                if (!_statics.TryGetComponent(command._userQuestList.StaticId, out command._quests))
                    throw new ArgumentException($"[CreateQuestListPermanentSnapshotCommand] Can't get questList_quests component for id {command._userQuestList.StaticId}");
            }

            protected override void HandleExecute(CreateQuestListPermanentSnapshotCommand command)
            {
                if (command._userQuestList.PermanentSnapshotId.HasValue) 
                    _resourceSnapshotModel.DeleteSnapshot(command._userQuestList.PermanentSnapshotId.Value);
                
                command._userQuestList.PermanentSnapshotId = null;
                var snapshotResources = new List<Id<StaticEntity>>();
                // ReSharper disable once ForCanBeConvertedToForeach
                for (var i = 0; i < command._quests.Count; i++)
                {
                    var quest = command._quests[i];
                    if (!_statics.TryGetComponent(quest.questId, out StaticQuest.Basic questBase))
                        continue;
                
                    if (questBase.targetResourceFromSnapshot && _statics.TryGetComponent(questBase.targetResourceId, out StaticEntity.Resource _))
                    {
                        if (!snapshotResources.Contains(questBase.targetResourceId))
                            snapshotResources.Add(questBase.targetResourceId);
                    }
                }

                if (snapshotResources.Count == 0)
                    return;
            
                command._userQuestList.PermanentSnapshotId = _resourceSnapshotModel.CreateSnapshot(snapshotResources);
            }
        }
    }
}