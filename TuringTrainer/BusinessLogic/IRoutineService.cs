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
    Task<List<ExerciseInRoutine>?> LoadExercisesInRoutine(Guid routineId);
    Task<RoutinePersistenceError> SaveExercises(Guid routineId, List<ExerciseInRoutine> records);
}
