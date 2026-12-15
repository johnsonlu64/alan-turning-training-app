using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
using TuringTrainer.Models;
using TuringTrainer.Services.Repositories;
using TuringTrainer.BusinessLogic;

namespace TuringTrainer;
// dasha
[QueryProperty(nameof(MemberId), "userId")]
public partial class MetricsPage : ContentPage
{
    private string _memberName = "";
    private string _memberId = "";
    private readonly IPersonalRecordService _personalRecordService;
    private readonly IRoutineEntryService _routineEntryService;
    private readonly IExerciseEntryService _exerciseEntryService;
    private readonly IExerciseEntrySetService _exerciseEntrySetService;
    private readonly ISportService _sportService;

    // get set the member id 
    public string MemberId
    {
        get { return _memberId; }
        set
        {
            _memberId = value;
            PartialsLayout.IsVisible = false;
            BindableLayout.SetItemsSource(PartialsLayout, null);
            _ = LoadMember();
        }
    }

    // get set the membername
    public string MemberName
    {
        get { return _memberName; }
        set
        {
            _memberName = value;
            OnPropertyChanged();
        }
    }

    // load the member and the member's data for the metrics page
    private async Task LoadMember()
    {
        if (!Guid.TryParse(MemberId, out Guid userId))
        {
            return;
        }
        try
        {
            UserRepository repository = new UserRepository();
            User? member = await repository.SelectUser(userId);

            // if no member was found return
            if (member == null)
                return;

            // get the member full name
            MemberName = $"{member.FirstName} {member.LastName}";

            // get the sport names the member is in
            var sports = await _sportService.SelectSportsByUser(userId);
            AthleteClassLabel.Text = string.Join(", ", sports.Select(sport => sport.Name));

            // select the personal records for the user and display
            await _personalRecordService.SelectPersonalRecords(userId);
            DisplayPersonalRecords();
            DisplayLatestPR();
            if (ExercisePicker.SelectedIndex == 0)
            {
                await DisplayExerciseHistory();
            }
            else
            {
                ExercisePicker.SelectedIndex = 0;
            }

            // count the amount of personal record's the user has
            TotalPRsLabel.Text = _personalRecordService.PersonalRecords.Count.ToString();

            // cound the amount of workout's the user has completed
            int workouts = await _routineEntryService.SelectCompletedWorkouts(userId);
            WorkoutsLabel.Text = workouts.ToString();

            // get the date of the user's last workout
            DateTime? lastWorkout = await _routineEntryService.SelectLastWorkoutDate(userId);

            // if there is a last workout get the date otherwise display n/a
            if (lastWorkout != null)
            {
                ImprovementLabel.Text = lastWorkout.Value.ToShortDateString();
            }
            else
            {
                ImprovementLabel.Text = "N/A";
            }

            // if there is a profile picture for the user display it, otherwise display default
            if (!string.IsNullOrWhiteSpace(member.AvatarUrl))
            {
                AthleteAvatar.Source = ImageSource.FromUri(new Uri(member.AvatarUrl));
            }
            else
            {
                AthleteAvatar.Source = "blank_profile_picture.png";
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error", ex.Message, "OK");
        }
    }

    // 
    private void DisplayPersonalRecords()
    {
        // set workout id's
        Guid cleanId = Guid.Parse("576d09f7-9686-45a2-b3ba-e8753219e0b3");
        Guid backSquatId = Guid.Parse("45db5851-46a2-4711-a0c0-5d307cd9967d");
        Guid benchPressId = Guid.Parse("d9036c3b-b69d-4945-b6d9-13f2b0e97edc");

        // set the personal records
        var records = _personalRecordService.PersonalRecords;

        PersonalRecord? clean = null;
        PersonalRecord? backSquat = null;
        PersonalRecord? benchPress = null;
        
        // set the workout by comparing id
        foreach (PersonalRecord record in records)
        {
            if (record.ExerciseId == cleanId)
            {
                clean = record;
            }
            else if (record.ExerciseId == backSquatId)
            {
                backSquat = record;
            }
            else if (record.ExerciseId == benchPressId)
            {
                benchPress = record;
            }
        }

        // if there is a personal record and weight for each workout display, otehrwise n/a
        if (clean != null && clean.Weight != null)
        {
            CleanLabel.Text = $"{clean.Weight} lbs";
        }
        else
        {
            CleanLabel.Text = "N/A";
        }

        if (backSquat != null && backSquat.Weight != null)
        {
            BackSquatLabel.Text = $"{backSquat.Weight} lbs";
        }
        else
        {
            BackSquatLabel.Text = "N/A";
        }

        if (benchPress != null && benchPress.Weight != null)
        {
            BenchPressLabel.Text = $"{benchPress.Weight} lbs";
        }
        else
        {
            BenchPressLabel.Text = "N/A";
        }
    }

    private void DisplayLatestPR()
    {
        // get the personal records and set to variable
        var records = _personalRecordService.PersonalRecords;

        PersonalRecord? latestPR = null;

        // for each record, get the latest pr
        foreach (PersonalRecord record in records)
        {
            if (record.UpdatedAt != null && record.Weight != null)
            {
                if (latestPR == null || record.UpdatedAt > latestPR.UpdatedAt)
                {
                    latestPR = record;
                }
            }
        }

        if (latestPR == null)
        {
            LatestPRLabel.Text = "N/A";
            LatestPRExerciseLabel.Text = "No records";
            return;
        }

        LatestPRLabel.Text = $"{latestPR.Weight} lbs";

        // compare the id's and display the workout name according to the id
        if (latestPR.ExerciseId == Guid.Parse("576d09f7-9686-45a2-b3ba-e8753219e0b3"))
        {
            LatestPRExerciseLabel.Text = "Clean";
        }
        else if (latestPR.ExerciseId == Guid.Parse("45db5851-46a2-4711-a0c0-5d307cd9967d"))
        {
            LatestPRExerciseLabel.Text = "Back Squat";
        }
        else if (latestPR.ExerciseId == Guid.Parse("d9036c3b-b69d-4945-b6d9-13f2b0e97edc"))
        {
            LatestPRExerciseLabel.Text = "Bench Press";
        }
        else
        {
            // if the id doesn't match set to other
            LatestPRExerciseLabel.Text = "Other exercise";
        }
    }
    public MetricsPage()
    {
        InitializeComponent();
        _personalRecordService = new PersonalRecordService(new PersonalRecordRepository());
        _routineEntryService = new RoutineEntryService(new RoutineEntryRepository());
        _exerciseEntryService = new ExerciseEntryService(new ExerciseEntryRepository());
        _exerciseEntrySetService = new ExerciseEntrySetService(new ExerciseEntrySetRepository());
        _sportService = new SportService(new SportRepository());
        BindingContext = this;
    }

    // When a item from the drop down is selected this method is triggered and
    // fills in the weights depending on which exercise was selected calls 
    // update chart method
    private async void ExercisePicker_SelectedIndexChanged(object? sender, EventArgs e)
    {
        await DisplayExerciseHistory();
    }

    private async Task DisplayExerciseHistory()
    {
        if (!Guid.TryParse(MemberId, out Guid userId))
        {
            return;
        }

        int selectedIndex = ExercisePicker.SelectedIndex;
        Guid exerciseId;

        // set the exercide id to the exercise chosen from the drop down menu
        if (ExercisePicker.SelectedIndex == 0)
        {
            exerciseId = Guid.Parse("d9036c3b-b69d-4945-b6d9-13f2b0e97edc");
        }
        else if (ExercisePicker.SelectedIndex == 1)
        {
            exerciseId = Guid.Parse("45db5851-46a2-4711-a0c0-5d307cd9967d");
        }
        else if (ExercisePicker.SelectedIndex == 2)
        {
            exerciseId = Guid.Parse("576d09f7-9686-45a2-b3ba-e8753219e0b3");
        }
        else
        {
            return;
        }

        try
        {
            // create a history list
            List<ExerciseEntrySet> history = new List<ExerciseEntrySet>();

            var routineEntries = await _routineEntryService.SelectRoutineEntries(userId);


            foreach (RoutineEntry routineEntry in routineEntries)
            {
                var exerciseEntries = await _exerciseEntryService.SelectExerciseEntries(routineEntry.RoutineEntryId, exerciseId);

                foreach (ExerciseEntry exerciseEntry in exerciseEntries)
                {

                    var sets = await _exerciseEntrySetService.SelectExerciseEntrySets(exerciseEntry.ExerciseEntryId);
                    // add each exercise entry to the history 
                    history.AddRange(sets);
                }
            }


            var records = history.Where(entry => entry.Weight.HasValue).Select(entry => (Weight: entry.Weight.Value, Date: entry.EndTime)).ToList();

            foreach (PersonalRecord record in _personalRecordService.PersonalRecords)
            {   
                // add the exercise weight to the records
                if (record.ExerciseId == exerciseId && record.Weight.HasValue && record.UpdatedAt.HasValue)
                {
                    records.Add((record.Weight.Value, record.UpdatedAt.Value));
                }
            }

            // get the records ordered by the date
            records = records.Distinct().OrderBy(record => record.Date).ToList();

            // get the weights and dates from the user's records 
            double[] weights = records.Select(record => record.Weight).ToArray();
            string[] dates = records.Select(record => record.Date.ToString("MM/dd")).ToArray();

            // update the chart 
            if (MemberId == userId.ToString() && ExercisePicker.SelectedIndex == selectedIndex)
            {
                UpdateChart(weights, dates);
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error", ex.Message, "OK");
        }
    }

    // This method takes in the weight points for the chart and uses those to make a 
    // line then sets the xasis as dates. The y axis is automatically 
    // made based off the values in the LineSeries
    private void UpdateChart(double[] weights, string[] dates)
    {
        var accentColor = (Color)Application.Current.Resources["TextAccent"];
        var chartColor = SKColor.Parse(accentColor.ToHex());
        StrengthChart.Series = new ISeries[]
        {
            new LineSeries<double>
            {
                Values = weights,
                Stroke = new SolidColorPaint(chartColor, 3),
                GeometryFill = new SolidColorPaint(chartColor),
                GeometryStroke = new SolidColorPaint(chartColor),
                Fill = null,
                DataLabelsPaint = new SolidColorPaint(chartColor),
                DataLabelsPosition = LiveChartsCore.Measure.DataLabelsPosition.Top,
            }
        };

        // configure the x axis of the chart with dates
        StrengthChart.XAxes = new Axis[]
        {
            new Axis
            {
                Name = "Date",
                Labels = dates
            }
        };

        // configure the y axis of the chart with the user's  weights
        StrengthChart.YAxes = new Axis[]
        {
            new Axis
            {
                Name = "Weight (lbs)",
                MaxLimit = weights.DefaultIfEmpty().Max() + 20
            }
        };
    }

    private async void OnPartialWorkoutsClicked(object sender, EventArgs e)
    {
        if (PartialsLayout.IsVisible)
        {
            PartialsLayout.IsVisible = false;
            return;
        }

        if (!Guid.TryParse(MemberId, out Guid userId))
        {
            return;
        }

        try
        {
            ReportRepository repository = new ReportRepository();

            var report = await repository.BuildReportAsync("Partial Workout Reasons", null, null, new DateOnly(2000, 1, 1), DateOnly.FromDateTime(DateTime.Today));

            var partials = report.Partials.Where(p => p.UserId == userId).ToList();

            if (MemberId != userId.ToString())
            {
                return;
            }

            if (partials.Count == 0)
            {
                return;
            }

            BindableLayout.SetItemsSource(PartialsLayout, partials);

            PartialsLayout.IsVisible = true;
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error", ex.Message, "OK");
        }
    }

    private async void OnHomeClicked(object sender, EventArgs e)
    {
        // Navigate to Home page
        await Shell.Current.GoToAsync(nameof(Homepage), false);
    }

    private async void OnLeaderboardClicked(object sender, EventArgs e)
    {
        // Navigate to Leaderboard page
        await Shell.Current.GoToAsync(nameof(LeaderBoardPage), false);
    }

    private async void OnMetricsClicked(object sender, EventArgs e)
    {
        // Navigate to Metrics page
        await Shell.Current.GoToAsync(nameof(ClassesPage), false);
    }

    private async void OnSettingsClicked(object sender, EventArgs e)
    {
        // navigate to settings page
        await Shell.Current.GoToAsync("SettingsPage", false);
    }

}
