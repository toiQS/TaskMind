using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using TaskMind.Apps.Models.Users;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Users;

public sealed class UserExperienceViewModel : ViewModelBase
{
    public UserExperienceViewModel()
    {
        Experiences = [];
        _ = LoadAsync();
    }

    public ObservableCollection<UserExperience> Experiences { get; }
    private string _dataNotice = "Đang tải kinh nghiệm từ API...";
    public string DataNotice
    {
        get => _dataNotice;
        private set => SetProperty(ref _dataNotice, value);
    }

    public sealed record ExperiencePage(IReadOnlyList<ExperienceResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record ExperienceResponse(Guid Id, string Title, string Organization, DateOnly StartedOn, DateOnly? EndedOn, string Description);

    private async Task LoadAsync()
    {
        try
        {
            var response = await ApiServices.Shared.GetAsync<ExperiencePage>("me/experiences?page=1&pageSize=50");
            if (!response.Succeeded || response.Data is null)
            {
                DataNotice = response.Message;
                return;
            }

            Experiences.Clear();
            foreach (var experience in response.Data.Items)
            {
                Experiences.Add(new UserExperience(
                    experience.Title,
                    experience.Organization,
                    "",
                    experience.StartedOn.ToString("MM/yyyy"),
                    experience.EndedOn?.ToString("MM/yyyy") ?? "nay",
                    experience.Description,
                    false));
            }
            DataNotice = "Kinh nghiệm được tải từ API. Loại mục học tập/làm việc và chức danh không có trong DTO.";
        }
        catch (HttpRequestException exception)
        {
            DataNotice = exception.Message;
        }
        catch (TaskCanceledException)
        {
            DataNotice = "Yêu cầu tải kinh nghiệm đã hết thời gian chờ.";
        }
    }
}

