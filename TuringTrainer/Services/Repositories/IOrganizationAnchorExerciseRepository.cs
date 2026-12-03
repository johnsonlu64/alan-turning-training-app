using System;
using TuringTrainer.Models;

namespace TuringTrainer.Services.Repositories;

public interface IOrganizationAnchorExerciseRepository
{
    Task<List<OrganizationAnchorExercise>> GetByOrganizationAsync(Guid organizationId);
    Task<bool> UpsertAsync(OrganizationAnchorExercise row);
    Task<bool> DeleteAsync(Guid organizationAnchorExerciseId);
    Task<bool> ExistsAsync(Guid organizationId, Guid exerciseId);
}