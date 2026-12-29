using System;
using System.Collections.Generic;
using System.Text;

namespace TaskMind.DomainLayers.Enums
{
    public enum SchoolRole
    {
        None, 
        Admin,
        Adviser,
        Lecturer,
        Student
    }
    public enum CompanyLevel
    {
        None,
        Intern,

        
    }

    public enum JobTitle
    {
        None,
        DepartmentManager,
        DeputyDepartmentManager,
        StaffMember
    }
    public enum RatingExam
    {
        // điểm cao nhất
        A,
        B,
        C,
        D,
        // False : rớt môn
        F
    }
}
