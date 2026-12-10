using TuringTrainer.Models;

namespace TuringTrainer.BusinessLogic;

/// <summary>
/// Defines interface for group related business logic operations, including selecting groups and managing students within groups.
/// </summary>
public interface IGroupService
{
    Task SelectAllGroupsByCoach(Guid coachId); // Selects all groups associated with a specific coach
    Task<Group?> SelectGroup(Guid groupId); // Selects a specific group by its unique identifier
    Task SelectStudentsByGroup(Guid groupId); // Selects all students associated with a specific group
    Task<GroupAdditionError> InsertStudentsIntoGroup(Guid groupId, IList<Guid> studentIds); // Inserts students into a specific group
}