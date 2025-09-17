using CampusSafeRide.Models;
using CampusSafeRide.Services.Interfaces;
using QRCodeGenerationResult = CampusSafeRide.Services.Interfaces.QRCodeGenerationResult;

namespace CampusSafeRide.Services;

public interface IDriverService
{
    // ================= Registration & Profile =================
    /// <summary>
    /// Register a new driver - REQ-DRV-001 (requires admin approval)
    /// </summary>
    Task<DriverRegistrationResult> RegisterDriverAsync(DriverRegistrationRequest request);
    
    /// <summary>
    /// Get driver profile by user ID
    /// </summary>
    Task<DriverProfile?> GetDriverProfileAsync(string userId);
    
    /// <summary>
    /// Update driver profile - REQ-DRV-003 (contact details and password only)
    /// </summary>
    Task<bool> UpdateDriverProfileAsync(string userId, DriverProfile profile);
    
    // ================= Validation =================
    /// <summary>
    /// Validate driver ID format and uniqueness
    /// </summary>
    Task<ValidationResult> ValidateDriverIdAsync(string driverId);
    
    /// <summary>
    /// Validate keke ID format and availability
    /// </summary>
    Task<ValidationResult> ValidateKekeIdAsync(string kekeId);
    
    // ================= Media =================
    /// <summary>
    /// Upload and store driver photo (mandatory)
    /// </summary>
    Task<string?> UploadDriverPhotoAsync(string userId, string base64Image);
    
    // ================= Authentication (REQ-DRV-002) =================
    /// <summary>
    /// Authenticate driver using driver ID and password
    /// </summary>
    Task<AuthResult?> AuthenticateDriverAsync(string driverId, string password);
    
    /// <summary>
    /// Change driver password - REQ-DRV-003
    /// </summary>
    Task<bool> ChangePasswordAsync(string driverId, string currentPassword, string newPassword);
    
    // ================= QR Code Generation (REQ-DRV-005) =================
    /// <summary>
    /// Generate QR code for passenger scanning
    /// </summary>
    Task<QRCodeGenerationResult> GenerateQRCodeAsync(string driverId);
    
    // ================= Ride History (REQ-DRV-007) =================
    /// <summary>
    /// Get driver's complete ride history
    /// </summary>
    Task<IEnumerable<Ride>> GetDriverRideHistoryAsync(string driverId);
    
    /// <summary>
    /// Get driver with rides statistics
    /// </summary>
    Task<DriverWithRidesDto?> GetDriverWithRidesAsync(string driverId);
    
    // ================= Reports & Feedback (REQ-DRV-008, REQ-DRV-009) =================
    /// <summary>
    /// Get incident reports submitted about this driver
    /// </summary>
    Task<IEnumerable<IncidentReport>> GetDriverReportsAsync(string driverId);
    
    /// <summary>
    /// Respond to an incident report - REQ-DRV-010
    /// </summary>
    Task<bool> RespondToReportAsync(string reportId, string driverId, string response);
    
    // ================= Admin Operations =================
    /// <summary>
    /// Approve driver registration - REQ-DRV-001, REQ-DRV-004
    /// </summary>
    Task<bool> ApproveDriverAsync(string driverId, string approvedBy);
    
    /// <summary>
    /// Suspend driver account - REQ-DRV-004
    /// </summary>
    Task<bool> SuspendDriverAsync(string driverId, string suspendedBy);
    
    /// <summary>
    /// Get drivers pending approval
    /// </summary>
    Task<IEnumerable<DriverProfile>> GetPendingApprovalAsync();
    
    /// <summary>
    /// Check if driver is approved and active
    /// </summary>
    Task<bool> IsDriverApprovedAsync(string userId);
}

public interface IActivityService
{
    /// <summary>
    /// Log user activity for monitoring and analytics
    /// </summary>
    Task LogActivityAsync(UserActivity activity);
    
    /// <summary>
    /// Log user activity with automatic user detection
    /// </summary>
    Task LogActivityAsync(string activityType, string description, string? userId = null);
    
    /// <summary>
    /// Get activities for a specific user
    /// </summary>
    Task<List<UserActivity>> GetUserActivitiesAsync(string userId, int limit = 50);
    
    /// <summary>
    /// Get recent activities for monitoring
    /// </summary>
    Task<List<UserActivity>> GetRecentActivitiesAsync(int limit = 100);
}