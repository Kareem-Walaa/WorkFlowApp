using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.Services.Interfaces;
using WorkFlowApp.Core.ViewModels.Base;

namespace WorkFlowApp.Core.ViewModels.Admin;

public partial class IrTypeManagementViewModel : BaseViewModel
{
    private readonly IIrTypeService _irTypeService;

    public IrTypeManagementViewModel(IIrTypeService irTypeService)
    {
        _irTypeService = irTypeService;
        BindTitle("Page_IrTypeManagement");
    }

    public ObservableCollection<IrType> IrTypes { get; } = new();

    [ObservableProperty] private bool   _showAddForm;
    [ObservableProperty] private string _newName    = string.Empty;
    [ObservableProperty] private string _newNameAr  = string.Empty;
    [ObservableProperty] private string _newPrefix  = string.Empty;
    [ObservableProperty] private string _nameError  = string.Empty;
    [ObservableProperty] private string _prefixError = string.Empty;

    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunSafeAsync(async () =>
        {
            var types = await _irTypeService.GetAllIrTypesAsync();
            IrTypes.Clear();
            foreach (var t in types) IrTypes.Add(t);
        }, "Loading IR types...");
    }

    [RelayCommand]
    private void ToggleAddForm() => ShowAddForm = !ShowAddForm;

    private bool CanAdd => !string.IsNullOrWhiteSpace(NewName) && !string.IsNullOrWhiteSpace(NewPrefix) && !IsBusy;

    [RelayCommand(CanExecute = nameof(CanAdd))]
    private async Task AddIrTypeAsync()
    {
        NameError = PrefixError = string.Empty;
        bool valid = true;
        if (string.IsNullOrWhiteSpace(NewName))   { NameError   = "Name is required.";   valid = false; }
        if (string.IsNullOrWhiteSpace(NewPrefix))  { PrefixError = "Prefix is required."; valid = false; }
        if (!valid) return;

        await RunSafeAsync(async () =>
        {
            var irType = new IrType
            {
                Name   = NewName.Trim(),
                NameAr = NewNameAr.Trim(),
                Prefix = NewPrefix.Trim().ToUpperInvariant(),
            };
            await _irTypeService.CreateIrTypeAsync(irType);
            SuccessMessage = $"IR Type '{irType.Name}' created.";
            ShowAddForm    = false;
            NewName = NewNameAr = NewPrefix = string.Empty;
            await LoadAsync();
        }, "Creating IR type...");
    }

    [RelayCommand]
    private async Task ToggleActiveAsync((Guid id, bool isActive) args)
    {
        await RunSafeAsync(async () =>
        {
            await _irTypeService.SetIrTypeActiveAsync(args.id, args.isActive);
            await LoadAsync();
        }, "Updating...");
    }

    public override async Task InitializeAsync(object? parameter = null) => await LoadAsync();
}
