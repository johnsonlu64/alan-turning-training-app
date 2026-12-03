using System;
using TuringTrainer.Models;

namespace TuringTrainer.BusinessLogic;

public interface IOrganizationExerciseMetadataService
{
    Task<OrganizationExerciseConfigurationSummary> GetConfigurationAsync(Guid organizationId);
    Task<List<OrganizationExerciseMetadata>> GetMetadataAsync(Guid organizationId);
    Task<OrganizationExerciseMetadata?> GetMetadataAsync(Guid organizationId, Guid exerciseId);
    Task<string> GetNoteAsync(Guid organizationId, Guid exerciseId);
    Task<OrganizationExerciseMetadataError> SetNoteAsync(Guid organizationId, Guid exerciseId, string? text);
    Task<OrganizationExerciseMetadataError> SetDerivedMaxAsync(Guid organizationId, Guid childExerciseId, Guid parentExerciseId, double multiplier);
    Task<OrganizationExerciseMetadataError> SetWorkingMaxAsync(Guid organizationId, Guid exerciseId, double coefficient, Guid anchorExerciseId);
    Task<OrganizationExerciseMetadataError> DeleteAsync(Guid organizationId, Guid exerciseId);
}
