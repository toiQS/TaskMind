using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ChatGroups;

    public enum PartnerChatRequestStatus { Pending, Accepted, Rejected, Cancelled }
