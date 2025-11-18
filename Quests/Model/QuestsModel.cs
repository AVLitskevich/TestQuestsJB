using System;
using System.Collections.Generic;
using GG.Framework;
using GG.Framework.Conditions;
using Models.ResourceSnapshots;
using Statics;
using UnityEngine;
using UnityEngine.Pool;
using VContainer;
using Random = UnityEngine.Random;

namespace Features.Quests.Model
{
    public partial class QuestsModel
    {
        public IReadOnlyList<DynUserQuestList> UserQuests => _userQuestLists;
        
        [Inject] private readonly IStatics _statics;
        [Inject] private readonly IPerformer _performer;
        [Inject] private readonly ILogMember _logMember;
        [Inject] private readonly ICondition _condition;
        [Inject] private readonly IObjectResolver _objectResolver;
        [Inject] private readonly ResourceSnapshotModel _resourceSnapshotModel;
        [Inject] private readonly IReadOnlyList<IQuestListSourceMapper> _sourceMappers;
        [Inject] private readonly ILocalization _localization;

        private readonly List<DynUserQuestList> _userQuestLists = new();
        
        public DynUserQuestList CreateQuestList(Id<StaticQuestList> questListId)
        {
            if (!_statics.TryGetComponent(questListId, out StaticQuestList.Basic questListBase))
                throw new ArgumentException("[QuestsModel] Trying to create quest list with invalid quest list id - no questList_base component");
            
            int? sourceId = null;
            DataProvider dataProvider = null;
            // ReSharper disable once ForCanBeConvertedToForeach
            for (var i = 0; i < _sourceMappers.Count; i++)
            {
                var sourceMapper = _sourceMappers[i];
                if (sourceMapper.TryGetQuestListSource(questListId, out var questSourceId, out dataProvider))
                {
                    sourceId = questSourceId;
                    break;
                }
            }

            var questList = new DynUserQuestList
            {
                StaticId = questListId,
                StaticQuestList = questListBase,
                SourceId = sourceId,
                DataProvider = dataProvider,
                Quests = new List<DynQuest>()
            };
            
            _userQuestLists.Add(questList);
            return questList;
        }

        public bool TryGetQuestList(Id<StaticQuestList> questListId, out DynUserQuestList questList)
        {
            foreach (var userQuestList in _userQuestLists)
            {
                if (userQuestList.StaticId == questListId)
                {
                    questList = userQuestList;
                    return true;
                }
            }

            questList = null;
            return false;
        }
        
