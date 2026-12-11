using System.Collections.ObjectModel;
using System.Globalization;
using TuringTrainer.BusinessLogic;
using TuringTrainer.Models;
using TuringTrainer.Services;
using TuringTrainer.Services.Repositories;
//Name: Luke Johnson

namespace TuringTrainer.Pages;

[QueryProperty(nameof(SelectedRoutineId), "routineId")]
[QueryProperty(nameof(SelectedRoutineName), "routineName")]
public partial class RoutineBuilderPage : ContentPage, IQueryAttributable
{
    private string _selectedRoutineId = string.Empty;
    public string SelectedRoutineId
    {
        get => _selectedRoutineId;
        set => _selectedRoutineId = value;
    }

    private string _selectedRoutineName = string.Empty;
    public string SelectedRoutineName
    {
        get => _selectedRoutineName;
        set => _selectedRoutineName = value;
    }

    private readonly IExerciseService _exerciseService =
        new ExerciseService(new ExerciseRepository());

    private readonly IRoutineService _routineService;

    private readonly IUserService _userService =
        new UserService(new UserRepository());

    private readonly IOrganizationService _organizationService =
        new OrganizationService();

    private readonly IOrganizationAnchorExerciseService _anchorExerciseService =
        new OrganizationAnchorExerciseService();

    private readonly IOrganizationExerciseMetadataService _exerciseMetadataService =
        new OrganizationExerciseMetadataService(new OrganizationExerciseMetadataRepository());

    private readonly IPersonalRecordService _personalRecordService =
        new PersonalRecordService(new PersonalRecordRepository());

    private readonly IWeightSelectionService _weightSelectionService = new WeightSelectionService();


    private Models.Routine? _routine;
    private Guid _routineId;
    private bool _loadSucceeded;
    private bool _contextLoaded;
    private ObservableCollection<ExerciseInRoutine> _exercises = new();
    private ExerciseInRoutine? _selected;
    private bool _hasUnsavedChanges;
    private bool _exitPromptInProgress;
    private bool _suppressLeavePrompt;
    private bool _isSaving;
    private bool _isAdding;
    private AddExercisePage? _addExercisePage;
    private bool _syncingRest;
    private readonly Dictionary<Guid, OrganizationExerciseMetadata> _metadataByExercise = new();

    private static readonly List<string> RestChoices = new[] { "NONE" }
        .Concat(RestPrescriptions.All.Select(prescription => prescription.Label))
        .ToList();

    private Guid? _organizationId;
    private readonly Dictionary<Guid, Exercise> _exerciseById = new();
    private readonly Dictionary<Guid, double> _oneRepMaxByExercise = new();
    private readonly Dictionary<Guid, (Guid Parent, double Multiplier)> _derivedByExercise = new();
    private readonly List<OrganizationAnchorExercise> _anchorRows = new();
    private readonly List<(Guid? ExerciseId, string Label)> _anchorChoices = new();
    private bool _syncingAnchor;

    public RoutineBuilderPage()
    {
        InitializeComponent();
        _routineService = new RoutineService(new RoutineRepository(), _exerciseService);
        RestPicker.ItemsSource = RestChoices;

    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        string routineId = string.Empty;
        if (query.ContainsKey("routineId"))
            routineId = (string)query["routineId"];

        string routineName = string.Empty;
        if (query.ContainsKey("routineName"))
            routineName = Uri.UnescapeDataString((string)query["routineName"]);

        _ = ShowAsync(routineId, routineName);
    }

