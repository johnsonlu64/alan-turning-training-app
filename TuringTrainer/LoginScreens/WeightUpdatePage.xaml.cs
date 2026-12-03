using System.Globalization;
using TuringTrainer.BusinessLogic;
using TuringTrainer.LeaderBoard;

namespace TuringTrainer;

public partial class WeightUpdatePage : ContentPage
{
    private readonly LeaderboardService _service = new();
    private LeaderboardOptions _options = new();
    private LeaderboardChoice? _selectedSport;
    private bool _loading;

    public WeightUpdatePage() => InitializeComponent();

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (ClassPicker.ItemsSource == null) await LoadOptionsAsync();
    }

    private async Task LoadOptionsAsync()
    {
        SetLoading(true);
        try
        {
            _options = await _service.GetOptionsAsync();
            ClassPicker.ItemsSource = _options.Classes.OrderBy(x => x.Name).ToList();
            StatusLabel.Text = _options.Classes.Count == 0 ? "No classes available for this coach account." : "Select a class.";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            StatusLabel.Text = "Could not load classes. Please try again.";
        }
        finally { SetLoading(false); }
    }

    private void OnClassChanged(object? sender, EventArgs e)
    {
        AthletesList.ItemsSource = null;
        _selectedSport = null;
        if (ClassPicker.SelectedItem is not LeaderboardChoice selectedClass)
        {
            SportPicker.ItemsSource = null;
            SportPicker.IsEnabled = false;
            StatusLabel.Text = "Select a class.";
            return;
        }

        var sports = _options.Groups.Where(x => x.ClassId == selectedClass.Id).OrderBy(x => x.Name).ToList();
        SportPicker.ItemsSource = sports;
        SportPicker.IsEnabled = sports.Count > 0;
        StatusLabel.Text = sports.Count == 0 ? "No sports found for this class." : "Select a sport.";
    }

    private async void OnSportChanged(object? sender, EventArgs e)
    {
        AthletesList.ItemsSource = null;
        _selectedSport = SportPicker.SelectedItem as LeaderboardChoice;
        if (_selectedSport == null || ClassPicker.SelectedItem is not LeaderboardChoice selectedClass)
        {
            StatusLabel.Text = "Select a sport.";
            return;
        }

        var exercise = _options.Exercises.Where(x => x.GroupId == _selectedSport.Id).OrderBy(x => x.Name).FirstOrDefault();
        if (exercise == null)
        {
            StatusLabel.Text = "No exercise is assigned to this sport yet.";
            return;
        }

        SetLoading(true);
        try
        {
            var rows = await _service.GetRowsAsync(selectedClass.Id, _selectedSport.Id, exercise.Id);
            AthletesList.ItemsSource = rows.OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase).Select(x => new WeightUpdateModel
            {
                AthleteId = x.AthleteId,
                Name = x.Name,
                CurrentWeightInput = x.CurrentWeightLb?.ToString("0.###", CultureInfo.CurrentCulture) ?? string.Empty
            }).ToList();
            StatusLabel.Text = rows.Count == 0 ? "No athletes found." : $"{rows.Count} athletes · Alphabetical order";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            StatusLabel.Text = "Could not load athletes. Please try again.";
        }
        finally { SetLoading(false); }
    }

    private async void OnSaveWeightClicked(object? sender, EventArgs e)
    {
        if (_loading || sender is not Button { BindingContext: WeightUpdateModel row } || _selectedSport == null || ClassPicker.SelectedItem is not LeaderboardChoice selectedClass)
            return;

        if (!decimal.TryParse(row.CurrentWeightInput, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite, CultureInfo.CurrentCulture, out var weight) || weight <= 0 || weight > 1500)
        {
            await DisplayAlert("Invalid weight", "Enter a number greater than 0 and no more than 1500 lb.", "OK");
            return;
        }

        var exercise = _options.Exercises.Where(x => x.GroupId == _selectedSport.Id).OrderBy(x => x.Name).FirstOrDefault();
        if (exercise == null) return;

        SetLoading(true);
        try
        {
            await _service.SaveAsync(selectedClass.Id, _selectedSport.Id, row.AthleteId, exercise.Id, "current_weight", weight);
            StatusLabel.Text = $"Saved {row.Name}'s current weight.";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            await DisplayAlert("Could not save", "Check your connection and coach permissions.", "OK");
        }
        finally { SetLoading(false); }
    }

    private void SetLoading(bool value)
    {
        _loading = value;
        LoadingIndicator.IsVisible = value;
        LoadingIndicator.IsRunning = value;
        ClassPicker.IsEnabled = !value && ClassPicker.ItemsSource != null;
        SportPicker.IsEnabled = !value && SportPicker.ItemsSource?.Count > 0;
    }

    private async void OnBackClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync("..");
}
