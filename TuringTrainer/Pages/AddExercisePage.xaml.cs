using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using Microsoft.Maui.Controls;
using TuringTrainer.BusinessLogic;
using TuringTrainer.Models;
using TuringTrainer.Services.Repositories;

namespace TuringTrainer.Pages;

public partial class AddExercisePage : ContentPage
{
    private readonly IExerciseService _exerciseService =
        new ExerciseService(new ExerciseRepository());

    private readonly List<SelectableExercise> _allExercises = new();

    private readonly IReadOnlySet<Guid> _existingExerciseIds;

    public event Func<IReadOnlyList<Exercise>, Task<ExerciseInRoutineAdditionError>>? Picked;

    public ObservableCollection<SelectableExercise>
        FilteredExercises { get; } = new();

    public AddExercisePage(IReadOnlySet<Guid> existingExerciseIds)
    {
        InitializeComponent();

        _existingExerciseIds = existingExerciseIds ?? new HashSet<Guid>();

        ExerciseList.ItemsSource = FilteredExercises;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await _exerciseService.SelectAllExercises();

        if (_allExercises.Count == 0)
        {
            foreach (Exercise exercise in _exerciseService.Exercises)
            {
                if (_existingExerciseIds.Contains(exercise.ExerciseId))
                    continue;

                SelectableExercise selectable =
                    new SelectableExercise(exercise);

                selectable.PropertyChanged +=
                    OnExercisePropertyChanged;

                _allExercises.Add(selectable);
            }
        }

        ApplyFilter();
    }

    private void OnSearchTextChanged(
        object? sender,
        TextChangedEventArgs e)
    {
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        string search = SearchEntry.Text ?? "";

        FilteredExercises.Clear();

        foreach (SelectableExercise exercise in _allExercises)
        {
            if (exercise.Name.StartsWith(
                    search,
                    StringComparison.OrdinalIgnoreCase))
            {
                FilteredExercises.Add(exercise);
            }
        }
    }

    private void OnExercisePropertyChanged(
        object? sender,
        PropertyChangedEventArgs e)
    {
        if (e.PropertyName ==
            nameof(SelectableExercise.IsSelected))
        {
            UpdateAddButton();
        }
    }

    private void OnExerciseTapped(
        object? sender,
        TappedEventArgs e)
    {
        if (e.Parameter is not SelectableExercise exercise)
            return;

        exercise.IsSelected = !exercise.IsSelected;
    }

    private void OnAddClicked(
        object? sender,
        EventArgs e)
    {
        if (sender is not Button
            {
                CommandParameter: SelectableExercise exercise
            })
        {
            return;
        }

        exercise.IsSelected = true;
    }

    private void UpdateAddButton()
    {
        int count = _allExercises.Count(
            exercise => exercise.IsSelected);

        AddSelectedButton.IsEnabled = count > 0;

        AddSelectedButton.Text = count == 1
            ? "ADD EXERCISE"
            : "ADD EXERCISES";
    }

    private async void OnAddSelectedClicked(
        object? sender,
        EventArgs e)
    {
        List<Exercise> selected = new();

        foreach (SelectableExercise exercise in _allExercises)
        {
            if (exercise.IsSelected)
            {
                selected.Add(exercise.Exercise);
            }
        }

        if (selected.Count == 0)
            return;

        AddSelectedButton.IsEnabled = false;

        try
        {
            ExerciseInRoutineAdditionError result = Picked == null
                ? ExerciseInRoutineAdditionError.DBWriteError
                : await Picked(selected);

            if (result == ExerciseInRoutineAdditionError.NoError)
            {
                await Navigation.PopModalAsync();
                return;
            }

            await DisplayAlertAsync("Save Failed", Describe(result), "OK");
            AddSelectedButton.IsEnabled = true;
        }
        catch (Exception)
        {
            AddSelectedButton.IsEnabled = true;
            await DisplayAlertAsync("Save Failed",
                "The selected exercises could not be added. Try again.", "OK");
        }
    }

    private static string Describe(ExerciseInRoutineAdditionError error)
    {
        return error switch
        {
            ExerciseInRoutineAdditionError.InvalidRoutineId =>
                "No valid routine is selected.",
            ExerciseInRoutineAdditionError.InvalidSelection =>
                "The selected exercises are not valid.",
            ExerciseInRoutineAdditionError.InvalidExerciseId =>
                "An exercise has an invalid id.",
            ExerciseInRoutineAdditionError.DuplicateExerciseId =>
                "An exercise is already in the routine.",
            ExerciseInRoutineAdditionError.DBWriteError =>
                "The selected exercises could not be added. Try again.",
            _ => "The selected exercises could not be added. Try again.",
        };
    }

    private async void OnCancelClicked(
        object? sender,
        EventArgs e)
    {
        await Navigation.PopModalAsync();
    }
}