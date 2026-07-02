using AcerosApp.Models;
using CommunityToolkit.Mvvm.Input;

namespace AcerosApp.PageModels
{
    public interface IProjectTaskPageModel
    {
        IAsyncRelayCommand<ProjectTask> NavigateToTaskCommand { get; }
        bool IsBusy { get; }
    }
}