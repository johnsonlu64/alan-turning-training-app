using System;
using TuringTrainer.Models;

namespace TuringTrainer.Services.Repositories;

public interface IOrganizationExerciseMetadataRepository
{
    Task<List<OrganizationExerciseMetadata>> GetByOrganizationAsync(Guid organizationId);
    Task<OrganizationExerciseMetadata?> GetAsync(Guid organizationId, Guid exerciseId);
    Task<bool> UpsertAsync(OrganizationExerciseMetadata row);
    Task<bool> DeleteAsync(Guid organizationExerciseMetadataId);
}
