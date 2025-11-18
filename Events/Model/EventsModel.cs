using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using GG.Framework;
using GG.Framework.Conditions;
using GG.Framework.Operations;
using GG.Framework.Sources.Framework.Common.Extensions;
using JetBrains.Annotations;
using Statics;
using VContainer;
using VContainer.Unity;
using LifetimeScope = GG.Framework.LifetimeScope;

namespace Models.Events
{
    public class EventsModel : IStaticInitializable, ITickable
    {
        public event Action<Id<StaticEvent>, EventModel> OnEventStatusChanged; // When event started or finished
        public event Action<EventModel> EventPhaseChanged; // When event phase changed
        public event Action<EventModel> OnEventUpdated; // When new global event change received

        public IReadOnlyDictionary<Id<StaticEvent>, EventModel> Events => _events;

        [Inject] private readonly ITimeService _timeService;
        [Inject] private readonly IStatics _statics;
        [Inject] private readonly ICondition _condition;
        [Inject] private readonly ILogMember _logMember;
        [Inject] private readonly LifetimeScope _lifetimeScope;

        private readonly Dictionary<StaticEvent.Type, Id<StaticEvent>> _eventIdsByType = new();
        private readonly Dictionary<Id<StaticEvent>, EventModel> _events = new();

        void IStaticInitializable.Initialize(IStatics statics)
        {
            foreach (var eventId in _statics.GetIds<StaticEvent, StaticEvent.Basic>())
            {
                _statics.GetComponent(eventId, out StaticEvent.Basic basic);
                _eventIdsByType[basic.type] = eventId;
            }
        }

        /// <summary>
        /// Returns remaining time of the phase or time before the event starts 
        /// </summary>
        private TimeSpan GetPhaseRemainingDuration(EventModel eventModel) => 
            GetPhaseRemainingDuration(eventModel.StaticId, eventModel.StartTimestamp);

        /// <summary>
        /// Returns remaining time of the phase or time before the event starts 
        /// </summary>
        private TimeSpan GetPhaseRemainingDuration(Id<StaticEvent> eventId, UtcTimestamp? startTimestamp)
        {
            if (startTimestamp.HasValue == false)
                return TimeSpan.Zero;
            
            _statics.GetComponent(eventId, out IReadOnlyList<StaticEvent.Phase> phases);
            
            var currentEventDuration = _timeService.Now - startTimestamp;

            //The event hasn't started yet
            if (currentEventDuration < TimeSpan.Zero)
                return -currentEventDuration.Value;

            TimeSpan totalPhasesDuration = TimeSpan.Zero;
            foreach (var phase in phases)
            {
                totalPhasesDuration += phase.duration;
                if (currentEventDuration <= totalPhasesDuration) break;
            }
            
            return totalPhasesDuration.Subtract(currentEventDuration.Value);
        }

        public int GetCurrentPhase(EventModel eventModel) => 
            GetCurrentPhase(eventModel.StaticId, eventModel.StartTimestamp);

        private int GetCurrentPhase(Id<StaticEvent> eventId, UtcTimestamp? startTimestamp)
        {
            if (startTimestamp.HasValue == false)
                return 0;
            
            var currentEventDuration = _timeService.Now - startTimestamp.Value;

            //The event hasn't started yet
            if (currentEventDuration < TimeSpan.Zero)
                return 0;

            _statics.GetComponent(eventId, out IReadOnlyList<StaticEvent.Phase> phases);
            
            TimeSpan previousPhasesDurations = TimeSpan.Zero;
            foreach (var phase in phases)
            {
                previousPhasesDurations += phase.duration;
                if (currentEventDuration <= previousPhasesDurations)
                    return phase.order;
            }
            
            return 0; //The event has finished
        }
        
        public Id<StaticEvent> GetEventIdForType(StaticEvent.Type type)
        {
            foreach (var id in _statics.GetIds<StaticEvent, StaticEvent.Basic>())
            {
                _statics.GetComponent(id, out StaticEvent.Basic staticEvent);
                if (staticEvent.type == type)
                    return id;
            }

            return Id<StaticEvent>.Invalid;
        }

        public bool TryGetEventModel(Id<StaticEvent> eventId, out EventModel eventModel) => 
            _events.TryGetValue(eventId, out eventModel);

        public TimeSpan GetEventDuration(Id<StaticEvent> eventId) =>
            GetOrCreateEvent(eventId)?.Duration ?? TimeSpan.Zero;

        [CanBeNull]
        public EventModel GetEventOfType(StaticEvent.Type type) =>
            _eventIdsByType.TryGetValue(type, out var eventId)
                ? _events.GetValueOrDefault(eventId, null)
                : null;
        
        [CanBeNull]
        public EventModel GetOrCreateEvent(StaticEvent.Type type) =>
            _eventIdsByType.TryGetValue(type, out var eventId)
                ? GetOrCreateEvent(eventId)
                : null;

