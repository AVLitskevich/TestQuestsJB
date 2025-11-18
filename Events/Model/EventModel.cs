using System;
using GG.Framework;
using GG.Framework.Extensions;
using Statics;

namespace Models.Events
{
    public class EventModel : IComparable<EventModel>
    {
        public Id<StaticEvent> StaticId;
        public StaticEvent Static;
        public StaticEvent.Basic StaticEvent => Static.basic;
        public StaticEvent.View StaticEventView => Static.view;

        public TimeSpan Duration => Static.phase.Sum(x => x.duration);
        
        public UtcTimestamp? LastStartTimestamp;
        
        // local copy values
        public UtcTimestamp? StartTimestamp;
        public UtcTimestamp? EndTimestamp;
        public UtcTimestamp? NextPhaseStartTimestamp;
        public bool ReceivedLocalChange;
        
        // global values from changes
        public UtcTimestamp? GlobalStartTimestamp;
        public UtcTimestamp? GlobalEndTimestamp;
        
        // calculated time in the future
        public UtcTimestamp? NextStartTimestamp;
        
        public int CurrentPhase;
        public long MailTemplateId;
        public int ParticipationCount;
        
        // Global events data:
        public long? AllianceId;
        public int? MapEntityId;
        public int? MapRealmId;
        
        public EventStatus Status
        {
            get
            {
                if (StartTimestamp.HasValue && EndTimestamp.HasValue && EndTimestamp.Value > _timeService.Now)
                    return EventStatus.Started;

                if (NextStartTimestamp.HasValue)
                    return EventStatus.WaitForStart;

                if (LastStartTimestamp.HasValue)
                    return EventStatus.Finished;

                return EventStatus.None;
            }
        }

        private readonly ITimeService _timeService;
        
        public EventModel(ITimeService timeService) => _timeService = timeService;

        public int CompareTo(EventModel other)
        {
            int selfOrder = StaticEventView?.order ?? 0;
            int otherOrder = other.StaticEventView?.order ?? 0;
            
            int result = selfOrder.CompareTo(otherOrder);
            if (result != 0) return result;
            
            result = Nullable.Compare(StartTimestamp, other.StartTimestamp);
            if (result != 0) return result;
            
            result = Nullable.Compare(EndTimestamp, other.EndTimestamp);
            if (result != 0) return result;
            
            result = Nullable.Compare(NextStartTimestamp, other.NextStartTimestamp);
            if (result != 0) return result;
            
            result = Nullable.Compare(LastStartTimestamp, other.LastStartTimestamp);
            return result;
        }
    }
}