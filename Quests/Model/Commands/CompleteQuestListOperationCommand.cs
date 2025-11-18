using GG.Framework.Operations;
using Newtonsoft.Json;
using VContainer;

namespace Features.Quests.Model.Commands
{
    public class CompleteQuestListOpParams : OpParams
    {
        public override OperationType Type => OperationType.CompleteQuestList;
        
        [JsonProperty("qlsid")]
        public int QuestListStaticId { get; set; }
    }
    
    public class CompleteQuestListOperationCommand : OperationCommand<CompleteQuestListOpParams>
    {
        private readonly DynUserQuestList _questList;

        public CompleteQuestListOperationCommand(DynUserQuestList questList)
        {
            _questList = questList;
        }
        
        internal class Handler : OperationCommandHandler<CompleteQuestListOperationCommand>
        {
            [Inject] private readonly QuestsModel _questsModel;

            protected override void HandleExecute(CompleteQuestListOperationCommand command)
            {
                command.Operation.QuestListStaticId = command._questList.StaticId;
                _questsModel.CompleteQuestsList(command._questList);
            }
        }
    }
}