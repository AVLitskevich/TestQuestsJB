using System;
using System.Collections.Generic;
using GG.Framework;
using GG.Framework.Operations;
using Models.Commands;
using Models.Utils;
using Newtonsoft.Json;
using Statics;
using UnityEngine;
using VContainer;

namespace Features.Quests.Model.Commands
{
    public class RefreshQuestListOpParams : OpParams
    {
        public override OperationType Type => OperationType.RefreshQuestList;
        
        [JsonProperty("qlsid")]
        public int QuestListStaticId { get; set; }
        
        [JsonProperty("prnpid")]
        public int? PermanentSnapshotId { get; set; }
        
        [JsonProperty("tmpnpid")]
        public int? TempSnapshotId { get; set; }
        
        [JsonProperty("mtid")]
        public long? MailTemplateId { get; set; }
        
        [JsonProperty("qidsta")]
        public List<int> QuestStaticIdsToAdd { get; set; }
        
        [JsonProperty("qidstd")]
        public List<int> QuestStaticIdsToDelete { get; set; }
    }

    public class RefreshQuestListOperationCommand : OperationCommand<RefreshQuestListOpParams>
    {
        private readonly DynUserQuestList _userQuestList;
        private readonly bool _isNewStart;
        private readonly long? _mailTemplateId;
        
        private StaticQuestList.Basic _questListBase;
        private Id<StaticPrice>? _refreshPriceId;

        public RefreshQuestListOperationCommand(DynUserQuestList userQuestList, bool isNewStart, long mailTemplateId)
        {
            _userQuestList = userQuestList;
            _isNewStart = isNewStart;
            _mailTemplateId = mailTemplateId;
        }

        public RefreshQuestListOperationCommand(DynUserQuestList userQuestList)
        {
            _userQuestList = userQuestList;
            _isNewStart = false;
            _mailTemplateId = null;
        }

        internal class Handler : OperationCommandHandler<RefreshQuestListOperationCommand>
        {
            [Inject] private readonly IStatics _statics;
            [Inject] private readonly IPerformer _performer;
            [Inject] private readonly PriceUtils _priceUtils;
            [Inject] private readonly QuestsModel _questsModel;
            [Inject] private readonly ITimeService _timeService;

            public override void HandleInit(RefreshQuestListOperationCommand command)
            {
                if (!_statics.TryGetComponent(command._userQuestList.StaticId, out command._questListBase))
                    throw new ArgumentException($"[RefreshQuestListOperationCommand] Can't get static quest list base component for list s{command._userQuestList.StaticId}");
                
                if (!_statics.TryGetComponent(command._userQuestList.StaticId, out IReadOnlyList<StaticQuestList.Quest> _))
                    throw new ArgumentException($"[RefreshQuestListOperationCommand] Can't get static quest list quests component for list s{command._userQuestList.StaticId}");
            }

            public override void HandleValidate(RefreshQuestListOperationCommand command)
            {
                base.HandleValidate(command);
                if (command._isNewStart)
                {
                    if (!command._mailTemplateId.HasValue)
                        throw new ArgumentException($"[RefreshQuestListOperationCommand] Trying to create quest list s{command._userQuestList.StaticId} without mail template id");
                    
                    return;
                }
                
                if (command._questListBase.refreshType == StaticQuestList.QuestListRefreshType.None)
                    throw new ArgumentException($"[RefreshQuestListOperationCommand] Trying to refresh quest list s{command._userQuestList.StaticId} with None refresh type");
                
                var passedTime = _timeService.Now - command._userQuestList.LastRefreshTimestamp;
                if (passedTime.TotalSeconds < command._questListBase.refreshPeriodInSeconds)
                    throw new ArgumentException($"[RefreshQuestListOperationCommand] Trying to refresh quest list s{command._userQuestList.StaticId}, but refresh period {command._questListBase.refreshPeriodInSeconds}s not passed, time since last refresh: {passedTime.TotalSeconds:2}");
                
                if (command._questListBase.refreshType == StaticQuestList.QuestListRefreshType.Time)
                    return;

                if (command._questListBase.refreshType == StaticQuestList.QuestListRefreshType.Empty)
                {
                    bool hasNotCollectedQuests = false;
                    foreach (var dynQuest in command._userQuestList.Quests)
                    {
                        if (!dynQuest.IsCollected)
                        {
                            hasNotCollectedQuests = true;
                            break;
                        }
                    }

                    if (hasNotCollectedQuests)
                        throw new ArgumentException($"[RefreshQuestListOperationCommand] Quest list s{command._userQuestList.StaticId} has Empty refresh type, but not all quests are collected");
                    
                    return;
                }
                
                if (command._questListBase.refreshPriceIds == null || command._questListBase.refreshPriceIds.Count == 0)
                    throw new ArgumentException($"[RefreshQuestListOperationCommand] Quest list s{command._userQuestList.StaticId} has Price refresh type, but price ids are invalid");
                
                var priceIndexInList = command._userQuestList.RefreshCount;
                priceIndexInList = Mathf.Clamp(priceIndexInList, 0, command._questListBase.refreshPriceIds.Count - 1);
                command._refreshPriceId = command._questListBase.refreshPriceIds[priceIndexInList];
                if (!_priceUtils.HasPrice(command._refreshPriceId.Value))
                    throw new ArgumentException($"[RefreshQuestListOperationCommand] Trying to refresh quest list s{command._userQuestList.StaticId}, but user doesn't have a price {command._refreshPriceId}");
                
                if (command._questListBase.refreshType == StaticQuestList.QuestListRefreshType.PriceLimit)
                {
                    if (command._userQuestList.RefreshCount >= command._questListBase.refreshPriceIds.Count)
                        throw new ArgumentException($"[RefreshQuestListOperationCommand] Trying to refresh quest list s{command._userQuestList.StaticId}, but refresh count {command._userQuestList.RefreshCount} is exceeded available count {command._questListBase.refreshPriceIds.Count}");
                }
            }

            protected override void HandleExecute(RefreshQuestListOperationCommand command)
            {
                if (command._mailTemplateId.HasValue)
                    command.Operation.MailTemplateId = command._mailTemplateId;
                
                if (!command._userQuestList.PermanentSnapshotId.HasValue)
                    _performer.Perform(new CreateQuestListPermanentSnapshotCommand(command._userQuestList));
                
                if (command._refreshPriceId.HasValue)
                    _performer.Perform(new TakePriceCommand(command._refreshPriceId.Value, 1, null, command.Operation));
                
                _questsModel.RefreshQuestsInList(command._userQuestList, out var questsToAdd, out var questsToDelete);
                
                command.Operation.QuestListStaticId = command._userQuestList.StaticId;
                command.Operation.PermanentSnapshotId = command._userQuestList.PermanentSnapshotId;
                command.Operation.TempSnapshotId = command._userQuestList.TempSnapshotId;
                
                command.Operation.QuestStaticIdsToAdd = new List<int>();
                foreach (var dynQuest in questsToAdd)
                    command.Operation.QuestStaticIdsToAdd.Add(dynQuest.StaticId);
                
                command.Operation.QuestStaticIdsToDelete = new List<int>();
                foreach (var dynQuest in questsToDelete)
                    command.Operation.QuestStaticIdsToDelete.Add(dynQuest.StaticId);
                
                command._userQuestList.LastRefreshTimestamp = command.Operation.Timestamp;
                command._userQuestList.TriggerQuestsUpdated();
            }
        }
    }
}