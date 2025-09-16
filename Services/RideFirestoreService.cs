using Google.Cloud.Firestore;
using CampusSafeRide.Models;
using CampusSafeRide.Services.Interfaces;
using CampusSafeRide.Services.Repositories;

namespace CampusSafeRide.Services;

/// <summary>
/// Service interface for Ride operations
/// </summary>
public interface IRideFirestoreService : IFirestoreRepository<Ride>
{
    Task<IEnumerable<Ride>> GetByStudentIdAsync(string studentId);
    Task<IEnumerable<Ride>> GetByDriverIdAsync(string driverId);
    Task<IEnumerable<Ride>> GetByVehicleIdAsync(string vehicleId);
    Task<IEnumerable<Ride>> GetByDateRangeAsync(DateTime startDate, DateTime endDate);
    Task<IEnumerable<Ride>> GetByStatusAsync(RideStatus status);
    Task<IEnumerable<Ride>> GetTodaysRidesAsync();
    Task<long> GetRideCountByStudentAsync(string studentId);
    Task<long> GetRideCountByDriverAsync(string driverId);
    Task<Dictionary<string, long>> GetRideStatsByDateRangeAsync(DateTime startDate, DateTime endDate);
}

/// <summary>
/// Firestore service for Ride operations with domain-specific methods
/// </summary>
public class RideFirestoreService : FirestoreRepository<Ride>, IRideFirestoreService
{
    private const string CollectionName = "rides";

    public RideFirestoreService(FirestoreDb firestoreDb)
        : base(firestoreDb, CollectionName)
    {
    }

    public async Task<IEnumerable<Ride>> GetByStudentIdAsync(string studentId)
    {
        if (string.IsNullOrWhiteSpace(studentId))
            return Enumerable.Empty<Ride>();

        return await QueryAsync(query => 
            query.WhereEqualTo("studentId", studentId)
                 .OrderByDescending("timestamp"));
    }

    public async Task<IEnumerable<Ride>> GetByDriverIdAsync(string driverId)
    {
        if (string.IsNullOrWhiteSpace(driverId))
            return Enumerable.Empty<Ride>();

        return await QueryAsync(query => 
            query.WhereEqualTo("driverId", driverId)
                 .OrderByDescending("timestamp"));
    }

    public async Task<IEnumerable<Ride>> GetByVehicleIdAsync(string vehicleId)
    {
        if (string.IsNullOrWhiteSpace(vehicleId))
            return Enumerable.Empty<Ride>();

        return await QueryAsync(query => 
            query.WhereEqualTo("vehicleId", vehicleId)
                 .OrderByDescending("timestamp"));
    }

    public async Task<IEnumerable<Ride>> GetByDateRangeAsync(DateTime startDate, DateTime endDate)
    {
        var startTimestamp = Timestamp.FromDateTime(startDate.ToUniversalTime());
        var endTimestamp = Timestamp.FromDateTime(endDate.ToUniversalTime());

        return await QueryAsync(query => 
            query.WhereGreaterThanOrEqualTo("timestamp", startTimestamp)
                 .WhereLessThanOrEqualTo("timestamp", endTimestamp)
                 .OrderByDescending("timestamp"));
    }

    public async Task<IEnumerable<Ride>> GetByStatusAsync(RideStatus status)
    {
        return await QueryAsync(query => 
            query.WhereEqualTo("status", status)
                 .OrderByDescending("timestamp"));
    }

    public async Task<IEnumerable<Ride>> GetTodaysRidesAsync()
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);
        
        return await GetByDateRangeAsync(today, tomorrow);
    }

    public async Task<long> GetRideCountByStudentAsync(string studentId)
    {
        if (string.IsNullOrWhiteSpace(studentId))
            return 0;

        return await GetCountAsync(query => query.WhereEqualTo("studentId", studentId));
    }

    public async Task<long> GetRideCountByDriverAsync(string driverId)
    {
        if (string.IsNullOrWhiteSpace(driverId))
            return 0;

        return await GetCountAsync(query => query.WhereEqualTo("driverId", driverId));
    }

    public async Task<Dictionary<string, long>> GetRideStatsByDateRangeAsync(DateTime startDate, DateTime endDate)
    {
        var rides = await GetByDateRangeAsync(startDate, endDate);
        var stats = new Dictionary<string, long>();

        foreach (var statusGroup in rides.GroupBy(r => r.Status))
        {
            stats[statusGroup.Key.ToString()] = statusGroup.Count();
        }

        stats["Total"] = rides.Count();
        
        return stats;
    }
}