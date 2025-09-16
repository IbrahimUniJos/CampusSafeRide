using Google.Cloud.Firestore;
using CampusSafeRide.Models;
using CampusSafeRide.Services.Interfaces;
using CampusSafeRide.Services.Repositories;

namespace CampusSafeRide.Services;

/// <summary>
/// Service interface for IncidentReport operations
/// </summary>
public interface IIncidentReportFirestoreService : IFirestoreRepository<IncidentReport>
{
    Task<IEnumerable<IncidentReport>> GetByStudentIdAsync(string studentId);
    Task<IEnumerable<IncidentReport>> GetByDriverIdAsync(string driverId);
    Task<IEnumerable<IncidentReport>> GetByRideIdAsync(string rideId);
    Task<IEnumerable<IncidentReport>> GetByStatusAsync(IncidentReportStatus status);
    Task<IEnumerable<IncidentReport>> GetByPriorityAsync(IncidentPriority priority);
    Task<IEnumerable<IncidentReport>> GetByIncidentTypeAsync(IncidentType incidentType);
    Task<IEnumerable<IncidentReport>> GetPendingReportsAsync();
    Task<IEnumerable<IncidentReport>> GetReportsByDateRangeAsync(DateTime startDate, DateTime endDate);
    Task<bool> AssignToAdminAsync(string reportId, string adminId);
    Task<bool> UpdateStatusAsync(string reportId, IncidentReportStatus newStatus, string? notes = null);
    Task<bool> ResolveReportAsync(string reportId, string resolutionNotes, string resolvedBy);
    Task<Dictionary<string, long>> GetReportStatisticsAsync();
}

/// <summary>
/// Firestore service for IncidentReport operations with domain-specific methods
/// </summary>
public class IncidentReportFirestoreService : FirestoreRepository<IncidentReport>, IIncidentReportFirestoreService
{
    private const string CollectionName = "incident_reports";

    public IncidentReportFirestoreService(FirestoreDb firestoreDb)
        : base(firestoreDb, CollectionName)
    {
    }

    public async Task<IEnumerable<IncidentReport>> GetByStudentIdAsync(string studentId)
    {
        if (string.IsNullOrWhiteSpace(studentId))
            return Enumerable.Empty<IncidentReport>();

        return await QueryAsync(query => 
            query.WhereEqualTo("studentId", studentId)
                 .OrderByDescending("reportedAt"));
    }

    public async Task<IEnumerable<IncidentReport>> GetByDriverIdAsync(string driverId)
    {
        if (string.IsNullOrWhiteSpace(driverId))
            return Enumerable.Empty<IncidentReport>();

        return await QueryAsync(query => 
            query.WhereEqualTo("driverId", driverId)
                 .OrderByDescending("reportedAt"));
    }

    public async Task<IEnumerable<IncidentReport>> GetByRideIdAsync(string rideId)
    {
        if (string.IsNullOrWhiteSpace(rideId))
            return Enumerable.Empty<IncidentReport>();

        return await QueryAsync(query => 
            query.WhereEqualTo("rideId", rideId)
                 .OrderByDescending("reportedAt"));
    }

    public async Task<IEnumerable<IncidentReport>> GetByStatusAsync(IncidentReportStatus status)
    {
        return await QueryAsync(query => 
            query.WhereEqualTo("status", status)
                 .OrderByDescending("reportedAt"));
    }

    public async Task<IEnumerable<IncidentReport>> GetByPriorityAsync(IncidentPriority priority)
    {
        return await QueryAsync(query => 
            query.WhereEqualTo("priority", priority)
                 .OrderByDescending("reportedAt"));
    }

    public async Task<IEnumerable<IncidentReport>> GetByIncidentTypeAsync(IncidentType incidentType)
    {
        return await QueryAsync(query => 
            query.WhereEqualTo("incidentType", incidentType)
                 .OrderByDescending("reportedAt"));
    }

    public async Task<IEnumerable<IncidentReport>> GetPendingReportsAsync()
    {
        return await GetByStatusAsync(IncidentReportStatus.Pending);
    }

    public async Task<IEnumerable<IncidentReport>> GetReportsByDateRangeAsync(DateTime startDate, DateTime endDate)
    {
        var startTimestamp = Timestamp.FromDateTime(startDate.ToUniversalTime());
        var endTimestamp = Timestamp.FromDateTime(endDate.ToUniversalTime());

        return await QueryAsync(query => 
            query.WhereGreaterThanOrEqualTo("reportedAt", startTimestamp)
                 .WhereLessThanOrEqualTo("reportedAt", endTimestamp)
                 .OrderByDescending("reportedAt"));
    }

    public async Task<bool> AssignToAdminAsync(string reportId, string adminId)
    {
        var report = await GetByIdAsync(reportId);
        if (report == null)
            return false;

        report.AssignedAdminId = adminId;
        report.Status = IncidentReportStatus.UnderReview;
        report.UpdateTimestamp();

        return await UpdateAsync(report);
    }

    public async Task<bool> UpdateStatusAsync(string reportId, IncidentReportStatus newStatus, string? notes = null)
    {
        var report = await GetByIdAsync(reportId);
        if (report == null)
            return false;

        report.Status = newStatus;
        if (!string.IsNullOrWhiteSpace(notes))
        {
            report.ResolutionNotes = notes;
        }
        report.UpdateTimestamp();

        return await UpdateAsync(report);
    }

    public async Task<bool> ResolveReportAsync(string reportId, string resolutionNotes, string resolvedBy)
    {
        var report = await GetByIdAsync(reportId);
        if (report == null)
            return false;

        report.Status = IncidentReportStatus.Resolved;
        report.ResolutionNotes = resolutionNotes;
        report.ResolvedAt = Timestamp.GetCurrentTimestamp();
        report.AssignedAdminId = resolvedBy;
        report.UpdateTimestamp();

        return await UpdateAsync(report);
    }

    public async Task<Dictionary<string, long>> GetReportStatisticsAsync()
    {
        var allReports = await GetAllAsync();
        var stats = new Dictionary<string, long>();

        // Count by status
        foreach (var statusGroup in allReports.GroupBy(r => r.Status))
        {
            stats[$"Status_{statusGroup.Key}"] = statusGroup.Count();
        }

        // Count by priority
        foreach (var priorityGroup in allReports.GroupBy(r => r.Priority))
        {
            stats[$"Priority_{priorityGroup.Key}"] = priorityGroup.Count();
        }

        // Count by incident type
        foreach (var typeGroup in allReports.GroupBy(r => r.IncidentType))
        {
            stats[$"Type_{typeGroup.Key}"] = typeGroup.Count();
        }

        stats["Total"] = allReports.Count();
        
        return stats;
    }
}