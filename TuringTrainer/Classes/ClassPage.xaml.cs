using System.Collections.ObjectModel;
using TuringTrainer.BusinessLogic;
using TuringTrainer.Models;
using TuringTrainer.Services.Repositories;

namespace TuringTrainer;

[QueryProperty(nameof(SelectedClassId), "classId")]
[QueryProperty(nameof(ClassName), "className")]
public partial class ClassPage : ContentPage, IQueryAttributable
{
    private readonly ISportService _sportService;
    private readonly IClassStudentService _classStudentService;
    private readonly IRoutineService _routineService;
    private readonly IClassRepository _classRepository;
    private bool _loaded;

    private readonly ObservableCollection<Models.User> _allMembers = new();
    public ObservableCollection<Models.User> FilteredMembers { get; } = new();

    private string _selectedClassId = string.Empty;
    public string SelectedClassId
    {
        get => _selectedClassId;
        set => _selectedClassId = value;
    }

    private string _className = string.Empty;
    public string ClassName
    {
        get => _className;
        set => _className = value;
    }

    public ClassPage()
    {
        InitializeComponent();

        _sportService = new SportService(new SportRepository());
        _classStudentService = new ClassStudentService(new ClassStudentRepository());
        _routineService = new RoutineService(new RoutineRepository());
        _classRepository = new ClassRepository();
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("classId", out object? idValue) && idValue != null)
        {
            SelectedClassId = idValue.ToString() ?? string.Empty;
        }

        if (query.TryGetValue("className", out object? nameValue) && nameValue != null)
        {
            ClassName = Uri.UnescapeDataString(nameValue.ToString() ?? string.Empty);
        }

