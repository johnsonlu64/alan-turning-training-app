using System;
using TuringTrainer.Models;

namespace TuringTrainer.BusinessLogic;

public interface IOrganizationAnchorExerciseService
{
    Task<List<OrganizationAnchorExercise>> GetAnchorsAsync(Guid organizationId);
    Task<OrganizationAnchorExerciseError> SetAnchorsAsync(Guid organizationId, IReadOnlyList<Guid> exerciseIds);
    Task<OrganizationAnchorExerciseError> RemoveAsync(Guid organizationId, Guid exerciseId);
}