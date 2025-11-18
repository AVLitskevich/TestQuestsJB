using System;
using GG.Framework.Operations;
using UnityEngine;
using VContainer;

namespace Features.Quests.Model
{
    public class QuestsMapper : IUserDataMapper
    {
        [Inject] private readonly QuestsModel _questsModel;
        
        public void Setup(in DynUserData data)
        {
            if (data.Change.QuestLists == null || data.Change.QuestLists.Count == 0)
                return;
            
            try
            {
                _questsModel.SetupChanges(data.Change.QuestLists);
            }
            catch (Exception e)
            {
                Debug.LogError($"[QuestsMapper] Error on setup quest changes: {e}");
            }
        }

        public void SetupPartial(in DynUserPartialData data)
        {
            if (data.Change.QuestLists == null || data.Change.QuestLists.Count == 0)
                return;
            
            try
            {
                _questsModel.SetupChanges(data.Change.QuestLists);
            }
            catch (Exception e)
            {
                Debug.LogError($"[QuestsMapper] Error on setup quest changes: {e}");
            }
        }
    }
}