    private async Task ShowAsync(string routineId, string routineName)
    {
        _exercises = new ObservableCollection<ExerciseInRoutine>();
        _selected = null;
        _hasUnsavedChanges = false;

        Guid.TryParse(routineId, out _routineId);

        Models.Routine? loaded = _routineId == Guid.Empty ? null : await _routineService.GetRoutine(_routineId);
        _routine = loaded ?? new Models.Routine(_routineId, Guid.Empty, routineName);

        List<ExerciseInRoutine>? rows = await _routineService.LoadExercisesInRoutine(_routineId);
        await LoadContextAsync();

        if (rows == null)
        {
            _loadSucceeded = false;
            await DisplayAlertAsync("Load Failed",
                "Saved exercises could not be loaded. Changes were not saved.", "OK");
        }
        else
        {
            _loadSucceeded = true;
            _exercises = new ObservableCollection<ExerciseInRoutine>(rows);
        }

        ReorderExercises();

        ExerciseList.ItemsSource = _exercises;

        // The video buttons appear as soon as the links have been read.
        _ = ExerciseVideoService.AttachAsync(_exercises);

        RefreshHeader();
        RefreshSaveButton();

        if (_exercises.Count > 0)
            ExerciseList.SelectedItem = _exercises[0];
        else
            ShowExercise(null);

        _contextLoaded = true;
    }

    private async Task LoadContextAsync()
    {
        _exerciseById.Clear();
        _oneRepMaxByExercise.Clear();
        _derivedByExercise.Clear();
        _metadataByExercise.Clear();
        _anchorRows.Clear();

        await LoadCatalogAsync();
        await LoadAthleteMaximaAsync();
        await LoadOrgConfigAsync();
    }

    private async Task LoadCatalogAsync()
    {
        try
        {
            if (_exerciseService.Exercises.Count == 0)
                await _exerciseService.SelectAllExercises();

            foreach (Exercise exercise in _exerciseService.Exercises)
                _exerciseById[exercise.ExerciseId] = exercise;
        }
        catch (Exception)
        {
        }
    }

    private async Task LoadAthleteMaximaAsync()
    {
        try
        {
            string? userId = _userService.CurrentUserId();
            if (!Guid.TryParse(userId, out Guid athleteId) || athleteId == Guid.Empty)
                return;

            await _personalRecordService.SelectPersonalRecords(athleteId);
            foreach (PersonalRecord record in _personalRecordService.PersonalRecords)
            {
                if (record.Weight is double weight)
                    _oneRepMaxByExercise[record.ExerciseId] = weight;
            }
        }
        catch (Exception)
        {
        }
    }

    private async Task LoadOrgConfigAsync()
    {
        try
        {
            _organizationId = await _organizationService.GetCurrentOrganizationId();
            if (_organizationId is not Guid organizationId || organizationId == Guid.Empty)
                return;

            _anchorRows.AddRange(await _anchorExerciseService.GetAnchorsAsync(organizationId));

            foreach (OrganizationExerciseMetadata row in await _exerciseMetadataService.GetMetadataAsync(organizationId))
            {
                _metadataByExercise[row.ExerciseId] = row;

                if (row.DerivedFromExerciseId is Guid parent && row.Multiplier is double multiplier)
                    _derivedByExercise[row.ExerciseId] = (parent, multiplier);
            }

            ApplyNoteText();
        }
        catch (Exception)
        {
        }
    }

    private async Task RefreshAthleteDataAsync()
    {
        _oneRepMaxByExercise.Clear();
        await LoadAthleteMaximaAsync();
        RefreshSetLoads(_selected);
    }

    private double? EffectiveOneRepMax(Guid exerciseId, int depth = 0) =>
        BuilderLoadResolver.EffectiveOneRepMax(exerciseId, _oneRepMaxByExercise, _derivedByExercise, depth);

    private double? ResolveWorkingMax(ExerciseInRoutine row)
    {
        OrganizationExerciseMetadata? metadata = null;
        Guid? anchorId = row.AnchorExerciseId;

        if (anchorId is Guid id && id != Guid.Empty)
            _metadataByExercise.TryGetValue(row.ExerciseId, out metadata);

        return BuilderLoadResolver.WorkingMax(row.ExerciseId, anchorId, _organizationId,
            metadata?.WorkingMaxCoefficient, metadata?.AnchorExerciseId,
            _oneRepMaxByExercise, _derivedByExercise);
    }

    private void RefreshSetLoads(ExerciseInRoutine? row)
    {
        if (row == null || !ReferenceEquals(row, _selected))
            return;

        double? workingMax = ResolveWorkingMax(row);

        ImplementType implement = _exerciseById.TryGetValue(row.ExerciseId, out Exercise? exercise)
            ? exercise.Implement
            : ImplementType.Other;

        foreach (SetEntry set in row.Sets)
        {
            set.LoadText = FormatLoad(workingMax, set, implement);
        }
    }

