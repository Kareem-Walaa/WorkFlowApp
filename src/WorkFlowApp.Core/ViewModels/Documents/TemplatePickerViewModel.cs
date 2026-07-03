using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.Services.Interfaces;
using WorkFlowApp.Core.ViewModels.Base;

namespace WorkFlowApp.Core.ViewModels.Documents;

public partial class TemplatePickerViewModel : BaseViewModel
{
    private readonly ITemplateService _templateService;

    public TemplatePickerViewModel(ITemplateService templateService)
    {
        _templateService = templateService;
        BindTitle("Page_SelectTemplate");
    }

    public ObservableCollection<DocumentTemplate> Templates { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedTemplate))]
    private DocumentTemplate? _selectedTemplate;

    [ObservableProperty] private InspectionRequest? _request;
    [ObservableProperty] private bool _alreadyGenerated;

    public bool HasSelectedTemplate => SelectedTemplate is not null;

    public event EventHandler<(InspectionRequest request, DocumentTemplate template)>? GenerateRequested;

    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunSafeAsync(async () =>
        {
            var irTypeId = Request?.IrTypeId;
            var list = await _templateService.GetTemplatesForIrTypeAsync(irTypeId);
            Templates.Clear();
            foreach (var t in list) Templates.Add(t);
        }, "Loading templates...");
    }

    [RelayCommand(CanExecute = nameof(HasSelectedTemplate))]
    private void Generate()
    {
        if (Request is not null && SelectedTemplate is not null)
            GenerateRequested?.Invoke(this, (Request, SelectedTemplate));
    }

    public override async Task InitializeAsync(object? parameter = null)
    {
        if (parameter is (InspectionRequest req, bool alreadyGenerated))
        {
            Request          = req;
            AlreadyGenerated = alreadyGenerated;
        }
        else if (parameter is InspectionRequest r)
        {
            Request = r;
        }

        await LoadAsync();
    }
}
