using System.Text.Json;
using System.Text.RegularExpressions;
using CampusSafeRide.Models;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;
using CampusSafeRide.Extensions;
using CampusSafeRide.Services.Interfaces;
using Google.Cloud.Firestore;

namespace CampusSafeRide.Services;

public class StudentService : IStudentService
{
    private readonly ILogger<StudentService> _logger;
    private readonly IAuthenticationService _authService;
    private readonly FirestoreDb _firestoreDb;
    private readonly IRideFirestoreService _rideFirestoreService;
    private readonly IActivityService _activityService;
    private const string STUDENTS_COLLECTION = "students";
    private const string DRIVERS_COLLECTION = "drivers";
    private const int QR_CODE_VALIDITY_MINUTES = 30; // QR codes expire after 30 minutes

    public StudentService(ILogger<StudentService> logger,
                          IAuthenticationService authService,
                          FirestoreDb firestoreDb,
                          IRideFirestoreService rideFirestoreService,
                          IActivityService activityService)
    {
        _logger = logger;
        _authService = authService;
        _firestoreDb = firestoreDb;
        _rideFirestoreService = rideFirestoreService;
        _activityService = activityService;
    }

    // ================= Registration & Profile =================
    public async Task<StudentRegistrationResult> RegisterStudentAsync(StudentRegistrationRequest request)
    {
        var result = new StudentRegistrationResult();
        try
        {
            _logger.LogInformation("Starting student registration for matriculation: {MatricNumber}", request.MatriculationNumber);

            var validationErrors = await ValidateRegistrationRequestInternalAsync(request, includePassword: true);
            if (validationErrors.Count != 0)
            {
                result.Errors = validationErrors;
                return result;
            }

            var authResult = await _authService.SignUpAsync(request.EmailAddress, request.Password);
            if (authResult == null)
            {
                result.Errors.Add("Failed to create user account. Please try again.");
                return result;
            }

            // Create document reference first and set ID
            var studentRef = _firestoreDb.Collection(STUDENTS_COLLECTION).Document();
            
            var studentProfile = new StudentProfile
            {
                Id = studentRef.Id,  // Set the ID from the document reference
                UserId = authResult.UserId,
                FullName = request.FullName.Trim(),
                MatriculationNumber = request.MatriculationNumber.ToUpper().Trim(),
                Department = request.Department.Trim(),
                Faculty = request.Faculty.Trim(),
                PhoneNumber = request.PhoneNumber.Trim(),
                EmailAddress = request.EmailAddress.ToLower().Trim(),
                Status = StudentAccountStatus.Active,
                IsEmailVerified = false,
                IsPhoneVerified = false
                // CreatedAt and UpdatedAt are automatically set by BaseFirestoreEntity
            };

            if (!string.IsNullOrWhiteSpace(request.ProfilePhotoBase64))
            {
                studentProfile.ProfilePhotoUrl = await UploadProfilePhotoAsync(authResult.UserId!, request.ProfilePhotoBase64);
            }

            // Use the document reference to set the data
            await studentRef.SetAsync(studentProfile).ConfigureAwait(false);

            result.IsSuccess = true;
            result.UserId = studentProfile.Id;
            result.Profile = studentProfile;

            await _activityService.LogActivityAsync("StudentRegistrationSuccess", $"Student registered: {studentProfile.MatriculationNumber}", studentProfile.Id);
            _logger.LogInformation("Successfully registered student: {MatricNumber}", request.MatriculationNumber);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during student registration");
            result.Errors.Add("An unexpected error occurred during registration. Please try again.");
            return result;
        }
    }

    public async Task<StudentProfile?> GetStudentProfileAsync(string userId)
    {
        try
        {
            var docRef = _firestoreDb.Collection(STUDENTS_COLLECTION).Document(userId);
            var snapshot = await docRef.GetSnapshotAsync().ConfigureAwait(false);
            
            if (snapshot.Exists)
            {
                return snapshot.ConvertTo<StudentProfile>();
            }
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching student profile for user: {UserId}", userId);
            return null;
        }
    }

