using System;
using System.Collections.Generic;
using System.Linq;
using GG.Framework;
using GG.Framework.Conditions;
using GG.Framework.Extensions;
using GG.Framework.Operations;
using GG.Framework.Rx;
using Models.Commands;
using Models.Events;
using Statics;
using UnityEngine.Pool;
using VContainer;

namespace Main.Services
{
    public partial class EventsService : IUserDataInitializer, IDisposable, Timer.ICompletable
    {
        private const float UpdateInterval = 10f;
        
        [Inject] private readonly IStatics _statics;
        [Inject] private readonly IPerformer _performer;
        [Inject] private readonly ILogMember _logMember;
        [Inject] private readonly ICondition _condition;
        [Inject] private readonly EventsUtils _eventsUtils;
        [Inject] private readonly EventsModel _eventsModel;
        [Inject] private readonly ITimeService _timeService;
        [Inject] private readonly LifetimeScope _lifetimeScope;
        [Inject] private readonly IClientTriggers _clientTrigger;

        private Id<StaticEvent>[] _eventIds;
        
        private readonly CompositeDisposable _disposable = new();
        private readonly HashSet<Id<StaticEvent>> _subscribedEvents = new();
        
        public void Initialize()
        {
            _eventIds = _statics.GetIds<StaticEvent, StaticEvent.Basic>().ToArray();
            
            ProcessEvents();
            UpdateFeatures();
            InitializeFeatureActivator();
            
            _eventsModel.OnEventStatusChanged += OnEventStatusChanged;
            _eventsModel.OnEventUpdated += OnEventUpdated;
            
            _lifetimeScope.CreateTimer(this)
                .SetRepeatable(true)
                .Start(UpdateInterval)
                .AddTo(_disposable);
        }

        public void Dispose()
        {
            _disposable.Dispose();
            _eventsModel.OnEventStatusChanged -= OnEventStatusChanged;
            _eventsModel.OnEventUpdated -= OnEventUpdated;
        }

        public void HandleComplete()
        {
            ProcessEvents();
        }

        private void OnEventStatusChanged(Id<StaticEvent> eventId, EventModel eventModel)
        {
            ProcessEvent(eventModel);
        }

        private void OnEventUpdated(EventModel eventModel)
        {
            ProcessEvent(eventModel);
        }

        private void ProcessEvents()
        {
            foreach (var eventId in _eventIds)
            {
                _statics.GetComponent(eventId, out StaticEvent.Basic staticEvent);
                if (staticEvent.disabled) continue;
                
                var eventModel = _eventsModel.GetOrCreateEvent(eventId);
                ProcessEvent(eventModel);
            }
        }

        public void ProcessEvent(EventModel eventModel)
        {
            if (eventModel.StaticEvent.disabled)
                return;
            
            if (eventModel.StaticEvent.scope == StaticEvent.Scope.Local)
                ProcessLocalEvent(eventModel);
            else
                ProcessGlobalEvent(eventModel);

            CalculateNextStartTime(eventModel);
        }

        private void ProcessLocalEvent(EventModel eventModel)
        {
            if (eventModel.StartTimestamp.HasValue && eventModel.EndTimestamp.HasValue)
            {
                if (eventModel.EndTimestamp.Value <= _timeService.Now)
                    SendFinishRequest(eventModel.StaticId);
            }
            else if (eventModel.NextStartTimestamp.HasValue)
            {
                if (eventModel.NextStartTimestamp.Value <= _timeService.Now)
                    SendStartRequest(eventModel.StaticId);
            }
            else if (!eventModel.NextStartTimestamp.HasValue && !eventModel.LastStartTimestamp.HasValue && !eventModel.ReceivedLocalChange)
            {
                if (string.IsNullOrEmpty(eventModel.StaticEvent.startCondition) || string.IsNullOrEmpty(eventModel.StaticEvent.startTrigger))
                    return;

                if (_condition.IsConditionMet(eventModel.StaticEvent.startCondition))
                {
                    SendStartRequest(eventModel.StaticId);
                    return;
                }
                
                if (!_subscribedEvents.TryAdd(eventModel.StaticId))
                    return;
                
                ContextTriggerListener<EventModel>
                    .Create(_clientTrigger, TryStartLocalEvent, eventModel, eventModel.StaticEvent.startTrigger)
                    .AddTo(_disposable);
            }
        }