    private string FormatLoad(double? workingMax, SetEntry set, ImplementType implement) =>
        BuilderLoadResolver.FormatLoad(workingMax, set, implement, _weightSelectionService);

    private void RefreshHeader()
    {
        Header.Title = string.IsNullOrWhiteSpace(_routine?.Name) ? "Routine" : _routine!.Name;
        Header.RightLabel = $"{_exercises.Count} EXERCISES";
    }

    private void ShowExercise(ExerciseInRoutine? exercise)
    {
        _selected = exercise;

        if (exercise == null)
        {
            ExerciseNameLabel.Text = "";
            UpdateAnchorDisplay();
            UpdateRestDisplay();
            UpdateSectionDisplay();
            UpdateNotesPanel();
            SetList.ItemsSource = null;
            SelectSet(null);
            return;
        }

        ExerciseNameLabel.Text = exercise.Name;
        UpdateAnchorDisplay();
        UpdateRestDisplay();
        UpdateSectionDisplay();
        UpdateNotesPanel();
        if (!ReferenceEquals(SetList.ItemsSource, exercise.Sets))
            SetList.ItemsSource = exercise.Sets;
        SelectSet(exercise.Sets.Count > 0 ? exercise.Sets[0] : null);
        RefreshSetLoads(exercise);
    }

    private void UpdateAnchorDisplay()
    {
        _anchorChoices.Clear();
        _anchorChoices.Add((null, "NO ANCHOR EXERCISE · PERCENT OF ITS OWN 1RM"));

        foreach (OrganizationAnchorExercise row in _anchorRows
                     .OrderBy(row => AnchorName(row.ExerciseId), StringComparer.CurrentCultureIgnoreCase))
        {
            double? max = EffectiveOneRepMax(row.ExerciseId);
            string detail = max is double value
                ? value.ToString("0.#", CultureInfo.InvariantCulture) + " LB"
                : "NO MAX";

            _anchorChoices.Add((row.ExerciseId, AnchorName(row.ExerciseId).ToUpperInvariant() + " · " + detail));
        }

        _syncingAnchor = true;
        try
        {
            AnchorPicker.ItemsSource = _anchorChoices.Select(choice => choice.Label).ToList();

            int index = _selected?.AnchorExerciseId is Guid anchorId
                ? _anchorChoices.FindIndex(choice => choice.ExerciseId == anchorId)
                : 0;

            AnchorPicker.SelectedIndex = index < 0 ? 0 : index;
        }
        finally
        {
            _syncingAnchor = false;
        }
    }

    private string AnchorName(Guid exerciseId)
    {
        return _exerciseById.TryGetValue(exerciseId, out Exercise? exercise)
            ? exercise.Name
            : "Exercise";
    }

    private void UpdateRestDisplay()
    {
        List<ExerciseInRoutine> workRows = RoutineSections.WorkRows(_exercises).ToList();
        int rowIndex = _selected == null ? -1 : workRows.IndexOf(_selected);
        RestBlock block = rowIndex < 0 ? RestBlock.Empty : RestBlocks.BlockOf(_exercises, rowIndex);

        _syncingRest = true;
        try
        {
            int index = RestPrescriptions.All
                .Select((prescription, position) => (prescription, position))
                .Where(entry => entry.prescription.Seconds == _selected?.RestSeconds)
                .Select(entry => entry.position + 1)
                .FirstOrDefault(0);

            RestPicker.SelectedIndex = index;
            RestStepper.Value = _selected?.RestSeconds ?? 0;

            RestSecondsLabel.Text = block switch
            {
                { HasRest: true, Count: > 1 } => $"{block.RestText}  ·  {block.Count} EXERCISES",
                { HasRest: true } => block.RestText,
                { Count: > 1 } => $"{block.Count} EXERCISES",
                _ => ""
            };

            RestPicker.IsEnabled = _selected != null;
            RestStepper.IsEnabled = _selected != null;
            UpdateSectionDisplay();
        }
        finally
        {
            _syncingRest = false;
        }
    }

