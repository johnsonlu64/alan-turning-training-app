namespace TuringTrainer;

/*
 * Name : Bakary Ceesay
 * This is the code-behind file for the AddClass.xaml page.
 * It contains the logic for handling user interactions on the AddClass page.
 */
public partial class AddClass : ContentPage
{
    private readonly Services.Repositories.IClassRepository _classRepository = new Services.Repositories.ClassRepository();
    private readonly BusinessLogic.IOrganizationService _organizationService = new BusinessLogic.OrganizationService();

    public AddClass()
    {
        InitializeComponent();
    }

    private async void OnAddClassClicked(object sender, EventArgs e)
    {
        string className = ClassNameEntry.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(className))
        {
            await DisplayAlertAsync("Error", "Class name cannot be empty.", "OK");
            return;
        }

        try
        {
            var userService = new UserService(new Services.Repositories.UserRepository());
            if (!Guid.TryParse(userService.CurrentUserId(), out Guid coachId))
            {
                await DisplayAlertAsync(
                    "Sign in required",
                    "Please sign in before creating a class.",
                    "OK");
                return;
            }

            Guid? organizationId = await _organizationService.GetCurrentOrganizationId();
            if (organizationId is not Guid currentOrganizationId)
            {
                await DisplayAlertAsync(
                    "Organization required",
                    "Join an organization before creating a class.",
                    "OK");
                return;
            }

            var newClass = new Models.Class(Guid.NewGuid(), coachId, className)
            {
                OrganizationId = currentOrganizationId
            };
            await _classRepository.AddClassAsync(newClass);
            await DisplayAlertAsync("Success", "Class added successfully.", "OK");
            ClassNameEntry.Text = "";
            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error", $"Could not add class: {ex.Message}", "OK");
        }
    }
}
