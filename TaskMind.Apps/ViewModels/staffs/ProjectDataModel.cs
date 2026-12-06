using System;
using System.Collections.Generic;
using System.Text;

namespace TaskMind.Apps.ViewModels.staffs
{
    internal class ProjectDataModel
    {
        public Guid StaffId { get; set; }
        public string ProjectName { get; set; }
        public string PathDev { get; set; }
        public string PathTest { get; set; }
    }
}