        internal void RefreshQuestsInList(DynUserQuestList userQuestList,
            out List<DynQuest> questsToAdd,
            out List<DynQuest> questsToDelete)
        {
            questsToAdd = new List<DynQuest>();
            questsToDelete = new List<DynQuest>();
            
            if (userQuestList.TempSnapshotId.HasValue)
                _resourceSnapshotModel.DeleteSnapshot(userQuestList.TempSnapshotId.Value);
            userQuestList.TempSnapshotId = null;
            
            using var questsToKeepPooled = ListPool<DynQuest>.Get(out var questsToKeep);
            using var snapshotIdsPooled = ListPool<Id<StaticEntity>>.Get(out var snapshotResourceIds);
            using var selectedQuestsPooled = ListPool<StaticQuestList.Quest>.Get(out var selectedQuestStatics);

            foreach (var dynQuest in userQuestList.Quests)
            {
                var keepCollected = dynQuest.RefreshType != StaticQuestList.QuestItemRefreshType.ResetAll &&
                                    dynQuest.IsCollected;
                
                if (dynQuest.KeepOnRefresh || dynQuest.HeroChallenge != null || keepCollected)
                    questsToKeep.Add(dynQuest);
                else
                    questsToDelete.Add(dynQuest);
            }

            // TEST
            // Debug.LogError($"KEEP: --------------------------------------------");
            // foreach (var questToKeep in questsToKeep)
            //     Debug.LogError($"Keep Quest {questToKeep.StaticId} {_localization.GetText(questToKeep.StaticQuest.nameKey)}");
            //
            // Debug.LogError($"DELETE: --------------------------------------------");
            // foreach (var questToDelete in questsToDelete)
            //     Debug.LogError($"Delete Quest {questToDelete.StaticId} {_localization.GetText(questToDelete.StaticQuest.nameKey)}");
            // TEST
            
            FillNextQuests(userQuestList, selectedQuestStatics, questsToKeep);
            if (selectedQuestStatics.Count == 0)
            {
                _logMember.Error($"[QuestsModel] No quests found for quest list {userQuestList.StaticId}");
                return;
            }

            foreach (var staticQuest in selectedQuestStatics)
            {
                // This should not happen, cause we filter invalid quest ids on weighted list preparation
                if (!_statics.TryGetComponent(staticQuest.questId, out StaticQuest.Basic questBase))
                    continue;
                
                var dynQuest = new DynQuest
                {
                    StaticId = staticQuest.questId,
                };
                _objectResolver.Inject(dynQuest);
                dynQuest.Initialize(userQuestList, staticQuest.refreshType);

                if (staticQuest.refreshType != StaticQuestList.QuestItemRefreshType.ResetAll)
                {
                    if (TryGetQuest(userQuestList, staticQuest.questId, out var existingQuest))
                        dynQuest.IsCollected = existingQuest.IsCollected;
                }

                if (RequireAddToSnapshot(staticQuest, questBase) && !snapshotResourceIds.Contains(questBase.targetResourceId))
                    snapshotResourceIds.Add(questBase.targetResourceId);
                
                questsToAdd.Add(dynQuest);
            }
            
            questsToDelete.ForEach(x => x.Dispose());
            userQuestList.Quests.Clear();
            userQuestList.Quests.AddRange(questsToKeep);
            userQuestList.Quests.AddRange(questsToAdd);
            
            // TEST
            // Debug.LogError($"NEW LIST: --------------------------------------------");
            // foreach (var finalQuest in userQuestList.Quests)
            //     Debug.LogError($"Now Quest In List {finalQuest.StaticId} {_localization.GetText(finalQuest.StaticQuest.nameKey)}");
            // TEST
            
            if (snapshotResourceIds.Count > 0)
                userQuestList.TempSnapshotId = _resourceSnapshotModel.CreateSnapshot(snapshotResourceIds);

            foreach (var dynQuest in questsToAdd)
                dynQuest.CheckResourceAmount();
        }

        internal void CompleteQuestsList(DynUserQuestList questList)
        {
            if (!questList.StaticQuestList.saveProgressInNewStart)
                _userQuestLists.Remove(questList);
        }

        private bool RequireAddToSnapshot(StaticQuestList.Quest staticQuest, StaticQuest.Basic questBase)
        {
            if (staticQuest.refreshType == StaticQuestList.QuestItemRefreshType.None)
                return false;

            if (!questBase.targetResourceFromSnapshot)
                return false;

            return _statics.TryGetComponent(questBase.targetResourceId, out StaticEntity.Resource _);
        }

