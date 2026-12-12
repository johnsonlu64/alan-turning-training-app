using System.Collections.ObjectModel;
using TuringTrainer.Models;
using TuringTrainer.Services.Repositories;

namespace TuringTrainer.BusinessLogic;

public class RoutineService : IRoutineService
{
    private readonly IRoutineRepository _routineRepository;
    private readonly IExerciseService _exerciseService;

    public RoutineService(IRoutineRepository routineRepository, IExerciseService exerciseService)
    {
        _routineRepository = routineRepository;
        _exerciseService = exerciseService;
    }

    public RoutineService(IRoutineRepository routineRepository)
        : this(routineRepository, new ExerciseService(new ExerciseRepository()))
    {
    }

    public ObservableCollection<Routine> ClassRoutines => _routineRepository.ClassRoutines;

    public async Task GetRoutinesInClass(string classId)
    {
        await _routineRepository.SelectRoutinesByClass(classId);
    }

    public async Task<Routine?> GetRoutine(Guid routineId)
    {
        if (routineId == Guid.Empty) return null;

        try
        {
            return await _routineRepository.SelectRoutineById(routineId);
        }
        catch (Exception)
        {
            return null;
        }
    }

    public async Task<RoutinePersistenceError> InsertRoutine(Routine routine)
    {
        if (routine == null || routine.RoutineId == Guid.Empty)
            return RoutinePersistenceError.InvalidRoutineId;

        if (routine.ClassId == Guid.Empty)
            return RoutinePersistenceError.InvalidRoutineId;

        if (string.IsNullOrWhiteSpace(routine.Name))
            return RoutinePersistenceError.DBWriteError;

        routine.Name = routine.Name.Trim();
        return await _routineRepository.InsertRoutine(routine);
    }

    public async Task<RoutinePersistenceError> UpdateRoutineName(Guid routineId, string name)
    {
        if (routineId == Guid.Empty)
            return RoutinePersistenceError.InvalidRoutineId;

        if (string.IsNullOrWhiteSpace(name))
            return RoutinePersistenceError.DBWriteError;

        return await _routineRepository.UpdateRoutineName(routineId, name.Trim());
    }

    public async Task<RoutinePersistenceError> DeleteRoutine(Guid routineId)
    {
        if (routineId == Guid.Empty)
            return RoutinePersistenceError.InvalidRoutineId;

        return await _routineRepository.DeleteRoutine(routineId);
    }

    public async Task<List<ExerciseInRoutine>?> LoadExercisesInRoutine(Guid routineId)
    {
        try
        {
            if (routineId == Guid.Empty) return new List<ExerciseInRoutine>();

            List<ExerciseInRoutine>? rows = await _routineRepository.SelectExercisesInRoutine(routineId);
            if (rows == null) return null;

            await _exerciseService.SelectAllExercises();

            for (int i = 0; i < rows.Count; i++)
            {
                ExerciseInRoutine row = rows[i];
                Exercise? exercise = _exerciseService.Exercises
                    .FirstOrDefault(candidate => candidate.ExerciseId == row.ExerciseId);

                row.Unit = exercise?.Unit ?? UnitTypeCode.Reps;
                row.ApplySets();
                row.Name = exercise?.Name ?? "Exercise";
                row.Renumber(i + 1);
            }

            return rows;
        }
        catch (Exception)
        {
            return null;
        }
    }

    public async Task<RoutinePersistenceError> SaveExercises(Guid routineId, List<ExerciseInRoutine> records)
    {
        if (routineId == Guid.Empty) return RoutinePersistenceError.InvalidRoutineId;

        try
        {
            List<ExerciseInRoutine>? existing = await _routineRepository.SelectExercisesInRoutine(routineId);
            if (existing == null) return RoutinePersistenceError.DBWriteError;

            HashSet<Guid> incomingIds = records.Select(record => record.ExerciseId).ToHashSet();

            foreach (ExerciseInRoutine record in records)
            {
                record.RoutineId = routineId;
                record.CommitSets();
                RoutinePersistenceError error;
                if (existing.Any(row => row.ExerciseId == record.ExerciseId))
                    error = await _routineRepository.UpdateExerciseInRoutine(record);
                else
                    error = await _routineRepository.InsertExerciseInRoutine(record);

                if (error != RoutinePersistenceError.NoError) return error;
            }

            foreach (ExerciseInRoutine row in existing)
            {
                if (incomingIds.Contains(row.ExerciseId)) continue;

                RoutinePersistenceError error = await _routineRepository.DeleteExerciseInRoutine(row);
                if (error != RoutinePersistenceError.NoError) return error;
            }

            return RoutinePersistenceError.NoError;
        }
        catch (Exception)
        {
            return RoutinePersistenceError.DBWriteError;
        }
    }
}
