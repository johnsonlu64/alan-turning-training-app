using System.Collections.ObjectModel;
using TuringTrainer.Models;

namespace TuringTrainer.Services.Repositories;

public class ClassRepository : IClassRepository
{
    private readonly Supabase.Client _client = Database.getClient();

    public ObservableCollection<Class> Classes { get; } = new();

    public async Task SelectClassesByCoachAsync(Guid coachId)
    {
        Classes.Clear();

        if (coachId == Guid.Empty)
            return;

        var response = await _client
            .From<Class>()
            .Where(schoolClass => schoolClass.CoachId == coachId)
            .Get();

        Classes.Clear();
        foreach (var schoolClass in response.Models)
        {
            Classes.Add(schoolClass);
        }
    }

    public async Task<Class> AddClassAsync(Class newClass)
    {

        if (newClass == null)
            throw new ArgumentNullException(nameof(newClass));

        if (newClass.CoachId == Guid.Empty)
            throw new ArgumentException("Coach is required. Sign in before creating a class.");

        if (newClass.OrganizationId == Guid.Empty)
            throw new ArgumentException("Organization required.");

        if (string.IsNullOrWhiteSpace(newClass.Name))
            throw new ArgumentException("Class name is required.");

        if (newClass.ClassId == Guid.Empty)
            newClass.ClassId = Guid.NewGuid();

        newClass.Name = newClass.Name.Trim();

        var response = await _client.From<Class>().Insert(newClass);
        var insertedClass = response.Models.FirstOrDefault();
        if (insertedClass is null)
        {
            throw new InvalidOperationException("The class was not returned after insertion.");
        }

        Classes.Add(insertedClass);
        return insertedClass;
    }

    public async Task<ClassError> UpdateClassAsync(Guid classId, string name)
    {
        if (classId == Guid.Empty)
            return ClassError.InvalidClassId;

        if (string.IsNullOrWhiteSpace(name))
            return ClassError.InvalidName;

        string trimmedName = name.Trim();

        try
        {
            var response = await _client.From<Class>()
                .Where(schoolClass => schoolClass.ClassId == classId)
                .Set(schoolClass => schoolClass.Name, trimmedName)
                .Update();

            if (response.Models.Count == 0)
                return ClassError.DBWriteError;

            Class? cached = Classes.FirstOrDefault(schoolClass => schoolClass.ClassId == classId);
            if (cached != null)
                cached.Name = trimmedName;

            return ClassError.NoError;
        }
        catch (Exception ex)
        {
            Console.WriteLine("Class update failed, {0}", ex);
            return ClassError.DBWriteError;
        }
    }

    public async Task<ClassError> DeleteClassAsync(Guid classId)
    {
        if (classId == Guid.Empty)
            return ClassError.InvalidClassId;

        try
        {
            var classGroups = await _client.From<Group>()
                .Where(group => group.ClassId == classId)
                .Get();
            if (classGroups.Models.Count > 0)
                return ClassError.ReferencedByGroup;

            var sports = await _client.From<Sport>()
                .Where(sport => sport.ClassId == classId)
                .Get();

            foreach (Sport sport in sports.Models)
            {
                var sportGroups = await _client.From<Group>()
                    .Where(group => group.SportId == sport.SportId)
                    .Get();
                if (sportGroups.Models.Count > 0)
                    return ClassError.ReferencedByGroup;
            }

            var enrollments = await _client.From<ClassStudent>()
                .Where(row => row.ClassId == classId)
                .Get();
            foreach (ClassStudent enrollment in enrollments.Models)
                await _client.From<ClassStudent>().Delete(enrollment);

            foreach (Sport sport in sports.Models)
                await _client.From<Sport>().Delete(sport);

            var routines = await _client.From<Routine>()
                .Where(routine => routine.ClassId == classId)
                .Get();
            foreach (Routine routine in routines.Models)
            {
                var entries = await _client.From<ExerciseInRoutine>()
                    .Where(row => row.RoutineId == routine.RoutineId)
                    .Get();
                foreach (ExerciseInRoutine entry in entries.Models)
                    await _client.From<ExerciseInRoutine>().Delete(entry);

                await _client.From<Routine>().Delete(routine);
            }

            var classes = await _client.From<Class>()
                .Where(schoolClass => schoolClass.ClassId == classId)
                .Get();
            foreach (Class schoolClass in classes.Models)
                await _client.From<Class>().Delete(schoolClass);

            Class? cached = Classes.FirstOrDefault(schoolClass => schoolClass.ClassId == classId);
            if (cached != null)
                Classes.Remove(cached);

            return ClassError.NoError;
        }
        catch (Exception ex)
        {
            Console.WriteLine("Class delete failed, {0}", ex);
            return ClassError.DBWriteError;
        }
    }
}
