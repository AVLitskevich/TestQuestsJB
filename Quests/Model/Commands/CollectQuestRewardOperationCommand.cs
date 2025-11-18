using System;
using System.Collections.Generic;
using GG.Framework;
using GG.Framework.Conditions;
using GG.Framework.Operations;
using Models;
using Models.Commands;
using Models.ResourceSnapshots;
using Newtonsoft.Json;
using Statics;
using VContainer;

namespace Features.Quests.Model.Commands
{
    public class CollectQuestRewardOpParams : OpParams
    {
        public override OperationType Type => OperationType.CollectQuestReward;
        
        [JsonProperty("qlsid")]
        public int QuestListStaticId { get; set; }
        
        [JsonProperty("qsid")]
        public int QuestStaticId { get; set; }
    }

    public class CollectQuestRewardOperationCommand : OperationCommand<CollectQuestRewardOpParams>
    {
        private readonly DynQuest _quest;
        private StaticQuest.Basic _questBase;
        
        public DynReward ResultReward { get; private set; }

        public CollectQuestRewardOperationCommand(DynQuest quest)
        {
            _quest = quest;
        }
        
        internal class Handler : OperationCommandHandler<CollectQuestRewardOperationCommand>
        {
            [Inject] private readonly IStatics _statics;
            [Inject] private readonly IPerformer _performer;
            [Inject] private readonly ICondition _condition;
            [Inject] private readonly UserEntitiesModel _userEntitiesModel;
            [Inject] private readonly ResourceSnapshotModel _resourceSnapshotModel;

            public override void HandleInit(CollectQuestRewardOperationCommand command)
            {
                if (!_statics.TryGetComponent(command._quest.StaticId, out command._questBase))
                    throw new ArgumentException($"[CollectQuestRewardOperationCommand] Can't find quest_base component for quest {command._quest.StaticId}");
            }

            public override void HandleValidate(CollectQuestRewardOperationCommand command)
            {
                if (!string.IsNullOrWhiteSpace(command._questBase.completionCondition))
                {
                    if (!command._quest.IsConditionMet(command.Operation.Timestamp))
                        throw new ArgumentException($"[CollectQuestRewardOperationCommand] Completion condition not met for quest {command._quest.StaticId}");
                }
                else if (_statics.TryGetComponent(command._questBase.targetResourceId, out StaticEntity.Resource _) && command._questBase.targetResourceGoal > 0)
                {
                    var currentAmount = command._quest.TargetResource.Amount;
                    var snapshotId = command._quest.RefreshType != StaticQuestList.QuestItemRefreshType.None && command._quest.QuestList.TempSnapshotId.HasValue
                        ? command._quest.QuestList.TempSnapshotId
                        : command._quest.QuestList.PermanentSnapshotId;
                
                    if (snapshotId.HasValue)
                        currentAmount -= _resourceSnapshotModel.GetFixedResourceAmount(snapshotId.Value, command._questBase.targetResourceId);
                    
                    if (currentAmount < command._questBase.targetResourceGoal)
                        throw new ArgumentException($"[CollectQuestRewardOperationCommand] Resource goal not met for quest {command._quest.StaticId}, needed: {command._questBase.targetResourceGoal}, amount since snapshot: {currentAmount}");
                }
                else
                {
                    throw new ArgumentException($"[CollectQuestRewardOperationCommand] No completion condition or target resource is set in quest {command._quest.StaticId}");
                }
                
                if (!_statics.TryGetComponent(command._questBase.rewardListId, out IReadOnlyList<StaticRewardList.Basic> _))
                    throw new ArgumentException($"[CollectQuestRewardOperationCommand] Invalid reward {command._questBase.rewardListId} in quest {command._quest.StaticId}");
            }

            protected override void HandleExecute(CollectQuestRewardOperationCommand command)
            {
                command.Operation.QuestListStaticId = command._quest.QuestList.StaticId;
                command.Operation.QuestStaticId = command._quest.StaticId;

                var rewardCommand = new AddRewardCommand(command._questBase.rewardListId, command.Operation, command.Random);
                _performer.Perform(rewardCommand);
                
                command.ResultReward = rewardCommand.DynReward;

                if (command._quest.HeroChallenge != null)
                {
                    command._quest.HeroChallenge.HeroStaticIds = new List<int>();
                    command._quest.KeepOnRefresh = false;
                }
                
                command._quest.IsCollected = true;
                command._quest.TriggerQuestUpdated();
                command._quest.QuestList.TriggerQuestsUpdated();
            }
        }
    }
}