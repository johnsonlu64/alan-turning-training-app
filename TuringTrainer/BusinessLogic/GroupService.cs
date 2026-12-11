using TuringTrainer.Models;
using TuringTrainer.Services.Repositories;

namespace TuringTrainer.BusinessLogic;

/// <summary>
/// Provides business logic for managing groups and their associated students.
/// Depends on an IGroupRepository for data access operations.
/// </summary>
public class GroupService : IGroupService
{
    private readonly IGroupRepository _groupRepository; // Dependency on the group repository for data access
    public GroupService(IGroupRepository groupRepository)
    {
        _groupRepository = groupRepository; // Initialize the group repository dependency
    }

    /// <summary>
    /// Selects all groups associated with a specific coach.
    /// </summary>
    /// <param name="coachId"></param>
    /// <returns></returns>
	public async Task SelectAllGroupsByCoach(Guid coachId)
    {
        if (coachId == Guid.Empty)
        {
            return;
        }

        await _groupRepository.SelectAllGroupsByCoach(coachId);
    }

    /// <summary>
    /// Selects a specific group by its unique identifier.
    /// </summary>
    /// <param name="groupId"></param>
    /// <returns></returns>
    public async Task<Group?> SelectGroup(Guid groupId)
    {
        if (groupId == Guid.Empty)
        {
            return null;
        }

        return await _groupRepository.SelectGroup(groupId);
    }

    /// <summary>
    /// Selects all students associated with a specific group.
    /// </summary>
    /// <param name="groupId"></param>
    /// <returns></returns>
    public async Task SelectStudentsByGroup(Guid groupId)
    {
        if (groupId == Guid.Empty)
        {
            return;
        }

        await _groupRepository.SelectStudentsByGroup(groupId);
    }

    /// <summary>
    /// Inserts students into a specific group, validating the group ID and student IDs before performing the operation.
    /// Returns a GroupAdditionError indicating the result of the operation.
    /// </summary>
    /// <param name="groupId"></param>
    /// <param name="studentIds"></param>
    /// <returns></returns>
    public async Task<GroupAdditionError> InsertStudentsIntoGroup(
        Guid groupId, IList<Guid> studentIds)
    {
        if (groupId == Guid.Empty)
        {
            return GroupAdditionError.InvalidGroupId;
        }

        List<Guid> validIds = new List<Guid>();

        if (studentIds == null)
        {
            return GroupAdditionError.InvalidStudentList;
        }

        foreach (var id in studentIds)
        {
            if (id != Guid.Empty && !validIds.Contains(id))
            {
                validIds.Add(id);
            }
        }

        if (validIds.Count == 0)
        {
            return GroupAdditionError.InvalidStudentList;
        }

        return await _groupRepository.InsertStudentsIntoGroup(groupId, validIds);
    }
}