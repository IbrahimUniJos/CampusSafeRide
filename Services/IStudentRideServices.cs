using CampusSafeRide.Models;

namespace CampusSafeRide.Services;

/// <summary>
/// Service for managing student rides - REQ-STU-005 to REQ-STU-007
/// </summary>
public interface IRideService
{
    /// <summary>
    /// Scan QR code and validate driver - REQ-STU-005
    /// </summary>
    Task<QRCodeScanResult> ScanDriverQRCodeAsync(string qrCodeData);
    
    /// <summary>
    /// Log a ride after successful QR scan - REQ-STU-006
    /// </summary>
    Task<RideLogResult> LogRideAsync(RideLogRequest request);
    
    /// <summary>
    /// Get student's complete ride history - REQ-STU-007
    /// </summary>
    Task<List<Ride>> GetStudentRideHistoryAsync(string studentId, int limit = 50);
    
    /// <summary>
    /// Get ride details by ID
    /// </summary>
    Task<Ride?> GetRideByIdAsync(string rideId);
    
    /// <summary>
    /// Get recent rides for quick access
    /// </summary>
    Task<List<Ride>> GetRecentRidesAsync(string studentId, int limit = 10);
    
    /// <summary>
    /// Search rides by date range
    /// </summary>
    Task<List<Ride>> SearchRidesByDateAsync(string studentId, DateTime from, DateTime to);
    
    /// <summary>
    /// Get ride statistics for student
    /// </summary>
    Task<RideStatistics> GetRideStatisticsAsync(string studentId);
}

/// <summary>
/// Service for managing incident reports - REQ-STU-008 to REQ-STU-010
/// </summary>
public interface IIncidentReportService
{
    /// <summary>
    /// Submit an incident report - REQ-STU-008
    /// </summary>
    Task<IncidentReportResult> SubmitIncidentReportAsync(IncidentReportRequest request);
    
    /// <summary>
    /// Get student's incident reports - REQ-STU-009
    /// </summary>
    Task<List<IncidentReport>> GetStudentReportsAsync(string studentId);
    
    /// <summary>
    /// Track report status - REQ-STU-009
    /// </summary>
    Task<IncidentReport?> GetReportStatusAsync(string reportId);
    
    /// <summary>
    /// Get report status updates/notifications - REQ-STU-010
    /// </summary>
    Task<List<ReportStatusUpdate>> GetReportUpdatesAsync(string studentId);
    
    /// <summary>
    /// Upload photo evidence for incident report
    /// </summary>
    Task<string?> UploadIncidentPhotoAsync(string reportId, string base64Photo);
    
    /// <summary>
    /// Get incident types for dropdown selection
    /// </summary>
    Task<List<IncidentTypeInfo>> GetIncidentTypesAsync();
}

/// <summary>
/// Student authentication service - REQ-STU-002
/// </summary>
public interface IStudentAuthService
{
    /// <summary>
    /// Authenticate student using matriculation number and password - REQ-STU-002
    /// </summary>
    Task<AuthResult?> AuthenticateStudentAsync(string matriculationNumber, string password);
    
    /// <summary>
    /// Change student password - REQ-STU-004
    /// </summary>
    Task<bool> ChangePasswordAsync(string studentId, string currentPassword, string newPassword);
    
    /// <summary>
    /// Reset password using matriculation number
    /// </summary>
    Task<bool> RequestPasswordResetAsync(string matriculationNumber);
    
    /// <summary>
    /// Verify password reset token
    /// </summary>
    Task<bool> VerifyResetTokenAsync(string matriculationNumber, string token);
    
    /// <summary>
    /// Complete password reset
    /// </summary>
    Task<bool> CompletePasswordResetAsync(string matriculationNumber, string token, string newPassword);
}

/// <summary>
/// Ride statistics model
/// </summary>
public class RideStatistics
{
    public int TotalRides { get; set; }
    public int RidesThisMonth { get; set; }
    public int RidesThisWeek { get; set; }
    public List<string> FrequentDrivers { get; set; } = new();
    public List<string> FrequentRoutes { get; set; } = new();
    public DateTime? LastRideDate { get; set; }
    public int IncidentReportsCount { get; set; }
}

/// <summary>
/// Incident type information for UI
/// </summary>
public class IncidentTypeInfo
{
    public IncidentType Type { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public IncidentPriority DefaultPriority { get; set; } = IncidentPriority.Medium;
}