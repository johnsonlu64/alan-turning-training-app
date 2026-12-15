using System.Collections.ObjectModel;
using TuringTrainer.Models;

namespace TuringTrainer.Services.Repositories;

public class NotificationRepository : INotificationRepository
{
    private readonly Supabase.Client _client = Database.getClient();

    public ObservableCollection<Notification> Notifications { get; } = new();

    public async Task SelectNotificationsForCoach(Guid coachId, Guid? organizationId)
    {
        Notifications.Clear();

        if (coachId == Guid.Empty)
            return;

        try
        {
            var classesResponse = await _client.From<Class>().Get();
            var classIds = classesResponse.Models
                .Where(schoolClass => schoolClass.CoachId == coachId)
                .Where(schoolClass => !organizationId.HasValue ||
                                      schoolClass.OrganizationId == organizationId.Value)
                .Select(schoolClass => schoolClass.ClassId)
                .ToHashSet();

            if (classIds.Count == 0)
                return;

            var sportsResponse = await _client.From<Sport>().Get();
            var sportClassIds = sportsResponse.Models
                .Where(sport => classIds.Contains(sport.ClassId))
                .ToDictionary(sport => sport.SportId, sport => sport.ClassId);

            var groupsResponse = await _client.From<Group>().Get();
            var coachGroups = groupsResponse.Models
                .Where(group =>
                    (group.ClassId.HasValue && classIds.Contains(group.ClassId.Value)) ||
                    (group.SportId.HasValue && sportClassIds.ContainsKey(group.SportId.Value)))
                .ToList();

            if (coachGroups.Count == 0)
                return;

            var membershipsResponse = await _client.From<UserInGroup>().Get();
            var memberships = membershipsResponse.Models
                .Where(membership => coachGroups.Any(group => group.GroupId == membership.GroupId))
                .ToList();

            var athleteIds = memberships
                .Select(membership => membership.UserId)
                .ToHashSet();

            if (athleteIds.Count == 0)
                return;

            var usersResponse = await _client.From<User>().Get();
            var users = usersResponse.Models
                .Where(user => athleteIds.Contains(user.UserId))
                .ToDictionary(user => user.UserId);

            var exercisesResponse = await _client.From<Exercise>().Get();
            var exercises = exercisesResponse.Models
                .ToDictionary(exercise => exercise.ExerciseId);

            var prsResponse = await _client.From<PersonalRecord>().Get();

            foreach (PersonalRecord personalRecord in prsResponse.Models
                         .Where(record => athleteIds.Contains(record.UserId))
                         .OrderByDescending(record => record.UpdatedAt))
            {
                if (!users.TryGetValue(personalRecord.UserId, out User? athlete) ||
                    !exercises.TryGetValue(personalRecord.ExerciseId, out Exercise? exercise))
                {
                    continue;
                }

                foreach (UserInGroup membership in memberships
                             .Where(membership => membership.UserId == personalRecord.UserId))
                {
                    Notifications.Add(new Notification
                    {
                        Headline = $"{athlete.FirstName} {athlete.LastName} achieved a new {exercise.Name} PR",
                        Detail = personalRecord.Weight.HasValue
                            ? $"{personalRecord.Weight.Value:0.##} lb"
                            : "New personal record",
                        Time = personalRecord.UpdatedAt?.ToString("MMM d, yyyy") ?? "",
                        GroupId = membership.GroupId,
                        Key = string.Join(":",
                            personalRecord.UserId,
                            personalRecord.ExerciseId,
                            membership.GroupId,
                            personalRecord.UpdatedAt?.ToString("O") ?? ""),
                    });
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error fetching coach notifications: " + ex.Message);
        }
    }
}
