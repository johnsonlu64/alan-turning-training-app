using SettingsPage = TuringTrainer.Settings.Settings;
namespace TuringTrainer;

public partial class AppShell : Shell
{
	public AppShell()
	{
		InitializeComponent();
		Routing.RegisterRoute(nameof(LoginPage), typeof(LoginPage));
		Routing.RegisterRoute(nameof(AddStudentPage), typeof(AddStudentPage));
		Routing.RegisterRoute("SignupPage", typeof(SignupPage));
		Routing.RegisterRoute(nameof(LeaderBoardPage), typeof(LeaderBoardPage));
		Routing.RegisterRoute(nameof(WeightUpdatePage), typeof(WeightUpdatePage));
		Routing.RegisterRoute(nameof(Homepage), typeof(Homepage));
		Routing.RegisterRoute(nameof(AddClass), typeof(AddClass));
		Routing.RegisterRoute(nameof(Reports), typeof(Reports));
		Routing.RegisterRoute(nameof(ReportResultsPage), typeof(ReportResultsPage));
		Routing.RegisterRoute(nameof(MetricsPage), typeof(MetricsPage));
		Routing.RegisterRoute(nameof(ClassPage), typeof(ClassPage));
		Routing.RegisterRoute(nameof(ClassesPage), typeof(ClassesPage));
		Routing.RegisterRoute(nameof(SettingsPage), typeof(SettingsPage));
		Routing.RegisterRoute(nameof(Pages.CreateExercisePage), typeof(Pages.CreateExercisePage));
		Routing.RegisterRoute(nameof(Pages.RoutinesPage), typeof(Pages.RoutinesPage));
		Routing.RegisterRoute(nameof(Pages.RoutineBuilderPage), typeof(Pages.RoutineBuilderPage));
		Routing.RegisterRoute(nameof(Pages.NotificationsPage), typeof(Pages.NotificationsPage));
	}
}
