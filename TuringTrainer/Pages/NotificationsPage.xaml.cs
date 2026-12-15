using TuringTrainer.BusinessLogic;
using TuringTrainer.Services.Repositories;
using System.Collections.ObjectModel;
using Microsoft.Maui.Storage;

namespace TuringTrainer.Pages;

/// <summary>
/// The notification inbox for the signed-in user.
/// </summary>
public partial class NotificationsPage : ContentPage
{
    private readonly INotificationService _notificationService;
    private readonly IUserService _userService;
    private readonly ObservableCollection<NotificationItem> _items = new();
    private readonly HashSet<string> _dismissedKeys = new();
    private Guid _coachId;

    public NotificationsPage()
    {
        InitializeComponent();
        _notificationService = new NotificationService(new NotificationRepository());
        _userService = new UserService(new UserRepository());
        NotificationList.ItemsSource = _items;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (!Guid.TryParse(_userService.CurrentUserId(), out Guid coachId))
        {
            _items.Clear();
            UnreadCountLabel.Text = "0 NEW";
            return;
        }

        _coachId = coachId;
        LoadDismissedKeys();

        var organizationService = new OrganizationService();
        Guid? organizationId = await organizationService.GetCurrentOrganizationId();

        await _notificationService.SelectNotificationsForCoach(coachId, organizationId);

        List<NotificationItem> items = _notificationService.Notifications
            .Where(notification => !_dismissedKeys.Contains(notification.Key))
            .Select(notification => new NotificationItem
            {
                Badge = "PR",
                BadgeFill = "#332B12",
                BadgeColor = "#F5C542",
                Headline = notification.Headline,
                Detail = notification.Detail,
                Time = notification.Time,
                TypeWord = "NEW PR",
                GroupId = notification.GroupId,
                Key = notification.Key,
            })
            .ToList();

        _items.Clear();
        foreach (NotificationItem item in items)
            _items.Add(item);

        UpdateUnreadCount();
    }

    private async void OnNotificationTapped(object? sender, TappedEventArgs e)
    {
        if (((Border?)sender)?.BindingContext is not NotificationItem item)
            return;

        if (!string.IsNullOrWhiteSpace(item.RoutineId))
            await Shell.Current.GoToAsync($"{nameof(RoutineBuilderPage)}?routineId={item.RoutineId}");
    }

    private void OnMarkAllReadClicked(object? sender, EventArgs e)
    {
        // The inbox is a visual mock-up, so marking the items read changes nothing.
    }

    private void OnDeleteNotificationClicked(object? sender, EventArgs e)
    {
        if ((sender as Button)?.CommandParameter is not NotificationItem item)
            return;

        _items.Remove(item);
        _dismissedKeys.Add(item.Key);
        SaveDismissedKeys();
        UpdateUnreadCount();
    }

    private void UpdateUnreadCount()
    {
        UnreadCountLabel.Text = $"{_items.Count} NEW";
    }

    private void LoadDismissedKeys()
    {
        _dismissedKeys.Clear();

        string stored = Preferences.Get(GetDismissedKeysPreference(), string.Empty);
        foreach (string key in stored.Split('|', StringSplitOptions.RemoveEmptyEntries))
            _dismissedKeys.Add(key);
    }

    private void SaveDismissedKeys()
    {
        Preferences.Set(GetDismissedKeysPreference(), string.Join('|', _dismissedKeys));
    }

    private string GetDismissedKeysPreference() => $"dismissed_pr_notifications:{_coachId:N}";
}

/// <summary>
/// A row in the notification inbox.
/// </summary>
public class NotificationItem
{
    /// <summary>Two-letter badge shown in the tile, for example "PR".</summary>
    public string Badge { get; set; } = "";

    /// <summary>Background colour of the badge tile.</summary>
    public string BadgeFill { get; set; } = "";

    /// <summary>Text colour of the badge tile.</summary>
    public string BadgeColor { get; set; } = "";

    /// <summary>Headline of the notification.</summary>
    public string Headline { get; set; } = "";

    /// <summary>Second line of the notification.</summary>
    public string Detail { get; set; } = "";

    /// <summary>Relative timestamp, for example "12 MIN AGO".</summary>
    public string Time { get; set; } = "";

    /// <summary>Type of the notification, for example "NEW PR".</summary>
    public string TypeWord { get; set; } = "";

    /// <summary>Routine to open, or empty when the notification is informational.</summary>
    public string RoutineId { get; set; } = "";

    /// <summary>Group associated with the notification.</summary>
    public Guid GroupId { get; set; }

    /// <summary>Stable local key used to dismiss this derived PR notification.</summary>
    public string Key { get; set; } = "";
}
