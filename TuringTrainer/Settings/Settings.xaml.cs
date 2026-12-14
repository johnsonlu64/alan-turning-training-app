using System;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using TuringTrainer.BusinessLogic;
using TuringTrainer.Models;
using TuringTrainer.Services;
using TuringTrainer.Services.Repositories;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using static Supabase.Functions.Client;

namespace TuringTrainer.Settings;

public partial class Settings : ContentPage
{
    private User? _currentUser;

    private readonly string[] themes =
    {
        "System",
        "Light",
        "Dark"
    };

    private readonly IUserService _userService;

    private readonly IOrganizationService _organizationService =
        new OrganizationService();

    public Settings()
    {
        _userService = new UserService(new UserRepository());

        InitializeComponent();

        ThemePicker.ItemsSource = themes;
        ThemePicker.SelectedIndex = (int)ThemeService.Current;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        _currentUser = await _userService.CurrentUser();

        if (_currentUser != null)
        {
            ShowAccountInformation();
        }

        string? email = _userService.GetUserSession()?.User?.Email;
        EmailLabel.Text = email ?? "";

        await LoadOrganizationName();

        if (!string.IsNullOrWhiteSpace(_currentUser?.AvatarUrl))
        {
            ProfileImage.Source = ImageSource.FromUri(
                new Uri(_currentUser.AvatarUrl));
        }
        else
        {
            ProfileImage.Source = "blank_profile_picture.png";
        }
    }

    private async Task LoadOrganizationName()
    {
        try
        {
            Organization? organization =
                await _organizationService.GetCurrentOrganization();

            if (organization != null)
            {
                OrganizationNameLabel.Text = organization.Name;
                AccountOrganizationLabel.Text = organization.Name;
                OrganizationIdLabel.Text =
                    organization.OrganizationId.ToString();
            }
            else
            {
                OrganizationNameLabel.Text = "No organization";
                AccountOrganizationLabel.Text = "No organization";
                OrganizationIdLabel.Text = string.Empty;
            }
        }
        catch
        {
            OrganizationNameLabel.Text = "No organization";
            AccountOrganizationLabel.Text = "No organization";
            OrganizationIdLabel.Text = string.Empty;
        }
    }

    private void OnThemeChanged(object sender, EventArgs e)
    {
        if (ThemePicker.SelectedIndex < 0)
            return;

        ThemeChoice choice =
            (ThemeChoice)ThemePicker.SelectedIndex;

        ThemeService.Apply(choice);
    }

    private async void OnProfilePictureTapped(
        object sender,
        TappedEventArgs e)
    {
        string action = await DisplayActionSheetAsync(
            "Change Photo",
            "Cancel",
            null,
            "Upload Photo",
            "Remove Photo");

        if (action == "Upload Photo")
        {
            await ChangeProfilePicture();
        }
        else if (action == "Remove Photo")
        {
            await RemoveProfilePicture();
        }
    }

    private async Task ChangeProfilePicture()
    {
        try
        {
            var photo = await MediaPicker.Default.PickPhotoAsync();

            if (photo == null)
                return;

            User? currentUser =
                await _userService.CurrentUser();

            if (currentUser == null)
            {
                await DisplayAlertAsync(
                    "Error",
                    "User not found.",
                    "OK");

                return;
            }

            UserAvatarError result =
                await _userService.UploadAvatar(
                    currentUser.UserId,
                    photo);

            if (result == UserAvatarError.NoError)
            {
                User? updatedUser =
                    await _userService.CurrentUser();

                if (!string.IsNullOrWhiteSpace(updatedUser?.AvatarUrl))
                {
                    _currentUser = updatedUser;

                    ProfileImage.Source = ImageSource.FromUri(
                        new Uri(updatedUser.AvatarUrl));
                }
            }
            else
            {
                await DisplayAlertAsync(
                    "Upload Failed",
                    result.ToString(),
                    "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Error",
                ex.Message,
                "OK");
        }
    }

    private async Task RemoveProfilePicture()
    {
        bool confirm = await DisplayAlertAsync(
            "Remove Photo",
            "Are you sure you want to remove your profile picture?",
            "Remove",
            "Cancel");

        if (!confirm)
            return;

        try
        {
            User? currentUser =
                await _userService.CurrentUser();

            if (currentUser == null)
            {
                await DisplayAlertAsync(
                    "Error",
                    "User not found.",
                    "OK");

                return;
            }

            UserAvatarError result =
                await _userService.UpdateAvatar(
                    currentUser.UserId,
                    null);

            if (result == UserAvatarError.NoError)
            {
                currentUser.AvatarUrl = null;
                _currentUser = currentUser;

                ProfileImage.Source =
                    "blank_profile_picture.png";
            }
            else
            {
                await DisplayAlertAsync(
                    "Remove Failed",
                    result.ToString(),
                    "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Error",
                ex.Message,
                "OK");
        }
    }

    private async void OnSaveClicked(
        object sender,
        EventArgs e)
    {
        if (_currentUser == null)
        {
            await DisplayAlertAsync(
                "Error",
                "Could not find your account information.",
                "OK");

            return;
        }

        string firstName =
            FirstNameEntry.Text?.Trim() ?? "";

        string middleInitial =
            MiddleInitialEntry.Text?.Trim() ?? "";

        string lastName =
            LastNameEntry.Text?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(firstName))
        {
            await DisplayAlertAsync(
                "Missing Information",
                "Please enter your first name.",
                "OK");

            return;
        }

        UserEditError result = await _userService.UpdateUser(
            _currentUser,
            firstName,
            middleInitial,
            lastName,
            _currentUser.IsCoach);

        if (result == UserEditError.NoError)
        {
            ShowAccountInformation();

            EditAccountPopup.IsVisible = false;

            await DisplayAlertAsync(
                "Success",
                "Your account information has been updated.",
                "OK");
        }
        else
        {
            await DisplayAlertAsync(
                "Update Failed",
                result == UserEditError.UserNotFound
                    ? "Your account changes could not be confirmed. Sign in again and retry."
                    : "Your account changes could not be saved. Please try again.",
                "OK");
        }
    }

    private async void OnHelpTapped(
        object sender,
        TappedEventArgs e)
    {
        HelpPopup.IsVisible = true;
    }

    private void OnCloseHelpClicked(
        object sender,
        EventArgs e)
    {
        HelpPopup.IsVisible = false;
    }

    private async void OnFeedbackTapped(object sender, TappedEventArgs e)
    {
        FeedbackPopup.IsVisible = true;
    }

    private void OnCancelFeedbackClicked(object sender, EventArgs e)
    {
        FeedbackPopup.IsVisible = false;
    }

    private async void OnSubmitFeedbackClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(FeedbackEditor.Text))
        {
            await DisplayAlertAsync("Feedback", "Please enter your feedback.", "OK");
            return;
        }