    private void OnRestChanged(object? sender, EventArgs e)
    {
        if (_syncingRest || _selected == null)
            return;

        int index = RestPicker.SelectedIndex;
        ApplyRestSecondsToSelection(index <= 0 ? null : RestPrescriptions.All[index - 1].Seconds);
        UpdateRestDisplay();
        NoteUnsavedChange();
    }

    private void OnRestSecondsChanged(object? sender, ValueChangedEventArgs e)
    {
        if (_syncingRest || _selected == null)
            return;

        ApplyRestSecondsToSelection((int)Math.Round(e.NewValue));
        UpdateRestDisplay();
        NoteUnsavedChange();
    }

    private void ApplyRestSecondsToSelection(int? seconds)
    {
        if (_selected == null)
            return;

        List<ExerciseInRoutine> workRows = RoutineSections.WorkRows(_exercises).ToList();
        int rowIndex = workRows.IndexOf(_selected);
        if (rowIndex < 0)
        {
            // Preworkout rows sit outside the main rest blocks, so their rest is their own.
            _selected.SetRestSeconds(seconds);
            return;
        }

        RestBlocks.ApplySeconds(workRows, rowIndex, seconds);
    }

    private void ReorderExercises()
    {
        IReadOnlyList<ExerciseInRoutine> ordered = RoutineSections.Order(_exercises.ToList());
        RoutineSections.MarkHeaders(ordered);

        ExerciseInRoutine? selected = _selected;
        _exercises.Clear();
        foreach (ExerciseInRoutine row in ordered)
            _exercises.Add(row);

        RenumberExercises();
        if (selected != null && _exercises.Contains(selected))
            ExerciseList.SelectedItem = selected;
    }

    private void UpdateSectionDisplay()
    {
        SectionButton.IsEnabled = _selected != null;
        SectionButton.Text = "SECTION: " + (_selected?.IsPreworkout == true
            ? RoutineSections.PreworkoutName.ToUpperInvariant()
            : RoutineSections.MainName.ToUpperInvariant());
    }

    private void OnSectionClicked(object? sender, EventArgs e)
    {
        if (_selected == null)
            return;

        _selected.IsPreworkout = !_selected.IsPreworkout;

        ExerciseInRoutine row = _selected;
        ReorderExercises();
        ShowExercise(row);
        RefreshHeader();
        NoteUnsavedChange();
    }

    private string SelectedNote =>
        _selected != null
        && _metadataByExercise.TryGetValue(_selected.ExerciseId, out OrganizationExerciseMetadata? metadata)
            ? metadata.NoteText?.Trim() ?? ""
            : "";

    private void ApplyNoteText()
    {
        foreach (ExerciseInRoutine row in _exercises)
            row.NotesText = NoteTextFor(row.ExerciseId);
    }

    private string NoteTextFor(Guid exerciseId) =>
        _metadataByExercise.TryGetValue(exerciseId, out OrganizationExerciseMetadata? metadata)
            ? metadata.NoteText?.Trim() ?? ""
            : "";

    private void UpdateNotesPanel()
    {
        bool visible = _selected != null
            && _organizationId is Guid organizationId
            && organizationId != Guid.Empty;

        string note = visible ? SelectedNote : "";

        NotesRow.IsVisible = visible;
        NoteEntry.Text = note;
        NotesEmptyLabel.IsVisible = visible && note.Length == 0;
        ClearNoteButton.IsVisible = visible && note.Length > 0;
    }

    private async void OnSaveNoteClicked(object? sender, EventArgs e) => await SaveNoteAsync(NoteEntry.Text);

    private async void OnClearNoteClicked(object? sender, EventArgs e) => await SaveNoteAsync(null);

