using TuringTrainer.BusinessLogic;
using TuringTrainer.Models;
using TuringTrainer.Services.Repositories;

namespace TuringTrainer;
/*
 * Name : Bakary Ceesay
 * This is the code-behind file for the LoginPage.xaml page.
 * It contains the logic for handling user interactions on the LoginPage page.
 */

public partial class LoginPage : ContentPage
{
	//int count = 0;
	private readonly IUserService _userService;
	public LoginPage()
	{
		_userService = new UserService(new UserRepository());

		InitializeComponent();

	}

	private void OnPasswordVisibilityClicked(object? sender, EventArgs e)
	{
		PasswordEntry.IsPassword = !PasswordEntry.IsPassword;
	}

	private async void LoginButton_Clicked(object? sender, EventArgs e)
	{
		try
		{
			string email = EmailEntry.Text?.Trim() ?? "";
			string password = PasswordEntry.Text ?? "";

			UserSignInError result = await _userService.SignInUser(email, password);

			if (result == UserSignInError.NoError)
			{
				EmailEntry.Text = "";
				PasswordEntry.Text = "";
				PasswordEntry.IsPassword = true;
				await Shell.Current.GoToAsync(nameof(Homepage));
			}
			else if (result == UserSignInError.NotACoach)
			{
				await DisplayAlertAsync(
					"Access Denied",
					"Only coaches are allowed to log in.",
					"Ok"
				);
			}
			else
			{
				await DisplayAlertAsync("Login failed", result.ToString(), "Ok");
			}
		}
		catch (Exception ex)
		{
			await DisplayAlertAsync("Login error", ex.Message, "Ok");
		}
	}

}


