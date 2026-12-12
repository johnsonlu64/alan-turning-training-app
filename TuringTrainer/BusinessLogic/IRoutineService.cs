using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using TuringTrainer.Models;

namespace TuringTrainer.BusinessLogic;

public interface IRoutineService
{
    ObservableCollection<Routine> ClassRoutines { get; }
    Task GetRoutinesInClass(string classId);
    Task<Routine?> GetRoutine(Guid routineId);
    Task<RoutinePersistenceError> InsertRoutine(Routine routine);
    Task<RoutinePersistenceError> UpdateRoutineName(Guid routineId, string name);
    Task<RoutinePersistenceError> DeleteRoutine(Guid routineId);
    Task<List<ExerciseInRoutine>?> LoadExercisesInRoutine(Guid routineId);
    Task<RoutinePersistenceError> SaveExercises(Guid routineId, List<ExerciseInRoutine> records);
}