    private async Task SaveNoteAsync(string? text)
    {
        if (_selected == null || _organizationId is not Guid organizationId)
            return;

        OrganizationExerciseMetadataError result = await _exerciseMetadataService.SetNoteAsync(
            organizationId, _selected.ExerciseId, text);

        if (result != OrganizationExerciseMetadataError.NoError)
        {
            await DisplayAlertAsync("Note not saved", "The note could not be saved. Try again.", "OK");
            return;
        }

        await ReloadMetadataAsync(_selected.ExerciseId);
    }

    private async Task ReloadMetadataAsync(Guid exerciseId)
    {
        if (_organizationId is not Guid organizationId)
            return;

        try
        {
            OrganizationExerciseMetadata? row = await _exerciseMetadataService.GetMetadataAsync(organizationId, exerciseId);
            if (row is null)
                _metadataByExercise.Remove(exerciseId);
            else
                _metadataByExercise[exerciseId] = row;
        }
        catch (Exception)
        {
        }

        ApplyNoteText();
        UpdateNotesPanel();
    }

    private void SelectSet(SetEntry? set)
    {
        if (!ReferenceEquals(SetList.SelectedItem, set))
            SetList.SelectedItem = set;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        if (Shell.Current != null)
            Shell.Current.Navigating += OnShellNavigating;

        _suppressLeavePrompt = false;

        if (_contextLoaded)
            _ = RefreshAthleteDataAsync();
    }

    protected override void OnDisappearing()
    {
        if (Shell.Current != null)
            Shell.Current.Navigating -= OnShellNavigating;

        base.OnDisappearing();
    }

    private void OnShellNavigating(object? sender, ShellNavigatingEventArgs e)
    {
        if (!_hasUnsavedChanges || _exitPromptInProgress || _suppressLeavePrompt)
            return;

        e.Cancel();
        _ = ConfirmLeaveAsync(e.Target.Location.ToString());
    }

    protected override bool OnBackButtonPressed()
    {
        if (_hasUnsavedChanges && !_exitPromptInProgress && !_suppressLeavePrompt)
        {
            _ = ConfirmLeaveAsync(null);
            return true;
        }

        return base.OnBackButtonPressed();
    }

    private async Task ConfirmLeaveAsync(string? target)
    {
        _exitPromptInProgress = true;
        bool discard = false;
        try
        {
            discard = await DisplayAlertAsync("Unsaved changes",
                "This routine has unsaved changes. Discard them?", "Discard", "Keep editing");
        }
        catch (Exception)
        {
            discard = false;
        }
        finally
        {
            _exitPromptInProgress = false;
        }

        if (!discard)
            return;

        _hasUnsavedChanges = false;
        await Shell.Current.GoToAsync(target ?? "..");
    }

    private void NoteUnsavedChange()
    {
        _hasUnsavedChanges = true;
        RefreshSaveButton();
    }

    private void RefreshSaveButton()
    {
        SaveButton.IsEnabled = _loadSucceeded && _hasUnsavedChanges && !_isSaving;
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        if (!_loadSucceeded || _routineId == Guid.Empty || _isSaving)
            return;

        _isSaving = true;
        RefreshSaveButton();
        try
        {
            RoutinePersistenceError result =
                await _routineService.SaveExercises(_routineId, _exercises.ToList());
            if (result == RoutinePersistenceError.NoError)
            {
                _hasUnsavedChanges = false;
                await DisplayAlertAsync("Saved", "Routine saved.", "OK");
            }
            else
            {
                await DisplayAlertAsync("Save Failed",
                    "Changes could not be saved to Supabase. Try again.", "OK");
            }
        }
        catch (Exception)
        {
            await DisplayAlertAsync("Save Failed",
                "Changes could not be saved to Supabase. Try again.", "OK");
        }
        finally
        {
            _isSaving = false;
            RefreshSaveButton();
        }
    }

    private void RenumberExercises()
    {
        for (int i = 0; i < _exercises.Count; i++)
            _exercises[i].Renumber(i + 1);
    }

    /// <summary>Opens the tutorial video of the exercise whose button was tapped.</summary>
    private async void OnVideoClicked(object? sender, EventArgs e)
    {
        string? url = (sender as Button)?.CommandParameter as string;

        if (!await ExerciseVideoService.OpenAsync(url))
            await DisplayAlertAsync("Video", "The video could not be opened.", "OK");
    }

