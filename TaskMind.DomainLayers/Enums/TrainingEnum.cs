using System;
using System.Collections.Generic;
using System.Text;

namespace TaskMind.DomainLayers.Enums
{
    public enum CourseStatus { Draft, PendingApproval, Open, Closed, Cancelled }

    public enum EnrollmentStatus { Enrolled, Learning, Passed, Failed }
}