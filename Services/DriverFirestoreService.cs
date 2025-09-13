using Google.Cloud.Firestore;
using CampusSafeRide.Models;
using CampusSafeRide.Services.Interfaces;
using CampusSafeRide.Services.Repositories;

namespace CampusSafeRide.Services;

/// <summary>
/// Service interface for Driver operations
/// </summary>
public interface IDriverFirestoreService : IFirestoreRepository<DriverProfile>
{
    Task<DriverProfile?> GetByDriverIdAsync(string driverId);
    Task<DriverProfile?> GetByEmailAsync(string email);
    Task<DriverProfile?> GetByVehicleIdAsync(string vehicleId);
    Task<IEnumerable<DriverProfile>> GetByStatusAsync(DriverAccountStatus status);
    Task<IEnumerable<DriverProfile>> GetPendingApprovalAsync();
    Task<bool> IsDriverIdUniqueAsync(string driverId, string? excludeId = null);
    Task<bool> IsEmailUniqueAsync(string email, string? excludeId = null);
    Task<bool> IsVehicleIdUniqueAsync(string vehicleId, string? excludeId = null);
    Task<bool> ApproveDriverAsync(string driverId, string approvedBy);
    Task<bool> RejectDriverAsync(string driverId, string rejectedBy);
    Task<bool> SuspendDriverAsync(string driverId, string suspendedBy);
}

/// <summary>
/// Firestore service for Driver operations with domain-specific methods
/// </summary>
public class DriverFirestoreService : FirestoreRepository<DriverProfile>, IDriverFirestoreService
{
    public DriverFirestoreService(FirestoreDb firestoreDb, string collectionName) 
        : base(firestoreDb, collectionName)
    {
    }

    public async Task<DriverProfile?> GetByDriverIdAsync(string driverId)
    {
        if (string.IsNullOrWhiteSpace(driverId))
            return null;

        var results = await QueryAsync(query => 
            query.WhereEqualTo("driverId", driverId).Limit(1));
        
        return results.FirstOrDefault();
    }

    public async Task<DriverProfile?> GetByEmailAsync(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return null;

        var results = await QueryAsync(query => 
            query.WhereEqualTo("emailAddress", email.ToLowerInvariant()).Limit(1));
        
        return results.FirstOrDefault();
    }

    public async Task<DriverProfile?> GetByVehicleIdAsync(string vehicleId)
    {
        if (string.IsNullOrWhiteSpace(vehicleId))
            return null;

        var results = await QueryAsync(query => 
            query.WhereEqualTo("assignedKekeId", vehicleId).Limit(1));
        
        return results.FirstOrDefault();
    }

    public async Task<IEnumerable<DriverProfile>> GetByStatusAsync(DriverAccountStatus status)
    {
        return await QueryAsync(query => query.WhereEqualTo("status", status));
    }

    public async Task<IEnumerable<DriverProfile>> GetPendingApprovalAsync()
    {
        return await GetByStatusAsync(DriverAccountStatus.Pending);
    }

    public async Task<bool> IsDriverIdUniqueAsync(string driverId, string? excludeId = null)
    {
        var existing = await GetByDriverIdAsync(driverId);
        return existing == null || (excludeId != null && existing.Id == excludeId);
    }

    public async Task<bool> IsEmailUniqueAsync(string email, string? excludeId = null)
    {
        var existing = await GetByEmailAsync(email);
        return existing == null || (excludeId != null && existing.Id == excludeId);
    }

    public async Task<bool> IsVehicleIdUniqueAsync(string vehicleId, string? excludeId = null)
    {
        var existing = await GetByVehicleIdAsync(vehicleId);
        return existing == null || (excludeId != null && existing.Id == excludeId);
    }

    public async Task<bool> ApproveDriverAsync(string driverId, string approvedBy)
    {
        var driver = await GetByDriverIdAsync(driverId);
        if (driver == null)
            return false;

        driver.Status = DriverAccountStatus.Active;
        driver.ApprovedAt = Timestamp.GetCurrentTimestamp();
        driver.ApprovedBy = approvedBy;
        driver.UpdateTimestamp();

        return await UpdateAsync(driver);
    }

    public async Task<bool> RejectDriverAsync(string driverId, string rejectedBy)
    {
        var driver = await GetByDriverIdAsync(driverId);
        if (driver == null)
            return false;

        driver.Status = DriverAccountStatus.Rejected;
        driver.ApprovedBy = rejectedBy; // Track who made the decision
        driver.UpdateTimestamp();

        return await UpdateAsync(driver);
    }

    public async Task<bool> SuspendDriverAsync(string driverId, string suspendedBy)
    {
        var driver = await GetByDriverIdAsync(driverId);
        if (driver == null)
            return false;

        driver.Status = DriverAccountStatus.Suspended;
        driver.ApprovedBy = suspendedBy; // Track who made the decision
        driver.UpdateTimestamp();

        return await UpdateAsync(driver);
    }
}