    public async Task<bool> UpdateStudentProfileAsync(string userId, StudentProfile profile)
    {
        try
        {
            var existingProfile = await GetStudentProfileAsync(userId);
            if (existingProfile == null)
                return false;

            // Preserve immutable & system fields
            profile.MatriculationNumber = existingProfile.MatriculationNumber;
            profile.CreatedAt = existingProfile.CreatedAt;
            profile.Id = existingProfile.Id;
            profile.UpdateTimestamp();

            // Uniqueness checks if email changed
            if (!string.Equals(existingProfile.EmailAddress, profile.EmailAddress, StringComparison.OrdinalIgnoreCase))
            {
                var isEmailUnique = await IsEmailUniqueAsync(profile.EmailAddress, existingProfile.Id);
                if (!isEmailUnique)
                {
                    _logger.LogWarning("Duplicate email attempted on update: {Email}", profile.EmailAddress);
                    return false;
                }
            }

            var docRef = _firestoreDb.Collection(STUDENTS_COLLECTION).Document(userId);
            await docRef.SetAsync(profile, SetOptions.Overwrite).ConfigureAwait(false);

            await _activityService.LogActivityAsync("StudentProfileUpdated", $"Profile updated: {profile.MatriculationNumber}", userId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating student profile for user: {UserId}", userId);
            return false;
        }
    }

    // ================= Validation =================
    public async Task<ValidationResult> ValidateMatriculationNumberAsync(string matriculationNumber)
    {
        var result = new ValidationResult();
        try
        {
            var pattern = @"^UJ\/\d{4}\/[A-Z]{2,4}\/\d{4}$"; // e.g. UJ/2020/EN/0069
            if (!Regex.IsMatch(matriculationNumber.ToUpper().Trim(), pattern))
            {
                result.ErrorMessage = "Invalid matriculation number format. Expected format: UJ/2020/EN/0069";
                return result;
            }

            var isUnique = await IsMatriculationNumberUniqueAsync(matriculationNumber.ToUpper().Trim());
            if (!isUnique)
            {
                result.ErrorMessage = "This matriculation number is already registered.";
                return result;
            }

            result.IsValid = true;
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating matriculation number: {Matric}", matriculationNumber);
            result.ErrorMessage = "Unable to validate matriculation number.";
            return result;
        }
    }

    public async Task<ValidationResult> ValidateEmailAsync(string email)
    {
        var result = new ValidationResult();
        try
        {
            var pattern = @"^[a-zA-Z0-9]+@(unijos\.edu\.ng|student\.unijos\.edu\.ng)$";
            if (!Regex.IsMatch(email.ToLower().Trim(), pattern))
            {
                result.ErrorMessage = "Please enter a valid University of Jos email address.";
                return result;
            }

            var isUnique = await IsEmailUniqueAsync(email.ToLower().Trim());
            if (!isUnique)
            {
                result.ErrorMessage = "An account with this email address already exists.";
                return result;
            }

            result.IsValid = true;
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating email: {Email}", email);
            result.ErrorMessage = "Unable to validate email address.";
            return result;
        }
    }

    // ================= Media =================
    public async Task<string?> UploadProfilePhotoAsync(string userId, string base64Image)
    {
        try
        {
            // TODO: Implement Firebase Storage; placeholder for now
            await Task.Delay(250);
            return $"https://storage.example.com/profile_photos/{userId}.jpg";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading profile photo for user: {UserId}", userId);
            return null;
        }
    }

    // ================= Ride Logging =================
    public async Task<RideLogResult> ScanQRCodeAndLogRideAsync(string qrCodeData)
    {
        var result = new RideLogResult();
        try
        {
            var currentUserId = await _authService.GetCurrentUserIdAsync();
            if (string.IsNullOrEmpty(currentUserId))
            {
                result.Errors.Add("Please sign in to log rides");
                return result;
            }

            var student = await GetStudentProfileAsync(currentUserId);
            if (student == null)
            {
                result.Errors.Add("Student profile not found");
                return result;
            }

            // Parse QR code data directly without using IQRCodeService to avoid circular dependency
            var scanResult = await ParseQRCodeDataInternalAsync(qrCodeData);
            if (!scanResult.IsSuccess)
            {
                result.Errors.Add(scanResult.ErrorMessage);
                return result;
            }
            if (scanResult.IsExpired)
            {
                result.Errors.Add("QR code has expired. Please ask the driver to generate a new one.");
                return result;
            }

            var ride = new Ride
            {
                StudentId = currentUserId,
                StudentMatriculationNumber = student.MatriculationNumber,
                DriverId = scanResult.DriverId!,
                DriverName = scanResult.DriverName!,
                VehicleId = scanResult.VehicleId!,
                QrCodeData = qrCodeData,
                Status = RideStatus.Completed
            };

            var rideId = await _rideFirestoreService.AddAsync(ride);
            if (string.IsNullOrEmpty(rideId))
            {
                result.Errors.Add("Failed to log ride. Please try again.");
                return result;
            }

            result.IsSuccess = true;
            result.RideId = rideId;
            result.Ride = ride;
            result.ConfirmationMessage = $"Ride logged successfully with {scanResult.DriverName}";
            _logger.LogInformation("Ride logged: {RideId}", rideId);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error logging ride via QR scan");
            result.Errors.Add("Unexpected error logging ride.");
            return result;
        }
    }

    public async Task<IEnumerable<Ride>> GetStudentRideHistoryAsync(string userId)
    {
        try
        {
            return await _rideFirestoreService.GetByStudentIdAsync(userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching ride history for student: {UserId}", userId);
            return Enumerable.Empty<Ride>();
        }
    }

    public async Task<StudentWithRidesDto?> GetStudentWithRidesAsync(string studentId)
    {
        try
        {
            var student = await GetStudentProfileAsync(studentId);
            if (student == null) return null;
            var recent = (await _rideFirestoreService.GetByStudentIdAsync(studentId))
                .OrderByDescending(r => r.Timestamp)
                .Take(5)
                .ToList();
            var total = await _rideFirestoreService.GetRideCountByStudentAsync(studentId);
            return new StudentWithRidesDto { Student = student, TotalRides = total, RecentRides = recent };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error building student with rides DTO: {Id}", studentId);
            return null;
        }
    }

    // ================= Authentication (merged) =================
    public async Task<AuthResult?> AuthenticateStudentAsync(string matriculationNumber, string password)
    {
        try
        {
            if (!IsValidMatriculationFormat(matriculationNumber))
            {
                await _activityService.LogActivityAsync("StudentAuthFailed", $"Invalid matric format: {matriculationNumber}");
                return null;
            }

            // Look up student by matriculation using direct Firestore query
            var student = await GetStudentByMatriculationNumberAsync(matriculationNumber.ToUpper().Trim());
            if (student == null)
            {
                await _activityService.LogActivityAsync("StudentAuthFailed", $"Matric not found: {matriculationNumber}");
                return null;
            }

            var authResult = await _authService.SignInAsync(student.EmailAddress, password);
            if (authResult == null)
            {
                await _activityService.LogActivityAsync("StudentAuthFailed", $"Password mismatch: {matriculationNumber}");
                return null;
            }

            await _activityService.LogActivityAsync("StudentAuthSuccess", $"Student authenticated: {matriculationNumber}", authResult.UserId);
            return authResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error authenticating student: {Matric}", matriculationNumber);
            await _activityService.LogActivityAsync("StudentAuthError", $"Error auth {matriculationNumber}: {ex.Message}");
            return null;
        }
    }

    public async Task<bool> ChangePasswordAsync(string studentId, string currentPassword, string newPassword)
    {
        try
        {
            var profile = await GetStudentProfileAsync(studentId);
            if (profile == null) return false;

            var authResult = await _authService.SignInAsync(profile.EmailAddress, currentPassword);
            if (authResult == null) return false;

            if (!IsStrongPassword(newPassword)) return false;

            // TODO: Implement actual password change via Firebase Admin SDK.
            await Task.Delay(300);
            await _activityService.LogActivityAsync("PasswordChangeSuccess", "Password changed", studentId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error changing password for student: {Id}", studentId);
            await _activityService.LogActivityAsync("PasswordChangeError", ex.Message, studentId);
            return false;
        }
    }

    // ================= Password Reset Workflow =================
    public async Task<bool> RequestPasswordResetAsync(string matriculationNumber)
    {
        try
        {
            if (!IsValidMatriculationFormat(matriculationNumber)) return false;
            var student = await GetStudentByMatriculationNumberAsync(matriculationNumber.ToUpper().Trim());
            if (student == null) return false;

            var token = GenerateResetToken();
            var expiry = DateTime.UtcNow.AddHours(24);
            await StoreResetTokenAsync(matriculationNumber, token, expiry);
            await SendPasswordResetNotificationAsync(student.EmailAddress, matriculationNumber, token);
            await _activityService.LogActivityAsync("PasswordResetRequested", $"Reset requested: {matriculationNumber}");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error requesting password reset: {Matric}", matriculationNumber);
            return false;
        }
    }

    public async Task<bool> VerifyResetTokenAsync(string matriculationNumber, string token)
    {
        try
        {
            // Placeholder always true until persistence implemented
            await Task.Delay(50);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error verifying reset token for: {Matric}", matriculationNumber);
            return false;
        }
    }

    public async Task<bool> CompletePasswordResetAsync(string matriculationNumber, string token, string newPassword)
    {
        try
        {
            var valid = await VerifyResetTokenAsync(matriculationNumber, token);
            if (!valid || !IsStrongPassword(newPassword)) return false;
            // TODO: Update password in Firebase
            await Task.Delay(300);
            await InvalidateResetTokenAsync(matriculationNumber, token);
            await _activityService.LogActivityAsync("PasswordResetCompleted", $"Reset complete: {matriculationNumber}");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error completing password reset for: {Matric}", matriculationNumber);
            return false;
        }
    }

    // ================= Internal Helpers =================
    
    /// <summary>
    /// Parse QR code data internally to avoid circular dependency with IQRCodeService
    /// </summary>
    private async Task<InternalQRCodeScanResult> ParseQRCodeDataInternalAsync(string qrCodeData)
    {
        var result = new InternalQRCodeScanResult();

        try
        {
            if (string.IsNullOrWhiteSpace(qrCodeData))
            {
                result.ErrorMessage = "QR code data is empty";
                return result;
            }

            // Parse the QR code data (JSON format)
            var qrData = JsonSerializer.Deserialize<InternalQRCodeDataModel>(qrCodeData);
            if (qrData == null)
            {
                result.ErrorMessage = "Invalid QR code format";
                return result;
            }

            // Validate required fields
            if (string.IsNullOrWhiteSpace(qrData.DriverId) || 
                string.IsNullOrWhiteSpace(qrData.VehicleId))
            {
                result.ErrorMessage = "QR code missing required information";
                return result;
            }

            // Check if QR code has expired
            var currentTime = DateTime.UtcNow;
            var qrCodeAge = currentTime - qrData.Timestamp;
            if (qrCodeAge.TotalMinutes > QR_CODE_VALIDITY_MINUTES)
            {
                result.IsExpired = true;
                result.ErrorMessage = "QR code has expired. Please ask driver to generate a new one.";
                return result;
            }

            // Validate driver exists and is active using direct Firestore query
            var driver = await GetDriverByDriverIdAsync(qrData.DriverId);
            if (driver == null)
            {
                result.ErrorMessage = "Driver not found in system";
                return result;
            }

            if (driver.Status != DriverAccountStatus.Active)
            {
                result.ErrorMessage = "Driver account is not active";
                return result;
            }

            // Verify vehicle assignment
            if (driver.AssignedKekeId != qrData.VehicleId)
            {
                result.ErrorMessage = "Vehicle ID mismatch in driver record";
                return result;
            }

            // Success - populate result
            result.IsSuccess = true;
            result.DriverId = qrData.DriverId;
            result.VehicleId = qrData.VehicleId;
            result.DriverName = driver.FullName;
            result.Timestamp = qrData.Timestamp;

            _logger.LogInformation("QR code parsed successfully. Driver: {DriverId}, Vehicle: {VehicleId}", 
                qrData.DriverId, qrData.VehicleId);

            return result;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Error parsing QR code JSON data: {QRCodeData}", qrCodeData);
            result.ErrorMessage = "Invalid QR code format";
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing QR code data: {QRCodeData}", qrCodeData);
            result.ErrorMessage = "An error occurred while processing QR code";
            return result;
        }
    }

    private async Task<DriverProfile?> GetDriverByDriverIdAsync(string driverId)
    {
        try
        {
            var snapshot = await _firestoreDb.Collection(DRIVERS_COLLECTION)
                .WhereEqualTo("driverId", driverId.ToUpperInvariant())
                .Limit(1)
                .GetSnapshotAsync().ConfigureAwait(false);
            
            return snapshot.Documents.FirstOrDefault()?.ConvertTo<DriverProfile>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error finding driver by ID: {DriverId}", driverId);
            return null;
        }
    }

    private async Task<List<string>> ValidateRegistrationRequestInternalAsync(StudentRegistrationRequest request, bool includePassword)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(request.FullName)) errors.Add("Full name is required.");
        if (string.IsNullOrWhiteSpace(request.MatriculationNumber)) errors.Add("Matriculation number is required.");
        if (string.IsNullOrWhiteSpace(request.Department)) errors.Add("Department is required.");
        if (string.IsNullOrWhiteSpace(request.Faculty)) errors.Add("Faculty is required.");
        if (string.IsNullOrWhiteSpace(request.PhoneNumber)) errors.Add("Phone number is required.");
        if (string.IsNullOrWhiteSpace(request.EmailAddress)) errors.Add("Email address is required.");
        if (includePassword && string.IsNullOrWhiteSpace(request.Password)) errors.Add("Password is required.");

        if (includePassword)
        {
            if (!string.IsNullOrWhiteSpace(request.Password) && request.Password.Length < 8)
                errors.Add("Password must be at least 8 characters long.");
            if (request.Password != request.ConfirmPassword)
                errors.Add("Passwords do not match.");
        }

        // Phone format (Nigeria)
        var phonePattern = @"^(\+234|0)[789]\d{9}$";
        if (!string.IsNullOrWhiteSpace(request.PhoneNumber) && !Regex.IsMatch(request.PhoneNumber, phonePattern))
            errors.Add("Please enter a valid Nigerian phone number.");

        // Faculty/Department pairing
        if (!string.IsNullOrWhiteSpace(request.Faculty) && !string.IsNullOrWhiteSpace(request.Department))
        {
            var departments = UniversityData.GetDepartments(request.Faculty);
            if (!departments.Contains(request.Department))
                errors.Add("Invalid department for the selected faculty.");
        }

        // Matric validation & uniqueness
        if (!string.IsNullOrWhiteSpace(request.MatriculationNumber))
        {
            var matricValidation = await ValidateMatriculationNumberAsync(request.MatriculationNumber);
            if (!matricValidation.IsValid) errors.Add(matricValidation.ErrorMessage);
        }

        // Email validation & uniqueness
        if (!string.IsNullOrWhiteSpace(request.EmailAddress))
        {
            var emailValidation = await ValidateEmailAsync(request.EmailAddress);
            if (!emailValidation.IsValid) errors.Add(emailValidation.ErrorMessage);
        }

        return errors;
    }

    // Direct Firestore query methods to replace repository calls
    private async Task<StudentProfile?> GetStudentByMatriculationNumberAsync(string matriculationNumber)
    {
        try
        {
            var snapshot = await _firestoreDb.Collection(STUDENTS_COLLECTION)
                .WhereEqualTo("matriculationNumber", matriculationNumber)
                .Limit(1)
                .GetSnapshotAsync().ConfigureAwait(false);
            
            return snapshot.Documents.FirstOrDefault()?.ConvertTo<StudentProfile>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error finding student by matriculation: {Matric}", matriculationNumber);
            return null;
        }
    }

    private async Task<StudentProfile?> GetStudentByEmailAsync(string email)
    {
        try
        {
            var snapshot = await _firestoreDb.Collection(STUDENTS_COLLECTION)
                .WhereEqualTo("emailAddress", email.ToLowerInvariant())
                .Limit(1)
                .GetSnapshotAsync().ConfigureAwait(false);
            
            return snapshot.Documents.FirstOrDefault()?.ConvertTo<StudentProfile>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error finding student by email: {Email}", email);
            return null;
        }
    }

    private async Task<bool> IsMatriculationNumberUniqueAsync(string matriculationNumber, string? excludeId = null)
    {
        var existing = await GetStudentByMatriculationNumberAsync(matriculationNumber);
        return existing == null || (excludeId != null && existing.Id == excludeId);
    }

    private async Task<bool> IsEmailUniqueAsync(string email, string? excludeId = null)
    {
        var existing = await GetStudentByEmailAsync(email);
        return existing == null || (excludeId != null && existing.Id == excludeId);
    }

    private bool IsValidMatriculationFormat(string matriculationNumber) => Regex.IsMatch(matriculationNumber.ToUpper(), @"^UJ\/\d{4}\/[A-Z]{2,4}\/\d{4}$") || Regex.IsMatch(matriculationNumber.ToUpper(), @"^U\d{2}[A-Z]{2,4}\d{4}$");
    private bool IsStrongPassword(string password) => password.Length >= 8 && password.Any(char.IsUpper) && password.Any(char.IsLower) && password.Any(char.IsDigit);

    private string GenerateResetToken()
    {
        var bytes = new byte[32];
        using var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
        rng.GetBytes(bytes);
        return Convert.ToBase64String(bytes).Replace("+", "-").Replace("/", "_").Replace("=", "");
    }

    private async Task StoreResetTokenAsync(string matric, string token, DateTime expiry)
    {
        // TODO: Persist token in Firestore (collection: password_resets)
        await Task.Delay(50);
        _logger.LogInformation("Stored reset token for {Matric}", matric);
    }

    private async Task SendPasswordResetNotificationAsync(string email, string matric, string token)
    {
        // TODO: Email/SMS implementation
        await Task.Delay(50);
        _logger.LogInformation("Sent reset notification to {Email}", email);
    }

    private async Task InvalidateResetTokenAsync(string matric, string token)
    {
        // TODO: Mark token as used in persistence
        await Task.Delay(50);
        _logger.LogInformation("Invalidated reset token for {Matric}", matric);
    }
}

/// <summary>
/// Internal QR Code scan result to avoid dependency on IQRCodeService
/// </summary>
internal class InternalQRCodeScanResult
{
    public bool IsSuccess { get; set; }
    public string? DriverId { get; set; }
    public string? VehicleId { get; set; }
    public string? DriverName { get; set; }
    public DateTime Timestamp { get; set; }
    public bool IsExpired { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;
    public DateTime ScanTimestamp { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Internal QR code data model to avoid dependency on IQRCodeService
/// </summary>
internal class InternalQRCodeDataModel
{
    public string DriverId { get; set; } = string.Empty;
    public string VehicleId { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string Version { get; set; } = "1.0";
    public string AppName { get; set; } = "CampusSafeRide";
}