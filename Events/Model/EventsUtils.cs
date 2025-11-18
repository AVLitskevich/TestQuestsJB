using System;
using System.Collections.Generic;
using Cronos;
using GG.Framework;
using GG.Framework.Conditions;
using GG.Framework.Extensions;
using Statics;
using VContainer;

namespace Models.Events
{
    public class EventsUtils
    {
        [Inject] private readonly ILogMember _log;
        [Inject] private readonly IStatics _statics;
        [Inject] private readonly ILogMember _logMember;
        [Inject] private readonly ICondition _condition;
        [Inject] private readonly ITimeService _timeService;
        [Inject] private readonly PlayerInfoModel _playerInfoModel;

        private readonly List<Id<StaticEvent>> _eventVibeScreensSeenThisSessions = new();

        public bool CanGetNeedStartTimestamp(Id<StaticEvent> eventId)
        {
            if (!_statics.TryGetComponent(eventId, out IReadOnlyList<StaticEvent.StartSchedule> startSchedule))
                return false;

            foreach (var schedule in startSchedule)
            {
                if (string.IsNullOrEmpty(schedule.cron))
                    continue;
                
                if (_condition.IsConditionMet(schedule.startCondition))
                    return true;
            }

            return false;
        }
        
        public UtcTimestamp? GetNextStartTimestamp(Id<StaticEvent> eventId, UtcTimestamp timestamp)
        {
            if (!_statics.TryGetComponent(eventId, out IReadOnlyList<StaticEvent.StartSchedule> startSchedule))
                return null;

            UtcTimestamp? closestTimestamp = null;
            foreach (var schedule in startSchedule)
            {
                if (!_condition.IsConditionMet(schedule.startCondition))
                    continue;
                
                var otherTimestamp = GetNeedStartTimestampForCronValue(timestamp, schedule.cron);
                if (otherTimestamp == null) continue;

                if (closestTimestamp == null || otherTimestamp < closestTimestamp)
                    closestTimestamp = otherTimestamp;
            }

            return closestTimestamp;
        }

        private UtcTimestamp? GetNeedStartTimestampForCronValue(UtcTimestamp timestamp, string cronString)
        {
            if (string.IsNullOrWhiteSpace(cronString))
                return null;
            
            if (!CronExpression.TryParse(cronString, out var cron))
            {
                _logMember.Error($"[EventsUtils] Invalid cron expression: {cronString}");
                return null;
            }

            var next = cron.GetNextOccurrence(timestamp.ToDateTime(), TimeZoneInfo.Utc);
            return next.HasValue ? UtcTimestamp.FromDateTimeWithTruncate(next.Value) : null;
        }
        
        public bool CanShowEvent(EventModel eventModel, StaticEvent.WidgetType? targetWidgetType = null)
        {
            if (eventModel.StaticEventView == null && !eventModel.StaticEvent.isHidden)
                return false;

            if (eventModel.StaticEvent.isHidden && !eventModel.NextStartTimestamp.HasValue)
                return false;
            
            if (eventModel.StaticEventView != null)
            {
                if (targetWidgetType.HasValue)
                {
                    if (eventModel.StaticEventView.widgetIconName.IsNullOrEmpty())
                        return false;
                    
                    if (eventModel.StaticEventView.widgetType != targetWidgetType || !_condition.IsConditionMet(eventModel.StaticEventView.showWidgetCondition))
                        return false;
                }
                
                if (!_condition.IsConditionMet(eventModel.StaticEventView.showCondition))
                    return false;
            }
            
            if (eventModel.StartTimestamp.HasValue && eventModel.EndTimestamp.HasValue)
                return _timeService.Now < eventModel.EndTimestamp.Value;

            if (eventModel.NextStartTimestamp.HasValue)
                return _timeService.Now < eventModel.NextStartTimestamp.Value;

            return false;
        }

        public bool SeenEventVibeScreenThisSession(Id<StaticEvent> eventStaticId) =>
            _eventVibeScreensSeenThisSessions.Contains(eventStaticId);

        public void SetSeenEventVibeScreenThisSession(Id<StaticEvent> eventStaticId) =>
            _eventVibeScreensSeenThisSessions.TryAdd(eventStaticId);

        public bool TryGetFeature(Id<StaticEvent> eventId, Func<StaticEvent.Feature, bool> predicate,
            out StaticEvent.Feature result)
        {
            result = null;

            if (_statics.TryGetComponent<StaticEvent, IReadOnlyList<StaticEvent.Feature>>(eventId,
                    out var features) == false)
            {
                _log.Error($"There is no StaticEvent.Feature for eventId: {eventId}!");
                return false;
            }

            foreach (var feature in features)
            {
                if (predicate(feature))
                {
                    result = feature;
                    return true;
                }
            }

            return false;
        }
    }
}