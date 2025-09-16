using CampusSafeRide.Models;

namespace CampusSafeRide.Services;

public interface IStudentService
{
    // Registration & Profile
    Task<StudentRegistrationResult> RegisterStudentAsync(StudentRegistrationRequest request); // REQ-STU-001
    Task<StudentProfile?> GetStudentProfileAsync(string userId); // REQ-STU-003 (view)
    Task<bool> UpdateStudentProfileAsync(string userId, StudentProfile profile); // REQ-STU-003 (update excluding matric #)

    // Validation
    Task<ValidationResult> ValidateMatriculationNumberAsync(string matriculationNumber);
    Task<ValidationResult> ValidateEmailAsync(string email);

    // Media
    Task<string?> UploadProfilePhotoAsync(string userId, string base64Image);

    // Ride operations
    Task<RideLogResult> ScanQRCodeAndLogRideAsync(string qrCodeData); // REQ-STU-005/006
    Task<IEnumerable<Ride>> GetStudentRideHistoryAsync(string userId); // REQ-STU-007
    Task<StudentWithRidesDto?> GetStudentWithRidesAsync(string studentId);

    // Authentication (merged from former StudentAuthService) - REQ-STU-002 / REQ-STU-004
    Task<AuthResult?> AuthenticateStudentAsync(string matriculationNumber, string password);
    Task<bool> ChangePasswordAsync(string studentId, string currentPassword, string newPassword); // REQ-STU-004

    // Password reset (token workflow)
    Task<bool> RequestPasswordResetAsync(string matriculationNumber);
    Task<bool> VerifyResetTokenAsync(string matriculationNumber, string token);
    Task<bool> CompletePasswordResetAsync(string matriculationNumber, string token, string newPassword);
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

public class StudentWithRidesDto
{
    public StudentProfile Student { get; set; } = new();
    public long TotalRides { get; set; }
    public IEnumerable<Ride> RecentRides { get; set; } = new List<Ride>();
}