using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace TuringTrainer.LeaderBoard;

public sealed class WeightUpdateRow : INotifyPropertyChanged
{
    private string _currentWeightInput = string.Empty;

    public Guid AthleteId { get; init; }
    public string Name { get; init; } = string.Empty;

    public string CurrentWeightInput
    {
        get => _currentWeightInput;
        set
        {
            if (_currentWeightInput == value) return;
            _currentWeightInput = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentWeightInput)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}
