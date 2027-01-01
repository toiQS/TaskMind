using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities.CompanyGroups;

    public class InterviewSlot : EntityBase
    {
        public Guid InterviewId { get; private set; }
        public DateTime StartsAtUtc { get; private set; }

        private InterviewSlot() { }

        internal static InterviewSlot Create(Guid interviewId, DateTime startsAtUtc) =>
            new() { InterviewId = interviewId, StartsAtUtc = startsAtUtc };
    }
