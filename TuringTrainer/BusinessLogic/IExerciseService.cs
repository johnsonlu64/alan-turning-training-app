using System.Collections.ObjectModel;
using TuringTrainer.Models;

namespace TuringTrainer.BusinessLogic;

public interface IExerciseService
{
    ObservableCollection<Exercise> Exercises { get; }
    Task SelectAllExercises();
    Task<Exercise?> SelectExercise(Guid exerciseId);
    Task<ExerciseAdditionError> InsertExercise(Exercise exercise);
    Task<ExerciseInRoutineAdditionError> AddExercisesToRoutine(Guid routineId, IReadOnlyList<Exercise> exercises);
    Task<ExerciseEditError> UpdateExercise(Exercise exercise, string name);
    Task<ExerciseDeletionError> DeleteExercise(Exercise exercise);
}
