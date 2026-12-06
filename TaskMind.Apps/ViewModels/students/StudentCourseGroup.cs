using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using TaskMind.Apps.Models;
using TaskMind.Apps.Models.Teachers;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Students;

public sealed class StudentCourseGroup(string title, IEnumerable<StudentSectionItem> courses)
{
    public string Title { get; } = title;
    public ObservableCollection<StudentSectionItem> Courses { get; } = new(
        courses.OrderBy(
            course => course.Title,
            StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("vi-VN"), ignoreCase: true)));
    public int CourseCount => Courses.Count;
    public string CourseCountLabel => $"{CourseCount} môn";
}

