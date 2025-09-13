using CampusSafeRide.Models;

namespace CampusSafeRide.Services;

public interface IStudentService
{
    /// <summary>
    /// Register a new student - REQ-STU-001
    /// </summary>
    Task<StudentRegistrationResult> RegisterStudentAsync(StudentRegistrationRequest request);
    
    /// <summary>
    /// Get student profile by user ID
    /// </summary>
    Task<StudentProfile?> GetStudentProfileAsync(string userId);
    
    /// <summary>
    /// Update student profile - REQ-STU-003 (excluding matriculation number)
    /// </summary>
    Task<bool> UpdateStudentProfileAsync(string userId, StudentProfile profile);
    
    /// <summary>
    /// Validate matriculation number format and uniqueness
    /// </summary>
    Task<ValidationResult> ValidateMatriculationNumberAsync(string matriculationNumber);
    
    /// <summary>
    /// Validate email format and uniqueness
    /// </summary>
    Task<ValidationResult> ValidateEmailAsync(string email);
    
    /// <summary>
    /// Upload and store profile photo
    /// </summary>
    Task<string?> UploadProfilePhotoAsync(string userId, string base64Image);
    
    /// <summary>
    /// Scan QR code and log ride - REQ-STU-005, REQ-STU-006
    /// </summary>
    Task<RideLogResult> ScanQRCodeAndLogRideAsync(string qrCodeData);
    
    /// <summary>
    /// Get student's ride history - REQ-STU-007
    /// </summary>
    Task<IEnumerable<Ride>> GetStudentRideHistoryAsync(string userId);
}

public class StudentRegistrationResult
{
    public bool IsSuccess { get; set; }
    public string? UserId { get; set; }
    public List<string> Errors { get; set; } = new();
    public StudentProfile? Profile { get; set; }
}

public class ValidationResult
{
    public bool IsValid { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;
}