        _ = LoadOnceAsync();
    }

    private bool HasValidClassId => Guid.TryParse(SelectedClassId, out _);

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await LoadOnceAsync();
    }

    private async Task LoadOnceAsync()
    {
        if (_loaded || !HasValidClassId)
        {
            return;
        }

        _loaded = true;

        try
        {
            await LoadAsync();
        }
        catch (Exception ex)
        {
            _loaded = false;
            await DisplayAlert("Error", $"Could not load class data: {ex.Message}", "OK");
        }
    }

    private async Task LoadAsync()
    {
        ClassNameLabel.Text = ClassName ?? "Class";

        await Task.WhenAll(
            _sportService.SelectAllSportsByClass(SelectedClassId),
            _classStudentService.GetStudentsInClass(SelectedClassId),
            _routineService.GetRoutinesInClass(SelectedClassId));

        SportsList.ItemsSource = _sportService.Sports;

        _allMembers.Clear();
        foreach (Models.User member in _classStudentService.ClassMembers.OrderBy(m => m.LastName))
            _allMembers.Add(member);

        MembersList.ItemsSource = FilteredMembers;
        ApplyFilter();

        RefreshRoutineList();

        ShowSports();
    }

    private void RefreshRoutineList()
    {
        var displayRoutines = new List<Pages.Routine>();
        int position = 1;
        foreach (Models.Routine routine in _routineService.ClassRoutines)
        {
            displayRoutines.Add(new Pages.Routine
            {
                Id = routine.RoutineId.ToString(),
                Index = position.ToString("00"),
                Title = routine.Name,
            });
            position++;
        }

        RoutinesList.ItemsSource = displayRoutines;
    }

    private async Task ReloadRoutinesAsync()
    {
        await _routineService.GetRoutinesInClass(SelectedClassId);
        RefreshRoutineList();
    }

    private async void OnMemberClicked(object sender, EventArgs e)
    {
        var clickedElement = sender as VisualElement;
        if (clickedElement == null) return;

        var member = clickedElement.BindingContext as Models.User;
        if (member == null) return;

        await Shell.Current.GoToAsync($"{nameof(MetricsPage)}?userId={member.UserId}");
    }

    private void OnMemberSearchTextChanged(object? sender, TextChangedEventArgs e) => ApplyFilter();

    private void ApplyFilter()
    {
        string search = MemberSearchBar.Text ?? "";
        FilteredMembers.Clear();
        foreach (Models.User member in _allMembers)
        {
            string fullName = member.FirstName + " " + member.LastName;
            if (fullName.Contains(search, StringComparison.OrdinalIgnoreCase))
                FilteredMembers.Add(member);
        }
    }

    private void OnSportsTabClicked(object? sender, EventArgs e)
    {
        ShowSports();
    }

    private void OnRoutinesTabClicked(object? sender, EventArgs e)
    {
        ShowRoutines();
    }

    private void OnMembersTabClicked(object? sender, EventArgs e)
    {
        ShowMembers();
    }

    private void ShowSports()
    {
        SportsTab.BackgroundColor = ResourceColor("AccentTint", Colors.Gray);
        SportsTab.TextColor = ResourceColor("TextAccent", Colors.White);
        RoutinesTab.BackgroundColor = Colors.Transparent;
        RoutinesTab.TextColor = ResourceColor("TextMuted", Colors.Gray);
        MembersTab.BackgroundColor = Colors.Transparent;
        MembersTab.TextColor = ResourceColor("TextMuted", Colors.Gray);

        SportsList.IsVisible = true;
        RoutinesList.IsVisible = false;
        MembersList.IsVisible = false;
        MemberSearchContainer.IsVisible = false;
        SportsActionBar.IsVisible = true;
        AddRoutineButton.IsVisible = false;
    }

    private void ShowRoutines()
    {
        SportsTab.BackgroundColor = Colors.Transparent;
        SportsTab.TextColor = ResourceColor("TextMuted", Colors.Gray);
        RoutinesTab.BackgroundColor = ResourceColor("AccentTint", Colors.Gray);
        RoutinesTab.TextColor = ResourceColor("TextAccent", Colors.White);
        MembersTab.BackgroundColor = Colors.Transparent;
        MembersTab.TextColor = ResourceColor("TextMuted", Colors.Gray);

        SportsList.IsVisible = false;
        RoutinesList.IsVisible = true;
        MembersList.IsVisible = false;
        MemberSearchContainer.IsVisible = false;
        SportsActionBar.IsVisible = false;
        AddRoutineButton.IsVisible = true;
    }

    private void ShowMembers()
    {
        SportsTab.BackgroundColor = Colors.Transparent;
        SportsTab.TextColor = ResourceColor("TextMuted", Colors.Gray);
        RoutinesTab.BackgroundColor = Colors.Transparent;
        RoutinesTab.TextColor = ResourceColor("TextMuted", Colors.Gray);

        MembersTab.BackgroundColor = ResourceColor("AccentTint", Colors.Gray);
        MembersTab.TextColor = ResourceColor("TextAccent", Colors.White);

        SportsList.IsVisible = false;
        RoutinesList.IsVisible = false;
        MembersList.IsVisible = true;
        MemberSearchContainer.IsVisible = true;
        SportsActionBar.IsVisible = false;
        AddRoutineButton.IsVisible = false;
    }

    private static Color ResourceColor(string key, Color fallback)
    {
        if (Application.Current?.Resources.TryGetValue(key, out object value) == true && value is Color color)
        {
            return color;
        }

        return fallback;
    }

    private async void OnRoutineRowTapped(object? sender, TappedEventArgs e)
    {
        Pages.Routine? routine = (sender as VisualElement)?.BindingContext as Pages.Routine;
        if (routine == null)
            return;

        await Shell.Current.GoToAsync($"{nameof(Pages.RoutineBuilderPage)}?routineId={routine.Id}&routineName={Uri.EscapeDataString(routine.Title ?? string.Empty)}");
    }

    private async void OnEditClassClicked(object? sender, EventArgs e)
    {
        if (!HasValidClassId)
            return;

        string? name = await DisplayPromptAsync("Rename Class", "Class name", "Save", "Cancel", "Class name", 80, Keyboard.Text, ClassName);
        if (name is null)
            return;

        name = name.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            await DisplayAlertAsync("Error", "Class name cannot be empty.", "OK");
            return;
        }

        ClassError result = await _classRepository.UpdateClassAsync(Guid.Parse(SelectedClassId), name);
        if (result != ClassError.NoError)
        {
            await DisplayAlertAsync("Error", "The class name could not be saved.", "OK");
            return;
        }

        ClassName = name;
        ClassNameLabel.Text = name;
    }

    private async void OnDeleteClassClicked(object? sender, EventArgs e)
    {
        if (!HasValidClassId)
            return;

        string className = ClassName ?? "this class";

        string? typedName = await DisplayPromptAsync(
            "Delete Class",
            $"Type \"{className}\" to confirm. This also deletes its sports, routines and athlete enrollments.",
            "Delete",
            "Cancel",
            "Class name",
            80,
            Keyboard.Text,
            string.Empty);
        if (typedName is null)
            return;

        if (!string.Equals(typedName.Trim(), className, StringComparison.OrdinalIgnoreCase))
        {
            await DisplayAlertAsync(
                "Not Deleted",
                "The name did not match. The class was not deleted.",
                "OK");
            return;
        }

        ClassError result = await _classRepository.DeleteClassAsync(Guid.Parse(SelectedClassId));
        if (result == ClassError.ReferencedByGroup)
        {
            await DisplayAlertAsync("Error",
                "This class is still used by a group. Delete the group first and try again.", "OK");
            return;
        }

        if (result != ClassError.NoError)
        {
            await DisplayAlertAsync("Error",
                "The class could not be deleted. Try again.", "OK");
            return;
        }

        await Shell.Current.GoToAsync("..");
    }

    private async void OnAddSportClicked(object? sender, EventArgs e)
    {
        if (!HasValidClassId)
            return;

        string name = AddSportEntry.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name))
        {
            await DisplayAlertAsync("Name Required", "Enter a name for the sport.", "OK");
            return;
        }

        Models.Sport sport = new Models.Sport(Guid.NewGuid(), name)
        {
            ClassId = Guid.Parse(SelectedClassId)
        };

        SportAdditionError result = await _sportService.InsertSport(sport);
        if (result != SportAdditionError.NoError)
        {
            await DisplayAlertAsync("Could Not Add Sport", MessageFor(result), "OK");
            return;
        }

        AddSportEntry.Text = string.Empty;
        await _sportService.SelectAllSportsByClass(SelectedClassId);
    }

    private async void OnEditSportClicked(object? sender, EventArgs e)
    {
        Models.Sport? sport = (sender as Button)?.CommandParameter as Models.Sport;
        if (sport == null)
            return;

        string? name = await DisplayPromptAsync("Rename Sport", "Sport name", "Save", "Cancel", "Sport name", 80, Keyboard.Text, sport.Name);
        if (name is null)
            return;

        name = name.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            await DisplayAlertAsync("Error", "Sport name cannot be empty.", "OK");
            return;
        }

        SportEditError result = await _sportService.UpdateSport(sport, name);
        if (result != SportEditError.NoError)
        {
            await DisplayAlertAsync("Could Not Update Sport", MessageFor(result), "OK");
            return;
        }

        await _sportService.SelectAllSportsByClass(SelectedClassId);
    }

    private async void OnDeleteSportClicked(object? sender, EventArgs e)
    {
        Models.Sport? sport = (sender as Button)?.CommandParameter as Models.Sport;
        if (sport == null)
            return;

        bool confirm = await DisplayAlertAsync("Delete Sport", $"Delete \"{sport.Name}\"?", "Delete", "Cancel");
        if (!confirm)
            return;

        SportDeletionError result = await _sportService.DeleteSport(sport);
        if (result != SportDeletionError.NoError)
        {
            await DisplayAlertAsync("Could Not Delete Sport", MessageFor(result), "OK");
            return;
        }

        await _sportService.SelectAllSportsByClass(SelectedClassId);
    }

    private async void OnAddRoutineClicked(object? sender, EventArgs e)
    {
        if (!HasValidClassId)
            return;

        string? name = await DisplayPromptAsync("New Routine", "Routine name", "Create", "Cancel", "Routine name", 80, Keyboard.Text, string.Empty);
        if (name is null)
            return;

        name = name.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            await DisplayAlertAsync("Name Required", "Enter a name for the routine.", "OK");
            return;
        }

        Models.Routine routine = new Models.Routine(Guid.NewGuid(), Guid.Parse(SelectedClassId), name);
        RoutinePersistenceError result = await _routineService.InsertRoutine(routine);
        if (result != RoutinePersistenceError.NoError)
        {
            await DisplayAlertAsync("Could Not Create Routine", "The routine could not be saved. Try again.", "OK");
            return;
        }

        await ReloadRoutinesAsync();
    }

    private async void OnEditRoutineClicked(object? sender, EventArgs e)
    {
        if (!Guid.TryParse((sender as Button)?.CommandParameter as string, out Guid routineId))
            return;

        Models.Routine? routine = _routineService.ClassRoutines.FirstOrDefault(row => row.RoutineId == routineId);
        if (routine == null)
            return;

        string? name = await DisplayPromptAsync("Rename Routine", "Routine name", "Save", "Cancel", "Routine name", 80, Keyboard.Text, routine.Name);
        if (name is null)
            return;

        name = name.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            await DisplayAlertAsync("Error", "Routine name cannot be empty.", "OK");
            return;
        }

        RoutinePersistenceError result = await _routineService.UpdateRoutineName(routineId, name);
        if (result != RoutinePersistenceError.NoError)
        {
            await DisplayAlertAsync("Could Not Update Routine", "The routine name could not be saved.", "OK");
            return;
        }

        await ReloadRoutinesAsync();
    }

    private async void OnDeleteRoutineClicked(object? sender, EventArgs e)
    {
        if (!Guid.TryParse((sender as Button)?.CommandParameter as string, out Guid routineId))
            return;

        Models.Routine? routine = _routineService.ClassRoutines.FirstOrDefault(row => row.RoutineId == routineId);

        string routineName = routine?.Name ?? "this routine";

        string? typedName = await DisplayPromptAsync(
            "Delete Routine",
            $"Type \"{routineName}\" to confirm. This also deletes its exercises.",
            "Delete",
            "Cancel",
            "Routine name",
            80,
            Keyboard.Text,
            string.Empty);
        if (typedName is null)
            return;

        if (!string.Equals(typedName.Trim(), routineName, StringComparison.OrdinalIgnoreCase))
        {
            await DisplayAlertAsync(
                "Not Deleted",
                "The name did not match. The routine was not deleted.",
                "OK");
            return;
        }

        RoutinePersistenceError result = await _routineService.DeleteRoutine(routineId);
        if (result != RoutinePersistenceError.NoError)
        {
            await DisplayAlertAsync("Could Not Delete Routine", "The routine could not be deleted. Try again.", "OK");
            return;
        }

        await ReloadRoutinesAsync();
    }

    private static string MessageFor(SportAdditionError error)
    {
        return error switch
        {
            SportAdditionError.InvalidName => "The sport name is not valid.",
            SportAdditionError.SportAlreadyExists => "That sport already exists.",
            _ => "The sport could not be saved. Try again.",
        };
    }

    private static string MessageFor(SportEditError error)
    {
        return error switch
        {
            SportEditError.SportNotFound => "That sport no longer exists.",
            SportEditError.InvalidFieldError => "The sport name is not valid.",
            _ => "The sport could not be updated. Try again.",
        };
    }

    private static string MessageFor(SportDeletionError error)
    {
        return error switch
        {
            SportDeletionError.SportNotFound => "That sport no longer exists.",
            _ => "The sport could not be deleted. Remove any groups that still use it and try again.",
        };
    }
}
