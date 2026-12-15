namespace TuringTrainer.Models;

public class Notification : ObservableBaseModel
{
    private string _headline = string.Empty;
    private string _detail = string.Empty;
    private string _time = string.Empty;
    private string _key = string.Empty;
    private Guid _groupId = Guid.Empty;

    public string Headline
    {
        get => _headline;
        set => SetProperty(ref _headline, value);
    }

    public string Detail
    {
        get => _detail;
        set => SetProperty(ref _detail, value);
    }

    public string Time
    {
        get => _time;
        set => SetProperty(ref _time, value);
    }

    public Guid GroupId
    {
        get => _groupId;
        set => SetProperty(ref _groupId, value);
    }

    public string Key
    {
        get => _key;
        set => SetProperty(ref _key, value);
    }
}
