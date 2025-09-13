using Google.Cloud.Firestore;
using CampusSafeRide.Models;
using CampusSafeRide.Services.Interfaces;
using CampusSafeRide.Services.Repositories;

namespace CampusSafeRide.Services;

/// <summary>
/// Service interface for Student operations
/// </summary>
public interface IStudentFirestoreService : IFirestoreRepository<StudentProfile>
{
    Task<StudentProfile?> GetByMatriculationNumberAsync(string matriculationNumber);
    Task<StudentProfile?> GetByEmailAsync(string email);
    Task<IEnumerable<StudentProfile>> GetByFacultyAsync(string faculty);
    Task<IEnumerable<StudentProfile>> GetByDepartmentAsync(string department);
    Task<bool> IsMatriculationNumberUniqueAsync(string matriculationNumber, string? excludeId = null);
    Task<bool> IsEmailUniqueAsync(string email, string? excludeId = null);
}

/// <summary>
/// Firestore service for Student operations with domain-specific methods
/// </summary>
public class StudentFirestoreService : FirestoreRepository<StudentProfile>, IStudentFirestoreService
{
    public StudentFirestoreService(FirestoreDb firestoreDb, string collectionName) 
        : base(firestoreDb, collectionName)
    {
    }

    public async Task<StudentProfile?> GetByMatriculationNumberAsync(string matriculationNumber)
    {
        if (string.IsNullOrWhiteSpace(matriculationNumber))
            return null;

        var results = await QueryAsync(query => 
            query.WhereEqualTo("matriculationNumber", matriculationNumber).Limit(1));
        
        return results.FirstOrDefault();
    }

    public async Task<StudentProfile?> GetByEmailAsync(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return null;

        var results = await QueryAsync(query => 
            query.WhereEqualTo("emailAddress", email.ToLowerInvariant()).Limit(1));
        
        return results.FirstOrDefault();
    }

    public async Task<IEnumerable<StudentProfile>> GetByFacultyAsync(string faculty)
    {
        if (string.IsNullOrWhiteSpace(faculty))
            return Enumerable.Empty<StudentProfile>();

        return await QueryAsync(query => query.WhereEqualTo("faculty", faculty));
    }

    public async Task<IEnumerable<StudentProfile>> GetByDepartmentAsync(string department)
    {
        if (string.IsNullOrWhiteSpace(department))
            return Enumerable.Empty<StudentProfile>();

        return await QueryAsync(query => query.WhereEqualTo("department", department));
    }

    public async Task<bool> IsMatriculationNumberUniqueAsync(string matriculationNumber, string? excludeId = null)
    {
        var existing = await GetByMatriculationNumberAsync(matriculationNumber);
        return existing == null || (excludeId != null && existing.Id == excludeId);
    }

    public async Task<bool> IsEmailUniqueAsync(string email, string? excludeId = null)
    {
        var existing = await GetByEmailAsync(email);
        return existing == null || (excludeId != null && existing.Id == excludeId);
    }
}