using System.Collections.Generic;
using System.Collections.ObjectModel;
using TuringTrainer.Models;

namespace TuringTrainer.Services.Repositories;

public class RoutineRepository : IRoutineRepository
{
    private readonly Supabase.Client _client = Database.getClient();

    public ObservableCollection<Routine> ClassRoutines { get; private set; } = new();

    public async Task SelectRoutinesByClass(string classId)
    {
        try
        {
            ClassRoutines.Clear();

            if (!Guid.TryParse(classId, out Guid classGuid))
            {
                return;
            }

            var response = await _client.From<Routine>().Where(routine => routine.ClassId == classGuid).Get();

            foreach (var routine in response.Models)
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

    public async Task<Routine?> SelectRoutineById(Guid routineId)
    {
        try
        {
            var response = await _client.From<Routine>().Where(routine => routine.RoutineId == routineId).Get();
            return response.Models.FirstOrDefault();
        }
        catch (Exception)
        {
            return null;
        }
    }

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

    public async Task<List<ExerciseInRoutine>?> SelectExercisesInRoutine(Guid routineId)
    {
        try
        {
            var response = await _client.From<ExerciseInRoutine>()
                .Where(record => record.RoutineId == routineId)
                .Get();
            return response.Models.ToList();
        }
        catch (Exception ex)
        {
            return null;
        }
    }

    public async Task<RoutinePersistenceError> InsertExerciseInRoutine(ExerciseInRoutine record)
    {
        try
        {
            await _client.From<ExerciseInRoutine>().Insert(record);
            return RoutinePersistenceError.NoError;
        }
        catch (Exception ex)
        {
            return RoutinePersistenceError.DBWriteError;
        }
    }

    public async Task<RoutinePersistenceError> UpdateExerciseInRoutine(ExerciseInRoutine record)
    {
        try
        {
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

    public async Task<RoutinePersistenceError> DeleteExerciseInRoutine(ExerciseInRoutine record)
    {
        try
        {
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
