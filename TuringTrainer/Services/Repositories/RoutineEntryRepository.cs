using TuringTrainer.Models;

namespace TuringTrainer.Services.Repositories;

// Loads in Routine objects from the external database
public class RoutineEntryRepository : IRoutineEntryRepository
{
    private readonly Supabase.Client _client = Database.getClient();

    /// <summary>
    /// Gets count of routines that are completed by the user
    /// </summary>
    /// <param name="userId">the user id</param>
    /// <returns>the count of routine entries as an int</returns>
    public async Task<int> SelectCompletedWorkouts(Guid userId)
    {   
        var response = await _client.From<RoutineEntry>().Where(entry => entry.UserId == userId).Where(entry => entry.Status == "completed").Get();
        return response.Models.Count;
    }

    /// <summary>
    /// Gets the date of the most recent completed workout
    /// </summary>
    /// <param name="userId">the user id</param>
    /// <returns>the datetime of the most recent workout</returns>
    public async Task<DateTime?> SelectLastWorkoutDate(Guid userId)
    {
        // Gets the workout object 
        var response = await _client.From<RoutineEntry>().Where(entry => entry.UserId == userId).Where(entry => entry.Status == "completed").Get();

        DateTime? lastWorkout = null;
        foreach (RoutineEntry entry in response.Models) // Grabs the most recent workout by date
        {
            if (lastWorkout == null || entry.EndTime > lastWorkout)
            {
                lastWorkout = entry.EndTime;
            }
        }

        return lastWorkout;
    }

    /// <summary>
    /// select all completed routine entries for a user
    /// </summary>
    /// <param name="userId">the user id</param>
    /// <returns>the routine entry objects for the user</returns>
    public async Task<List<RoutineEntry>> SelectRoutineEntries(Guid userId)
    {
        // gets all routines when they have status complete
        var response = await _client.From<RoutineEntry>().Where(entry => entry.UserId == userId).Where(entry => entry.Status == "completed").Get();

        return response.Models;
    }
}