    private void OnExerciseSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.Count == 0)
            return;

        ShowExercise((ExerciseInRoutine)e.CurrentSelection[0]);
    }

    private void OnSetSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.Count == 0)
            return;

        SelectSet((SetEntry)e.CurrentSelection[0]);
    }

    private void OnAnchorChanged(object? sender, EventArgs e)
    {
        if (_syncingAnchor || _selected == null)
            return;

        int index = AnchorPicker.SelectedIndex;
        if (index < 0 || index >= _anchorChoices.Count)
            return;

        _selected.AnchorExerciseId = _anchorChoices[index].ExerciseId;
        UpdateAnchorDisplay();
        NoteUnsavedChange();
        RefreshSetLoads(_selected);
    }

    private void OnPercentUp(object? sender, EventArgs e)
    {
        SetEntry? set = ResolveSet(sender);
        if (set == null)
            return;

        _selected?.AdjustPercent(set, 5);
        NoteUnsavedChange();
        RefreshSetLoads(_selected);
    }

    private void OnPercentDown(object? sender, EventArgs e)
    {
        SetEntry? set = ResolveSet(sender);
        if (set == null)
            return;

        _selected?.AdjustPercent(set, -5);
        NoteUnsavedChange();
        RefreshSetLoads(_selected);
    }

    private void OnRepsUp(object? sender, EventArgs e)
    {
        SetEntry? set = ResolveSet(sender);
        if (set == null)
            return;

        _selected?.AdjustReps(set, 1);
        NoteUnsavedChange();
        RefreshSetLoads(_selected);
    }

    private void OnRepsDown(object? sender, EventArgs e)
    {
        SetEntry? set = ResolveSet(sender);
        if (set == null)
            return;

        _selected?.AdjustReps(set, -1);
        NoteUnsavedChange();
        RefreshSetLoads(_selected);
    }

    private void OnAddSetClicked(object? sender, EventArgs e)
    {
        if (_selected == null)
            return;

        _selected.AddSet();
        SelectSet(_selected.Sets[^1]);
        NoteUnsavedChange();
        RefreshSetLoads(_selected);
    }

    private void OnRemoveSetClicked(object? sender, EventArgs e)
    {
        if (_selected == null)
            return;

        SetEntry? set = ResolveSet(sender);
        if (set == null)
            return;

        int index = _selected.Sets.IndexOf(set);
        _selected.RemoveSet(set);

        if (_selected.Sets.Count == 0)
            SelectSet(null);
        else
            SelectSet(_selected.Sets[Math.Min(index, _selected.Sets.Count - 1)]);
        NoteUnsavedChange();
    }

    private void OnRemoveExerciseClicked(object? sender, EventArgs e)
    {
        ExerciseInRoutine? removed = (sender as Button)?.CommandParameter as ExerciseInRoutine
            ?? _selected;
        if (removed == null)
            return;

        int index = _exercises.IndexOf(removed);
        _exercises.Remove(removed);
        ReorderExercises();

        if (_exercises.Count > 0)
            ExerciseList.SelectedItem = _exercises[Math.Clamp(index, 0, _exercises.Count - 1)];
        else
            ShowExercise(null);

        RefreshHeader();
        NoteUnsavedChange();
    }

    private async void OnAddExerciseClicked(object? sender, EventArgs e)
    {
        DetachAddExercisePage();

        _suppressLeavePrompt = true;

        HashSet<Guid> existingIds = new(_exercises.Select(ex => ex.ExerciseId));

        _addExercisePage = new AddExercisePage(existingIds);
        _addExercisePage.Picked += AddExercises;
        _addExercisePage.Disappearing += OnAddExerciseModalDisappearing;

        NavigationPage modal = new NavigationPage(_addExercisePage)
        {
            BarBackgroundColor = Color.FromArgb("#101010"),
            BarTextColor = Colors.White,
        };

        await Navigation.PushModalAsync(modal);
    }

    private void DetachAddExercisePage()
    {
        if (_addExercisePage == null)
            return;

        _addExercisePage.Picked -= AddExercises;
        _addExercisePage.Disappearing -= OnAddExerciseModalDisappearing;
        _addExercisePage = null;
    }

    private void OnAddExerciseModalDisappearing(object? sender, EventArgs e)
    {
        DetachAddExercisePage();
        _suppressLeavePrompt = false;
    }

    private async Task<ExerciseInRoutineAdditionError> AddExercises(IReadOnlyList<Exercise> selected)
    {
        if (_isAdding)
            return ExerciseInRoutineAdditionError.DBWriteError;

        _isAdding = true;
        try
        {
            if (_routineId == Guid.Empty)
                return ExerciseInRoutineAdditionError.InvalidRoutineId;

            HashSet<Guid> known = new(_exercises.Select(exercise => exercise.ExerciseId));
            List<Exercise> toAdd = selected
                .Where(exercise => exercise != null && exercise.ExerciseId != Guid.Empty && known.Add(exercise.ExerciseId))
                .ToList();
            if (toAdd.Count == 0)
                return ExerciseInRoutineAdditionError.NoError;

            ExerciseInRoutineAdditionError result =
                await _exerciseService.AddExercisesToRoutine(_routineId, toAdd);
            if (result != ExerciseInRoutineAdditionError.NoError)
                return result;

            foreach (Exercise exercise in toAdd)
            {
                ExerciseInRoutine record = new ExerciseInRoutine(_routineId, exercise.ExerciseId)
                {
                    Name = exercise.Name,
                    Unit = exercise.Unit
                };
                record.ApplySets();
                _exercises.Add(record);
            }

            ApplyNoteText();
            ReorderExercises();
            RefreshHeader();

            // Exercises that were just added get their video button too.
            _ = ExerciseVideoService.AttachAsync(_exercises);

            if (_exercises.Count > 0)
                ExerciseList.SelectedItem = _exercises[^1];

            NoteUnsavedChange();
            return ExerciseInRoutineAdditionError.NoError;
        }
        catch (Exception)
        {
            return ExerciseInRoutineAdditionError.DBWriteError;
        }
        finally
        {
            _isAdding = false;
        }
    }

    private void OnMoveExerciseUpClicked(object? sender, EventArgs e)
    {
        ExerciseInRoutine? exercise = (sender as Button)?.CommandParameter as ExerciseInRoutine;
        if (exercise == null)
            return;

        int index = _exercises.IndexOf(exercise);
        int target = index - 1;
        if (index < 0 || target < 0)
            return;

        _exercises.Move(index, target);
        RenumberExercises();
        NoteUnsavedChange();
    }

    private void OnMoveExerciseDownClicked(object? sender, EventArgs e)
    {
        ExerciseInRoutine? exercise = (sender as Button)?.CommandParameter as ExerciseInRoutine;
        if (exercise == null)
            return;

        int index = _exercises.IndexOf(exercise);
        int target = index + 1;
        if (index < 0 || target >= _exercises.Count)
            return;

        _exercises.Move(index, target);
        RenumberExercises();
        NoteUnsavedChange();
    }

    private void OnMoveSetUpClicked(object? sender, EventArgs e)
    {
        SetEntry? set = (sender as Button)?.CommandParameter as SetEntry;
        if (set == null)
            return;

        MoveSet(set, -1);
    }

    private void OnMoveSetDownClicked(object? sender, EventArgs e)
    {
        SetEntry? set = (sender as Button)?.CommandParameter as SetEntry;
        if (set == null)
            return;

        MoveSet(set, 1);
    }

    private void MoveSet(SetEntry set, int direction)
    {
        if (_selected == null)
            return;

        int index = _selected.Sets.IndexOf(set);
        int target = index + direction;
        if (index < 0 || target < 0 || target >= _selected.Sets.Count)
            return;

        _selected.MoveSet(index, target);
        SelectSet(set);
        NoteUnsavedChange();
    }

    private SetEntry? ResolveSet(object? sender)
    {
        if (sender is Button button && button.CommandParameter is SetEntry set)
            return set;

        return SetList.SelectedItem as SetEntry;
    }
}