        private void FillNextQuests(DynUserQuestList userQuestList, 
            List<StaticQuestList.Quest> selectedQuests, 
            List<DynQuest> questsToKeeep)
        {
            if (!_statics.TryGetComponent(userQuestList.StaticId, out StaticQuestList.Basic questListBasic))
            {
                _logMember.Error($"[QuestsModel] Can't find static quest list by id {userQuestList.StaticId}");
                return;
            }
            
            if (!_statics.TryGetComponent(userQuestList.StaticId, out IReadOnlyList<StaticQuestList.Quest> quests))
            {
                _logMember.Error($"[QuestsModel] Can't find static quest list by id {userQuestList.StaticId}");
                return;
            }
            
            using var weightedQuestsPooled = ListPool<(StaticQuestList.Quest, int)>.Get(out var weightedQuests);
            FillWeightedList(quests, weightedQuests);
            weightedQuests.Sort((x, y) => x.Item2.CompareTo(y.Item2));
            
            using var usedPooled = ListPool<(StaticQuestList.Quest, int)>.Get(out var usedQuests);
            using var availablePooled = ListPool<(StaticQuestList.Quest, int)>.Get(out var availableQuests);
            
            // Проходим по каждому квесту из списка с весами
            foreach (var questEntry in weightedQuests)
            {
                var questId = questEntry.Item1.questId;

                // Если квест указан в писке "не трогать", сразу пишем его в использованные:
                if (questsToKeeep.Exists(x => x.StaticId == questId))
                {
                    usedQuests.Add(questEntry);
                    continue;
                }
                
                // Проверяем, есть ли этот квест уже у пользователя
                bool questAlreadyTaken = TryGetQuest(userQuestList, questId, out _);

                // Если квест отсутствует у пользователя ИЛИ разрешено повторять квесты —
                // добавляем в доступные
                if (questAlreadyTaken == false || questListBasic.repeatQuestsPerRefresh)
                {
                    availableQuests.Add(questEntry);
                }
                else
                {
                    // Иначе считаем его использованным
                    usedQuests.Add(questEntry);
                }
            }
            
            var refreshCount = questListBasic.countPerRefresh - questsToKeeep.Count;
            FillRandomQuests(selectedQuests, availableQuests, refreshCount);
            if (selectedQuests.Count < refreshCount)
                FillRandomQuests(selectedQuests, availableQuests, refreshCount - selectedQuests.Count);
        }

        private void FillWeightedList(IReadOnlyList<StaticQuestList.Quest> quests, List<(StaticQuestList.Quest, int)> weightedQuests)
        {
            // ReSharper disable once ForCanBeConvertedToForeach
            for (var i = 0; i < quests.Count; i++)
            {
                var quest = quests[i];
                if (!_statics.TryGetComponent(quest.questId, out StaticQuest.Basic _))
                    continue;
                
                if (!_condition.IsConditionMet(quest.startCondition))
                    continue;
                
                weightedQuests.Add((quest, quest.weight));
            }
        }

        private static void FillRandomQuests(List<StaticQuestList.Quest> destination, List<(StaticQuestList.Quest, int)> weightedQuests, int count)
        {
            if (count <= 0)
                count = weightedQuests.Count;
            
            for (int i = 0; i < count; i++)
            {
                if (weightedQuests.Count == 0)
                    return;
                
                int nextQuestIndex = SampleRandomQuestIndex(weightedQuests);
                if (nextQuestIndex < 0)
                    return;
                
                destination.Add(weightedQuests[nextQuestIndex].Item1);
                weightedQuests.RemoveAt(nextQuestIndex);
            }
        }

        private static int SampleRandomQuestIndex(List<(StaticQuestList.Quest, int)> weightedQuests)
        {
            if (weightedQuests.Count == 0)
                return -1;
            
            int totalWeight = 0;
            // ReSharper disable once ForCanBeConvertedToForeach
            for (int i = 0; i < weightedQuests.Count; i++)
            {
                var quest = weightedQuests[i];
                totalWeight += quest.Item2;
            }
            
            int randomValue = Random.Range(0, totalWeight);
            // ReSharper disable once ForCanBeConvertedToForeach
            for (int i = 0; i < weightedQuests.Count; i++)
            {
                var quest = weightedQuests[i];
                if (randomValue > quest.Item2)
                {
                    randomValue -= quest.Item2;
                    continue;
                }

                return i;
            }

            return weightedQuests.Count - 1;
        }

        private static bool TryGetQuest(DynUserQuestList questList, Id<StaticQuest> questId, out DynQuest quest)
        {
            foreach (var userQuest in questList.Quests)
            {
                if (userQuest.StaticId == questId)
                {
                    quest = userQuest;
                    return true;
                }
            }
            
            quest = null;
            return false;
        }
    }
}