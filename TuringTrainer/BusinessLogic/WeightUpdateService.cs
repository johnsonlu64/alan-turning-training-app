using System.ComponentModel;

namespace TuringTrainer.BusinessLogic;

public sealed class WeightUpdateModel : INotifyPropertyChanged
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
