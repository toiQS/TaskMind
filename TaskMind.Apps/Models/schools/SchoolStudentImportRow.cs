using System.Collections.ObjectModel;

namespace TaskMind.Apps.Models.Schools;

public sealed record SchoolStudentImportRow(
    int RowNumber,
    string StudentCode,
    string Name,
    string AcademicYear,
    string Cohort,
    string AssignedTeacher,
    string AdmissionStatus,
    string RegisteredCourses);

