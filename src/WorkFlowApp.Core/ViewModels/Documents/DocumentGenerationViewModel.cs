using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.Services.Interfaces;
using WorkFlowApp.Core.ViewModels.Base;

namespace WorkFlowApp.Core.ViewModels.Documents;

public partial class DocumentGenerationViewModel : BaseViewModel
{
    private readonly IDocumentService _documentService;

    public DocumentGenerationViewModel(IDocumentService documentService)
    {
        _documentService = documentService;
        BindTitle("Page_GenerateDocument");
    }

    // ─── Input ────────────────────────────────────────────────────────────
    [ObservableProperty] private InspectionRequest? _request;
    [ObservableProperty] private DocumentTemplate?  _template;

    // ─── Progress stepper ─────────────────────────────────────────────────
    [ObservableProperty] private int    _currentStep;       // 0-4
    [ObservableProperty] private string _stepLabel = string.Empty;
    [ObservableProperty] private bool   _isComplete;
    [ObservableProperty] private bool   _isFailed;

    private static readonly string[] Steps =
    [
        "Downloading template...",
        "Generating DOCX...",
        "Converting to PDF...",
        "Uploading to storage...",
        "Done"
    ];

    // ─── Output ───────────────────────────────────────────────────────────
    [ObservableProperty] private string? _docxLocalPath;
    [ObservableProperty] private string? _pdfLocalPath;
    [ObservableProperty] private string? _docxUrl;
    [ObservableProperty] private string? _pdfUrl;

    // ─── Commands ─────────────────────────────────────────────────────────

    [RelayCommand]
    private async Task GenerateAsync()
    {
        if (Request is null || Template is null) return;

        IsFailed   = false;
        IsComplete = false;
        CurrentStep = 0;

        await RunSafeAsync(async () =>
        {
            var progress = new Progress<int>(step =>
            {
                CurrentStep = step;
                StepLabel   = Steps[step];
            });

            var result = await _documentService.GenerateAsync(Request, Template, progress);

            DocxLocalPath = result.LocalDocxPath;
            PdfLocalPath  = result.LocalPdfPath;
            DocxUrl       = result.DocxUrl;
            PdfUrl        = result.PdfUrl;

            CurrentStep = Steps.Length - 1;
            StepLabel   = Steps[^1];
            IsComplete  = true;
            SuccessMessage = "Document generated successfully.";
        }, string.Empty);

        if (HasError) IsFailed = true;
    }

    /// <summary>Raised when the user requests to open a local DOCX. View handles Launcher.</summary>
    public event EventHandler<string>? OpenDocxRequested;

    [RelayCommand]
    private void OpenDocx()
    {
        if (!string.IsNullOrEmpty(DocxLocalPath))
            OpenDocxRequested?.Invoke(this, DocxLocalPath);
    }

    /// <summary>Raised when the user requests to open a local PDF. View handles Launcher.</summary>
    public event EventHandler<string>? OpenPdfRequested;

    [RelayCommand]
    private void OpenPdf()
    {
        if (!string.IsNullOrEmpty(PdfLocalPath))
            OpenPdfRequested?.Invoke(this, PdfLocalPath);
    }

    public override async Task InitializeAsync(object? parameter = null)
    {
        if (parameter is (InspectionRequest req, DocumentTemplate tmpl))
        {
            Request  = req;
            Template = tmpl;
            await GenerateAsync();
        }
    }
}
