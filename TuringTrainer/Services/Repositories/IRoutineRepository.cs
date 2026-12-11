using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using TuringTrainer.Models;

namespace TuringTrainer.Services.Repositories;

public interface IRoutineRepository
{
    ObservableCollection<Routine> ClassRoutines { get; }
    Task SelectRoutinesByClass(string classId);
    Task<Routine?> SelectRoutineById(Guid id);
    Task<RoutinePersistenceError> InsertRoutine(Routine routine);
    Task<RoutinePersistenceError> UpdateRoutineName(Guid routineId, string name);
    Task<RoutinePersistenceError> DeleteRoutine(Guid routineId);
    Task<List<ExerciseInRoutine>?> SelectExercisesInRoutine(Guid routineId);
    Task<RoutinePersistenceError> InsertExerciseInRoutine(ExerciseInRoutine record);
    Task<RoutinePersistenceError> UpdateExerciseInRoutine(ExerciseInRoutine record);
    Task<RoutinePersistenceError> DeleteExerciseInRoutine(ExerciseInRoutine record);
}
