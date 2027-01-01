using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities.SchoolGroups;

    public record PassSummary(int Total, int Passed)
    {
        public decimal Percent => Total == 0 ? 0 : Passed * 100m / Total;

        internal static PassSummary Of(IEnumerable<ClassManagement> classes)
        {
            var tables = classes.SelectMany(c => c.Members).SelectMany(m => m.Transcript.SubTables).ToList();
            return new(tables.Count, tables.Count(t => t.IsPassed));
        }
    }