        public EventModel GetEvent(Id<StaticEvent> eventId) => _events[eventId];
        [CanBeNull] public EventModel GetEventOrDefault(Id<StaticEvent> eventId) => _events.GetValueOrDefault(eventId);
        
        public EventModel GetOrCreateEvent(Id<StaticEvent> eventId) =>
            _events.TryGetValue(eventId, out var eventModel)
                ? eventModel
                : _events[eventId] = new EventModel(_timeService)
                {
                    StaticId = eventId,
                    Static = new StaticEvent(eventId, _statics),
                };

        public void StartEvent(Id<StaticEvent> eventId, UtcTimestamp commandOperationTimestamp, long mailTemplateId)
        {
            var eventModel = GetOrCreateEvent(eventId);

            eventModel.StartTimestamp = commandOperationTimestamp;
            eventModel.LastStartTimestamp = commandOperationTimestamp;
            eventModel.EndTimestamp = commandOperationTimestamp + eventModel.Duration;
            eventModel.MailTemplateId = mailTemplateId;
            eventModel.CurrentPhase = GetCurrentPhase(eventModel);
            eventModel.NextPhaseStartTimestamp = commandOperationTimestamp + GetPhaseRemainingDuration(eventModel);
            
            OnEventStatusChanged.InvokeYield(eventId, eventModel).Forget();
        }

        public void FinishEvent(Id<StaticEvent> eventId)
        {
            var eventModel = GetOrCreateEvent(eventId);
            eventModel.StartTimestamp = null;
            eventModel.EndTimestamp = null;
            eventModel.ParticipationCount++;
            
            OnEventStatusChanged.InvokeYield(eventId, eventModel).Forget();
        }

        internal void UpdateGlobalEvent(DynGlobalEventChange eventChange)
        {
            if (!_statics.TryGetComponent(new Id<StaticEvent>(eventChange.EventStaticId), out StaticEvent.Basic _))
                return;

            var eventModel = GetOrCreateEvent(eventChange.EventStaticId);
            if (eventModel.StaticEvent.scope == StaticEvent.Scope.Local)
                return;

            bool eventUpdated = eventModel.AllianceId != eventChange.AllianceId
                                  || eventModel.MapEntityId != eventChange.MapEntityId
                                  || eventModel.MapRealmId != eventChange.MapRealmId
                                  || eventModel.GlobalStartTimestamp != eventChange.StartTimestamp
                                  || eventModel.GlobalEndTimestamp != eventChange.EndTimestamp;
            
            eventModel.AllianceId = eventChange.AllianceId;
            eventModel.MapEntityId = eventChange.MapEntityId;
            eventModel.MapRealmId = eventChange.MapRealmId;
            eventModel.GlobalStartTimestamp = eventChange.StartTimestamp;
            eventModel.GlobalEndTimestamp = eventChange.EndTimestamp;
            
            if (eventUpdated)
                OnEventUpdated?.Invoke(eventModel);
        }

        internal void AddEvent(DynEventChange eventChange)
        {
            var newEvent = CreateEventModel(eventChange.EventStaticId, eventChange);
            _events[eventChange.EventStaticId] = newEvent;
        }

        private EventModel CreateEventModel(Id<StaticEvent> eventId, DynEventChange eventChange)
        {
            UtcTimestamp? nextPhaseStartTs = eventChange.StartTimestamp.HasValue
                ? eventChange.StartTimestamp.Value + GetPhaseRemainingDuration(eventId, eventChange.StartTimestamp)
                : null;
            
            return new EventModel(_timeService)
            {
                StaticId = eventId,
                Static = new StaticEvent(eventId, _statics),
                StartTimestamp = eventChange.StartTimestamp,
                EndTimestamp = eventChange.EndTimestamp,
                LastStartTimestamp = eventChange.StartTimestamp,
                ReceivedLocalChange = true,
                ParticipationCount = eventChange.ParticipationCount,
                CurrentPhase = GetCurrentPhase(eventId, eventChange.StartTimestamp),
                NextPhaseStartTimestamp = nextPhaseStartTs,
                MailTemplateId = eventChange.MailTemplateId ?? 0,
            };
        }

        private void UpdateEventPhase(EventModel eventModel)
        {
            eventModel.CurrentPhase = GetCurrentPhase(eventModel);
            eventModel.NextPhaseStartTimestamp = _timeService.Now + GetPhaseRemainingDuration(eventModel);
            EventPhaseChanged?.Invoke(eventModel);
        }

        void ITickable.Tick()
        {
            foreach (var eventModel in _events.Values)
            {
                if (eventModel.NextPhaseStartTimestamp.HasValue && _timeService.Now >= eventModel.NextPhaseStartTimestamp) 
                    UpdateEventPhase(eventModel);
            }
        }
    }
}