        try
        {
            var session = _userService.GetUserSession();

            if (string.IsNullOrEmpty(session?.AccessToken))
            {
                await DisplayAlertAsync("Error", "Please sign in again.", "OK");
                return;
            }

            var supabase = Database.getClient();

            var options = new InvokeFunctionOptions
            {
                Headers = new Dictionary<string, string> { { "Authorization", "Bearer " + session.AccessToken } },
                Body = new Dictionary<string, object> { { "feedback", FeedbackEditor.Text } }
            };

            await supabase.Functions.Invoke("send-feedback", options: options);

            FeedbackEditor.Text = "";
            FeedbackPopup.IsVisible = false;

            await DisplayAlertAsync("Feedback", "Thank you for your feedback!", "OK");
        }
        catch (Exception)
        {
            await DisplayAlertAsync("Error", "Unable to send feedback. Please try again.", "OK");
        }
    }

    private async void OnLogoutClicked(
        object sender,
        EventArgs e)
    {
        bool confirmed = await DisplayAlertAsync(
            "Log Out",
            "Are you sure you want to log out?",
            "Log Out",
            "Cancel");

        if (!confirmed)
            return;

        string? currentUserId =
            _userService.CurrentUserId();

        UserSignoutError result =
            await _userService.SignOutUser();

        if (result == UserSignoutError.NoError)
        {
            if (Guid.TryParse(currentUserId, out Guid userId))
            {
                await _organizationService.ClearCurrentOrganization(
                    userId);
            }

            await Shell.Current.GoToAsync(nameof(LoginPage));
        }
        else
        {
            await DisplayAlertAsync(
                "ErrorSigningOut",
                UserSignoutError.DBSignoutError.ToString(),
                "OK");
        }
    }

    private async void OnHomeClicked(
        object sender,
        EventArgs e)
    {
            await Shell.Current.GoToAsync(nameof(Homepage), false);
    }

    private async void OnLeaderboardClicked(
        object sender,
        EventArgs e)
    {
            await Shell.Current.GoToAsync(nameof(LeaderBoardPage), false);
    }

    private async void OnMetricsClicked(
        object sender,
        EventArgs e)
    {
            await Shell.Current.GoToAsync(nameof(ClassesPage), false);
    }

    private void ShowAccountInformation()
    {
        if (_currentUser == null)
            return;

        FirstNameLabel.Text = _currentUser.FirstName;
        MiddleInitialLabel.Text = _currentUser.MiddleInitial;
        LastNameLabel.Text = _currentUser.LastName;
    }

    private void OnEditClicked(
        object sender,
        EventArgs e)
    {
        if (_currentUser == null)
            return;

        FirstNameEntry.Text = _currentUser.FirstName;
        MiddleInitialEntry.Text = _currentUser.MiddleInitial;
        LastNameEntry.Text = _currentUser.LastName;

        EditAccountPopup.IsVisible = true;
    }

    private void OnCancelClicked(
        object sender,
        EventArgs e)
    {
        EditAccountPopup.IsVisible = false;
    }
}
