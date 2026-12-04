using System.Collections.ObjectModel;

namespace TaskMind.Apps.Models.Companies;

public static class CompanyStudentNominationStore
{
    public static ObservableCollection<CompanyStudentNomination> Nominations { get; } = [];

    public static void ResetPreviewSession() => Nominations.Clear();
}
