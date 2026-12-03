using System;
using TuringTrainer.Models;

namespace TuringTrainer.Services.Repositories;

public class OrganizationAnchorExerciseRepository : IOrganizationAnchorExerciseRepository
{
    private readonly Supabase.Client _client = Database.getClient();

    public async Task<List<OrganizationAnchorExercise>> GetByOrganizationAsync(Guid organizationId)
    {
        try
        {
            var response = await _client.From<OrganizationAnchorExercise>()
                .Where(row => row.OrganizationId == organizationId)
                .Get();

            return response.Models.ToList();
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error fetching organization anchors: " + ex.Message);
            return new List<OrganizationAnchorExercise>();
        }
    }

    public async Task<bool> UpsertAsync(OrganizationAnchorExercise row)
    {
        try
        {
            if (row.Id != Guid.Empty)
            {
                await _client.From<OrganizationAnchorExercise>().Update(row);
            }
            else
            {
                row.Id = Guid.NewGuid();
                await _client.From<OrganizationAnchorExercise>().Insert(row);
            }

            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error writing organization anchor: " + ex.Message);
            return false;
        }
    }

    public async Task<bool> DeleteAsync(Guid organizationAnchorExerciseId)
    {
        try
        {
            await _client.From<OrganizationAnchorExercise>()
                .Where(row => row.Id == organizationAnchorExerciseId)
                .Delete();

            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error deleting organization anchor: " + ex.Message);
            return false;
        }
    }

    public async Task<bool> ExistsAsync(Guid organizationId, Guid exerciseId)
    {
        try
        {
            var response = await _client.From<OrganizationAnchorExercise>()
                .Where(row => row.OrganizationId == organizationId)
                .Where(row => row.ExerciseId == exerciseId)
                .Get();

            return response.Models.Any();
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error checking organization anchor existence: " + ex.Message);
            return false;
        }
    }
}