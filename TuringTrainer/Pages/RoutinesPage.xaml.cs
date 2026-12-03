namespace TuringTrainer.Pages;

public partial class RoutinesPage : ContentPage
{
    public RoutinesPage()
    {
        InitializeComponent();
    }

    private async void OnRoutineSelected(object? sender, SelectionChangedEventArgs e)
    {
        Routine routine = (Routine)e.CurrentSelection[0];

        await Shell.Current.GoToAsync($"{nameof(RoutineBuilderPage)}?routineId={routine.Id}&routineName={Uri.EscapeDataString(routine.Title ?? string.Empty)}");
    }

    private void OnJoinGroupClicked(object? sender, EventArgs e)
    {
    }
}
