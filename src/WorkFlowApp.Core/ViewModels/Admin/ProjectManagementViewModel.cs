using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.Services.Interfaces;
using WorkFlowApp.Core.ViewModels.Base;

namespace WorkFlowApp.Core.ViewModels.Admin;

public partial class ProjectManagementViewModel : BaseViewModel
{
    private readonly IProjectService _projectService;

    public ProjectManagementViewModel(IProjectService projectService)
    {
        _projectService = projectService;
        BindTitle("Page_ProjectManagement");
    }

    public ObservableCollection<Project> Projects { get; } = new();

    [ObservableProperty] private bool    _showArchivedProjects;
    [ObservableProperty] private bool    _showAddForm;

    // Add project form fields
    [ObservableProperty] private string _newName        = string.Empty;
    [ObservableProperty] private string _newClient      = string.Empty;
    [ObservableProperty] private string _newConsultant  = string.Empty;
    [ObservableProperty] private string _newContractor  = string.Empty;
    [ObservableProperty] private string _newLocation    = string.Empty;
    [ObservableProperty] private string _nameError      = string.Empty;

    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunSafeAsync(async () =>
        {
            var list = ShowArchivedProjects
                ? await _projectService.GetAllProjectsAsync()
                : await _projectService.GetActiveProjectsAsync();

            Projects.Clear();
            foreach (var p in list) Projects.Add(p);
        }, "Loading projects...");
    }

    [RelayCommand]
    private void ToggleAddForm() => ShowAddForm = !ShowAddForm;

    private bool CanAdd => !string.IsNullOrWhiteSpace(NewName) && !IsBusy;

    [RelayCommand(CanExecute = nameof(CanAdd))]
    private async Task AddProjectAsync()
    {
        NameError = string.Empty;
        if (string.IsNullOrWhiteSpace(NewName)) { NameError = "Name is required."; return; }

        await RunSafeAsync(async () =>
        {
            var project = new Project
            {
                Name       = NewName.Trim(),
                Client     = NewClient.Trim(),
                Consultant = NewConsultant.Trim(),
                Contractor = NewContractor.Trim(),
                Location   = NewLocation.Trim(),
            };
            await _projectService.CreateProjectAsync(project);
            SuccessMessage  = $"Project '{project.Name}' created.";
            ShowAddForm     = false;
            ResetAddForm();
            await LoadAsync();
        }, "Creating project...");
    }

    [RelayCommand]
    private async Task ArchiveAsync(Guid projectId)
    {
        await RunSafeAsync(async () =>
        {
            await _projectService.ArchiveProjectAsync(projectId);
            await LoadAsync();
        }, "Archiving...");
    }

    private void ResetAddForm()
    {
        NewName = NewClient = NewConsultant = NewContractor = NewLocation = string.Empty;
    }

    partial void OnShowArchivedProjectsChanged(bool value) => _ = LoadAsync();

    public override async Task InitializeAsync(object? parameter = null) => await LoadAsync();
}