        private ClientTriggerExecuteBehavior TryStartLocalEvent(EventModel eventModel)
        {
            if (eventModel.StartTimestamp.HasValue || eventModel.ReceivedLocalChange)
                return ClientTriggerExecuteBehavior.Complete;

            if (!_condition.IsConditionMet(eventModel.StaticEvent.startCondition))
                return ClientTriggerExecuteBehavior.Resubscribe;
            
            _subscribedEvents.Remove(eventModel.StaticId);
            SendStartRequest(eventModel.StaticId);
            return ClientTriggerExecuteBehavior.Complete;
        }

        private void ProcessGlobalEvent(EventModel eventModel)
        {
            bool needToFinish = eventModel.EndTimestamp.HasValue
                                && (eventModel.EndTimestamp.Value <= _timeService.Now
                                    || eventModel.GlobalEndTimestamp.HasValue && eventModel.GlobalEndTimestamp.Value <= _timeService.Now);
            
            if (needToFinish)
                SendFinishRequest(eventModel.StaticId);

            bool needToStart = !eventModel.StartTimestamp.HasValue
                               && eventModel.GlobalStartTimestamp.HasValue && eventModel.GlobalStartTimestamp.Value <= _timeService.Now
                               && eventModel.GlobalEndTimestamp.HasValue && eventModel.GlobalEndTimestamp.Value > _timeService.Now
                               && _condition.IsConditionMet(eventModel.StaticEvent.startCondition);
            
            if (needToStart)
                SendStartRequest(eventModel.StaticId, eventModel.GlobalStartTimestamp.Value);
        }

        private void CalculateNextStartTime(EventModel eventModel)
        {
            if (eventModel.StartTimestamp.HasValue)
            {
                eventModel.NextStartTimestamp =
                    _eventsUtils.GetNextStartTimestamp(eventModel.StaticId, eventModel.StartTimestamp.Value);
            }
            else if (eventModel.GlobalStartTimestamp.HasValue)
            {
                var globalEnd = eventModel.GlobalStartTimestamp.Value + eventModel.Duration;
                var origin = globalEnd >= _timeService.Now ? eventModel.GlobalStartTimestamp.Value : _timeService.Now;
                eventModel.NextStartTimestamp = _eventsUtils.GetNextStartTimestamp(eventModel.StaticId, origin);
            }
            else if (eventModel.LastStartTimestamp.HasValue)
            {
                eventModel.NextStartTimestamp =
                    _eventsUtils.GetNextStartTimestamp(eventModel.StaticId, eventModel.LastStartTimestamp.Value);
            }
            else if (eventModel.ReceivedLocalChange && !eventModel.NextStartTimestamp.HasValue)
            {
                eventModel.NextStartTimestamp =
                    _eventsUtils.GetNextStartTimestamp(eventModel.StaticId, _timeService.Now);
            }
            else if (!eventModel.NextStartTimestamp.HasValue)
            {
                eventModel.NextStartTimestamp = null;
            }
        }

        private void SendStartRequest(Id<StaticEvent> eventId, UtcTimestamp? startTimestamp = null)
        {
            var startEventCmd = new StartEventOperationCommand(eventId, startTimestamp);
            if (!_performer.TryValidate(startEventCmd, out var error))
            {
                _logMember.Error(error.Message);
                return;
            }
            
            _performer.Perform(startEventCmd);
            StartFeatures(eventId, startEventCmd.MailTemplateId);
        }

        private void SendFinishRequest(Id<StaticEvent> eventId)
        {
            using var pooled = ListPool<Id<StaticEvent>>.Get(out var eventIds);
            eventIds.Add(eventId);
            SendFinishRequest(eventIds);
        }
        
        private void SendFinishRequest(IReadOnlyList<Id<StaticEvent>> eventIds)
        {
            foreach (var eventId in eventIds)
            {
                var eventModel = _eventsModel.GetOrCreateEvent(eventId);
                CompleteFeatures(eventId, eventModel.MailTemplateId);
            }
            
            try
            {
                _performer.Perform(new FinishEventOperationCommand(eventIds));
            }
            catch (Exception e)
            {
                _logMember.Error($"[NewEventsService] Error on finishing events: {e}");
            }
        }
    }
}