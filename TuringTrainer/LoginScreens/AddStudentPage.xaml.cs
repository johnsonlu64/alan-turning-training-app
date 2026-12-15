using TuringTrainer.Models;
using TuringTrainer.Services;
using TuringTrainer.Services.Repositories;

namespace TuringTrainer;

public partial class AddStudentPage : ContentPage
{
    private readonly IClassRepository _classRepository = new ClassRepository();
    private readonly StudentImportService _studentImport = new();
    private readonly AthleteProvisioningService _athleteProvisioning = new();
    private List<AthleteImportRow> _pendingRows = new();

    public AddStudentPage() => InitializeComponent();

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            if (!Guid.TryParse(Database.getClient().Auth.CurrentUser?.Id, out var coachId))
            {
                PreviewLabel.Text = "Please sign in as a coach before adding athletes.";
                return;
            }

            await _classRepository.SelectClassesByCoachAsync(coachId);
            ClassPicker.Items.Clear();
            foreach (var schoolClass in _classRepository.Classes)
                ClassPicker.Items.Add(schoolClass.Name);
        }
        catch (Exception ex)
        {
            PreviewLabel.Text = "Could not load your classes: " + ex.Message;
        }
    }

    private void OnPreviewClicked(object? sender, EventArgs e)
    {
        if (_pendingRows.Count == 0)
        {
            var row = new AthleteImportRow
            {
                Email = EmailEntry.Text?.Trim() ?? "",
                Password = PasswordEntry.Text ?? "",
                FirstName = FirstNameEntry.Text?.Trim() ?? "",
                MiddleInitial = MiddleInitialEntry.Text?.Trim() ?? "",
                LastName = LastNameEntry.Text?.Trim() ?? "",
                ClassName = ClassPicker.SelectedIndex >= 0 ? ClassPicker.Items[ClassPicker.SelectedIndex] : "",
                SportName = SportEntry.Text?.Trim() ?? "",
                BodyWeight = ParseDecimal(BodyWeightEntry.Text),
                BackSquat = ParseDecimal(BackSquatEntry.Text),
                BenchPress = ParseDecimal(BenchPressEntry.Text),
                Deadlift = ParseDecimal(DeadliftEntry.Text)
            };
            _pendingRows = _studentImport.ValidateRows(new[] { row });
        }
        ShowPreview(_pendingRows);
    }

    private void ShowPreview(IEnumerable<AthleteImportRow> rows)
    {
        var list = rows.ToList();
        var valid = list.Count(row => row.IsValid);
        var lines = list.Select(row =>
            $"{(row.IsValid ? "Valid" : "Invalid")}: {row.Email} | {row.FirstName} {row.LastName} | {row.ClassName} / {row.SportName}" +
            (row.IsValid ? "" : $" ({row.ValidationMessage})"));
        PreviewLabel.Text = $"{valid} valid of {list.Count} athlete(s).\nTemporary passwords are hidden.\n" + string.Join("\n", lines);
    }

    private async void OnUploadExcelClicked(object? sender, EventArgs e)
    {
        try
        {
            var file = await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = "Choose an Excel workbook (.xlsx)" });
            if (file == null) return;
            if (!Path.GetExtension(file.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                PreviewLabel.Text = "Please select an .xlsx workbook.";
                return;
            }

            using var stream = await file.OpenReadAsync();
            using var buffer = new MemoryStream();
            await stream.CopyToAsync(buffer);
            if (buffer.Length > 10 * 1024 * 1024)
            {
                PreviewLabel.Text = "Please choose a workbook smaller than 10 MB.";
                return;
            }

            buffer.Position = 0;
            _pendingRows = _studentImport.ValidateRows(_studentImport.ReadExcelRows(buffer));
            ImportFileLabel.Text = file.FileName;
            RemoveFileButton.IsVisible = true;
            ShowPreview(_pendingRows);
        }
        catch (Exception ex)
        {
            PreviewLabel.Text = "This workbook could not be imported: " + ex.Message;
        }
    }

    private void OnRemoveFileClicked(object? sender, EventArgs e)
    {
        _pendingRows.Clear();
        ImportFileLabel.Text = "No workbook selected";
        RemoveFileButton.IsVisible = false;
        PreviewLabel.Text = "The workbook was removed. Complete the form or choose another workbook.";
    }

    private void OnClearAthleteDetailsClicked(object? sender, EventArgs e)
    {
        ClassPicker.SelectedIndex = -1;
        EmailEntry.Text = string.Empty;
        PasswordEntry.Text = string.Empty;
        FirstNameEntry.Text = string.Empty;
        MiddleInitialEntry.Text = string.Empty;
        LastNameEntry.Text = string.Empty;
        SportEntry.Text = string.Empty;
        BodyWeightEntry.Text = string.Empty;
        BackSquatEntry.Text = string.Empty;
        BenchPressEntry.Text = string.Empty;
        DeadliftEntry.Text = string.Empty;

        if (_pendingRows.Count == 0)
            PreviewLabel.Text = "Athlete details cleared. Complete the form or choose an Excel workbook.";
    }

    private async void OnConfirmAddAthletesClicked(object? sender, EventArgs e)
    {
        if (_pendingRows.Count == 0)
        {
            OnPreviewClicked(sender, e);
            return;
        }

        var validRows = _pendingRows.Where(row => row.IsValid).ToList();
        if (validRows.Count == 0)
        {
            PreviewLabel.Text = "There are no valid athletes to add.";
            return;
        }

        try
        {
            var result = await _athleteProvisioning.ImportAsync(validRows);
            var succeeded = result.Results.Count(row => row.Success);
            var failed = result.Results.Count - succeeded;
            PreviewLabel.Text = $"Completed: {succeeded} added, {failed} failed." +
                (failed == 0 ? "" : "\n" + string.Join("\n", result.Results.Where(row => !row.Success).Select(row => $"Failed: {row.Email} ({row.Error})")));
            if (failed == 0) _pendingRows.Clear();
        }
        catch (Exception ex)
        {
            PreviewLabel.Text = "The import could not be completed: " + ex.Message;
        }
    }

    private void OnInputChanged(object? sender, EventArgs e)
    {
        if (_pendingRows.Count == 0)
            PreviewLabel.Text = "Review the information, then select Preview.";
    }

    private async void OnBackClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync("..");

    private static decimal ParseDecimal(string? value) => decimal.TryParse(value, out var result) ? result : 0;
}
