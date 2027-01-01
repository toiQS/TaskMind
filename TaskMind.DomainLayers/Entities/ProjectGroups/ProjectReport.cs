using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ProjectGroups;

    public class ProjectReport : EntityBase
    {
        public Guid PublicationId { get; private set; }
        public Guid ReporterUserId { get; private set; }
        public ProjectReportReason Reason { get; private set; }
        public string Detail { get; private set; } = string.Empty;
        /// <summary>null là đang chờ xử lý.</summary>
        public bool? IsUpheld { get; private set; }

        private ProjectReport() { }

        internal static ProjectReport Create(Guid publicationId, Guid reporterId, ProjectReportReason reason,
            string detail) =>
            new() { PublicationId = publicationId, ReporterUserId = reporterId, Reason = reason, Detail = detail };

        internal void Resolve(bool upheld) { IsUpheld = upheld; MarkUpdated(); }
    }
