using TuringTrainer.BusinessLogic;
using TuringTrainer.LeaderBoard;
using TuringTrainer.Models;
using TuringTrainer.Services.Repositories;
using TuringTrainer.Services;

namespace TuringTrainer;
//Name: Bakary

/*
    * Name : Bakary Ceesay
    * This is the code-behind file for the Homepage.xaml page.
    * It contains the logic for handling user interactions on the Homepage page.
    */

public partial class Homepage : ContentPage
{
    private readonly IClassRepository _classRepository = new ClassRepository();
    private readonly TuringTrainer.Services.StudentImportService _studentImport = new();
    private readonly IUserService _userService;
    private readonly AthleteProvisioningService _athleteProvisioning = new();
    private List<AthleteImportRow> _pendingRows = new();

    public Homepage()
    {
        _userService = new UserService(new UserRepository());
        
        InitializeComponent();
        BindableLayout.SetItemsSource(ClassListLayout, _classRepository.Classes);
        LoadActiveUser();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        try
        {
            if (!Guid.TryParse(_userService.CurrentUserId(), out Guid coachId) || coachId == Guid.Empty)
            {
                ClassCountLabel.Text = "Sign in to see your classes";
                return;
            }

            await _classRepository.SelectClassesByCoachAsync(coachId);

            ClassPicker.Items.Clear();
            foreach (Models.Class schoolClass in _classRepository.Classes)
            {
                ClassPicker.Items.Add(schoolClass.Name ?? string.Empty);
            }

            int totalClassCount = _classRepository.Classes.Count;
            ClassCountLabel.Text = $"{totalClassCount} {(totalClassCount == 1 ? "class" : "classes")}";
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Could not load classes: {ex.Message}", "OK");
        }
    }

    private async Task LoadActiveUser()
    {
        try
        {
            User? currentUser = await _userService.CurrentUser();

            

            if (currentUser != null)
            {
                ActiveUserIdLabel.Text = "Hello, " + currentUser.FirstName;
            }
            else
            {
                ActiveUserIdLabel.Text = "No session";
            }
        }
        catch
        {
            ActiveUserIdLabel.Text = "Not signed in";
        }
    }

    private async void OnClassTapped(object sender, TappedEventArgs e)
    {
        var selected = (sender as Element)?.BindingContext as Models.Class;
        if (selected == null) return;

        await Shell.Current.GoToAsync($"{nameof(ClassPage)}?classId={selected.ClassId}&className={Uri.EscapeDataString(selected.Name ?? string.Empty)}");
    }

    private async void OnAddClassClicked(object sender, EventArgs e)
    {
        // Open Add Class flow
        await Shell.Current.GoToAsync(nameof(AddClass));
    }

