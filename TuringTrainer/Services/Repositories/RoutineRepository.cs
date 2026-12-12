using System.Collections.Generic;
using System.Collections.ObjectModel;
using TuringTrainer.Models;

namespace TuringTrainer.Services.Repositories;

public class RoutineRepository : IRoutineRepository
{
    private readonly Supabase.Client _client = Database.getClient();

    public ObservableCollection<Routine> ClassRoutines { get; private set; } = new();

    /// <summary>
    /// Gets the routines for a class
    /// </summary>
    /// <param name="classId">the class id</param>
    /// <returns>Routine objects</returns>
    public async Task SelectRoutinesByClass(string classId)
    {
        try
        {
            ClassRoutines.Clear(); // clears the class routine array for UI refresh

            if (!Guid.TryParse(classId, out Guid classGuid)) // validate classId is GUID
            {
                return;
            }

            // Get all routines that have the associated class id
            var response = await _client.From<Routine>().Where(routine => routine.ClassId == classGuid).Get();

            foreach (var routine in response.Models) // extract and fill routine array with response routines
            {
                ClassRoutines.Add(routine);
            }
        }
        catch (Exception ex)
        {
            ClassRoutines.Clear();
            Console.WriteLine("Error fetching routines by class: " + ex.Message);
        }
    }


    /// <summary>
    /// Gets a routine object by its id
    /// </summary>
    /// <param name="routineId">Id of the routine</param>
    /// <returns>The routine object</returns>
    public async Task<Routine?> SelectRoutineById(Guid routineId)
    {
        try
        {
            // retrieve the routine object that is equal to the routine id
            var response = await _client.From<Routine>().Where(routine => routine.RoutineId == routineId).Get();
            return response.Models.FirstOrDefault(); // take the first/only response (to confirm singluar reponse)
        }
        catch (Exception)
        {
            return null;
        }
    }
    
    /// <summary>
    /// Adds a new routine to the database
    /// </summary>
    /// <param name="routine">Routine object to add</param>
    /// <returns>Routine persistence error based on change state</returns>
    public async Task<RoutinePersistenceError> InsertRoutine(Routine routine)
    {
        try
        {
            await _client.From<Routine>().Insert(routine);
            return RoutinePersistenceError.NoError;
        }
        catch (Exception ex)
        {
            Console.WriteLine("Routine insert failed, {0}", ex);
            return RoutinePersistenceError.DBWriteError;
        }
    }

    /// <summary>
    /// Updates name of routine in database
    /// </summary>
    /// <param name="routineId">Id of the routine to rename</param>
    /// <param name="name">New name of the routine</param>
    /// <returns>Routine persistence error based on change state</returns>
    public async Task<RoutinePersistenceError> UpdateRoutineName(Guid routineId, string name)
    {
        try
        {
            await _client.From<Routine>()
                .Where(routine => routine.RoutineId == routineId)
                .Set(routine => routine.Name, name)
                .Update();

            return RoutinePersistenceError.NoError;
        }
        catch (Exception ex)
        {
            Console.WriteLine("Routine update failed, {0}", ex);
            return RoutinePersistenceError.DBWriteError;
        }
    }

    /// <summary>
    /// Deletes a routine from the database
    /// </summary>
    /// <param name="routineId">Id of routine to delete</param>
    /// <returns>Routine persistence error based on change state</returns>
    public async Task<RoutinePersistenceError> DeleteRoutine(Guid routineId)
    {
        try
        {
            var entries = await _client.From<ExerciseInRoutine>()
                .Where(row => row.RoutineId == routineId)
                .Get();
            foreach (ExerciseInRoutine entry in entries.Models)
                await _client.From<ExerciseInRoutine>().Delete(entry);

            var response = await _client.From<Routine>()
                .Where(routine => routine.RoutineId == routineId)
                .Get();
            Routine? routine = response.Models.FirstOrDefault();
            if (routine != null)
                await _client.From<Routine>().Delete(routine);

            return RoutinePersistenceError.NoError;
        }
        catch (Exception ex)
        {
            Console.WriteLine("Routine delete failed, {0}", ex);
            return RoutinePersistenceError.DBWriteError;
        }
    }

    /// <summary>
    /// Gets an array of exercises that are connected to the given routine id
    /// </summary>
    /// <param name="routineId">id of the routine</param>
    /// <returns>Array of exercise in routine objects</returns>
    public async Task<List<ExerciseInRoutine>?> SelectExercisesInRoutine(Guid routineId)
    {
        try
        {
            // Return all of the exercise in routine objects if they have the routineId foreign key
            var response = await _client.From<ExerciseInRoutine>()
                .Where(record => record.RoutineId == routineId)
                .Get();
            return response.Models.ToList(); // Convert the reponse to a List
        }
        catch (Exception ex)
        {
            return null;
        }
    }

    /// <summary>
    /// Inserts an exercise in routine object, connecting exercise into a routine
    /// </summary>
    /// <param name="record">the ExerciseInRoutine object</param>
    /// <returns>Routine persistence error; with the error state</returns>
    public async Task<RoutinePersistenceError> InsertExerciseInRoutine(ExerciseInRoutine record)
    {
        try
        {
            // Inserts the ExerciseInRoutine object into the database
            await _client.From<ExerciseInRoutine>().Insert(record);
            return RoutinePersistenceError.NoError;
        }
        catch (Exception ex)
        {
            return RoutinePersistenceError.DBWriteError;
        }
    }

    /// <summary>
    /// Update an exericse in routine object
    /// </summary>
    /// <param name="record">The new exercise in routine object with updates</param>
    /// <returns>Routine persistence error; with the error state</returns>
    public async Task<RoutinePersistenceError> UpdateExerciseInRoutine(ExerciseInRoutine record)
    {
        try
        {
            // Updates the columns for the exercise in routine object based on the exercise in routine object
            await _client.From<ExerciseInRoutine>()
                .Where(row => row.RoutineId == record.RoutineId && row.ExerciseId == record.ExerciseId)
                .Set(row => row.SetScheme, record.SetScheme)
                .Set(row => row.AnchorExerciseId, record.AnchorExerciseId)
                .Set(row => row.IsPreworkout, record.IsPreworkout)
                .Set(row => row.RestSeconds, record.RestSeconds)
                .Update();
            return RoutinePersistenceError.NoError;
        }
        catch (Exception ex)
        {
            return RoutinePersistenceError.DBWriteError;
        }
    }

    /// <summary>
    /// Deletes an exercise in routine object
    /// </summary>
    /// <param name="record">The exercise in routine object to delete</param>
    /// <returns>Routine persistence error; with the error state</returns>
    public async Task<RoutinePersistenceError> DeleteExerciseInRoutine(ExerciseInRoutine record)
    {
        try
        {
            // Deletes the exercise in routine object if it matches the column values exactly
            await _client.From<ExerciseInRoutine>()
                .Where(row => row.RoutineId == record.RoutineId && row.ExerciseId == record.ExerciseId)
                .Delete();
            return RoutinePersistenceError.NoError;
        }
        catch (Exception ex)
        {
            return RoutinePersistenceError.DBWriteError;
        }
    }
}