    private async void OnUpdateWeightsClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(WeightUpdatePage));
    }

    /// <summary>
    /// Opens the Add Student popup
    /// Author: Aaditya Bhanadari
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void OnAddStudentClicked(object sender, EventArgs e)
    {
        _ = Shell.Current.GoToAsync(nameof(AddStudentPage));
    }

    private void OnPreviewClicked(object? sender, EventArgs e)
    {
        if (_pendingRows.Count > 0)
        {
            ShowAthletePreview(_pendingRows);
            return;
        }

        var row = new AthleteImportRow
        {
            Email = StudentEmailEntry.Text?.Trim() ?? "",
            Password = StudentPasswordEntry.Text ?? "",
            FirstName = FirstNameEntry.Text?.Trim() ?? "",
            MiddleInitial = MiddleInitialEntry.Text?.Trim() ?? "",
            LastName = LastNameEntry.Text?.Trim() ?? "",
            ClassName = ClassPicker.SelectedIndex >= 0 ? ClassPicker.Items[ClassPicker.SelectedIndex] : "",
            SportName = SportEntry.Text?.Trim() ?? ""
        };
        row.BodyWeight = ParseDecimal(BodyWeightEntry.Text);
        row.BackSquat = ParseDecimal(BackSquatEntry.Text);
        row.BenchPress = ParseDecimal(BenchPressEntry.Text);
        row.Deadlift = ParseDecimal(DeadliftEntry.Text);
        _pendingRows = _studentImport.ValidateRows(new[] { row });
        ShowAthletePreview(_pendingRows);
    }

    private void ShowAthletePreview(IEnumerable<AthleteImportRow> rows)
    {
        var list = rows.ToList();
        int valid = list.Count(row => row.IsValid);
        var lines = list.Select(row =>
            $"{(row.IsValid ? "Valid" : "Invalid")}: {row.Email} | {row.FirstName} {row.LastName} | {row.ClassName} / {row.SportName}" +
            (row.IsValid ? "" : $" ({row.ValidationMessage})"));
        PreviewLabel.Text = $"{valid} valid of {list.Count} athlete(s).\n" +
            "Passwords are hidden and are never shown in the preview.\n" + string.Join("\n", lines);
    }

    private static decimal ParseDecimal(string? value) => decimal.TryParse(value, out var result) ? result : 0;

    private void ShowPreview(IEnumerable<string> emails)
    {
        if (ClassPicker.SelectedIndex == -1)
        {
            PreviewLabel.Text = "Please select a class.";
            return;
        }

        string selectedClassName =
            ClassPicker.Items[ClassPicker.SelectedIndex];

        List<string> results = _studentImport.Validate(emails);

        int validCount = 0;

        foreach (string result in results)
        {
            if (result.StartsWith("Valid: "))
            {
                validCount++;
            }
        }

        string details;

        if (results.Count == 0)
        {
            details = "Enter at least one email.";
        }
        else
        {
            details = string.Join("\n", results);
        }

        PreviewLabel.Text =
            selectedClassName + ": " + validCount + " valid email(s).\n" +
            "Preview only. No students were enrolled.\n" +
            details;
    }

    private async void OnUploadExcelClicked(object? sender, EventArgs e)
    {
        try
        {
            var file = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Choose an Excel workbook (.xlsx)"
            });

            if (file == null)
            {
                return;
            }

            string extension = Path.GetExtension(file.FileName);

            if (!extension.Equals(
                ".xlsx",
                StringComparison.OrdinalIgnoreCase))
            {
                PreviewLabel.Text = "Please select an .xlsx workbook.";
                return;
            }

            using var stream = await file.OpenReadAsync();
            using var buffer = new MemoryStream();

            byte[] chunk = new byte[81920];
            int count;

            while ((count = await stream.ReadAsync(chunk)) > 0)
            {
                if (buffer.Length + count > 10 * 1024 * 1024)
                {
                    PreviewLabel.Text =
                        "Please choose a workbook smaller than 10 MB.";

                    return;
                }

                await buffer.WriteAsync(chunk.AsMemory(0, count));
            }

            buffer.Position = 0;

            _pendingRows = _studentImport.ValidateRows(_studentImport.ReadExcelRows(buffer));
            StudentEmailEntry.Text = string.Join("\n", _pendingRows.Select(row => row.Email));
            ImportFileLabel.Text = file.FileName;
            ShowAthletePreview(_pendingRows);
        }
        catch (Exception)
        {
            PreviewLabel.Text =
                "Could not read the workbook. Use the required 11 columns and an .xlsx file under 10 MB with at most 5,000 rows.";
        }
    }

    private async void OnConfirmAddAthletesClicked(object? sender, EventArgs e)
    {
        if (_pendingRows.Count == 0)
        {
            PreviewLabel.Text = "Preview at least one athlete before confirming.";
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
            if (failed == 0)
                _pendingRows.Clear();
        }
        catch (Exception ex)
        {
            PreviewLabel.Text = "The import could not be completed: " + ex.Message;
        }
    }

    private void OnPreviewInputChanged(object? sender, EventArgs e)
    {
        if (PreviewLabel != null)
        {
            PreviewLabel.Text = "";
        }
    }

    private void CloseAddStudentPopup(object sender, EventArgs e)
    {
        AddStudentPopup.IsVisible = false;
    }

    private async void OnReportsClicked(object sender, EventArgs e)
    {
        // Open Reports page
        await Shell.Current.GoToAsync(nameof(Reports));
    }

    private void OnHomeClicked(object sender, EventArgs e)
    {
        // Navigate to Home page
    }

    private async void OnLeaderboardClicked(object sender, EventArgs e)
    {
        // Navigate to Leaderboard page
        await Shell.Current.GoToAsync(nameof(LeaderBoardPage), false);
    }
    private async void OnNotificationsClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(Pages.NotificationsPage), false);
    }

    private async void OnMetricsClicked(object sender, EventArgs e)
    {
        // Navigate to Metrics page
        await Shell.Current.GoToAsync(nameof(ClassesPage), false);
    }

    private async void OnSettingsClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("SettingsPage", false);
    }


}
