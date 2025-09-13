using System.Text.Json;
using System.Text.RegularExpressions;
using CampusSafeRide.Models;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;
using CampusSafeRide.Extensions;
using CampusSafeRide.Services.Interfaces;

namespace CampusSafeRide.Services;

public class StudentService : IStudentService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<StudentService> _logger;
    private readonly IAuthenticationService _authService;
    private readonly IStudentFirestoreService _studentFirestoreService;
    private readonly IQRCodeService _qrCodeService;
    private readonly IRideFirestoreService _rideFirestoreService;
    private const string FIRESTORE_BASE_URL = "https://firestore.googleapis.com/v1/projects";

    public StudentService(
        HttpClient httpClient, 
        ILogger<StudentService> logger,
        IAuthenticationService authService,
        IStudentFirestoreService studentFirestoreService,
        IQRCodeService qrCodeService,
        IRideFirestoreService rideFirestoreService)
    {
        _httpClient = httpClient;
        _logger = logger;
        _authService = authService;
        _studentFirestoreService = studentFirestoreService;
        _qrCodeService = qrCodeService;
        _rideFirestoreService = rideFirestoreService;
    }

    public async Task<StudentRegistrationResult> RegisterStudentAsync(StudentRegistrationRequest request)
    {
        var result = new StudentRegistrationResult();
        
        try
        {
            _logger.LogInformation("Starting student registration for matriculation: {MatricNumber}", 
                request.MatriculationNumber);

            // Validate the registration request
            var validationErrors = await ValidateRegistrationRequestAsync(request);
            if (validationErrors.Any())
            {
                result.Errors = validationErrors;
                return result;
            }

            // Create Firebase user account first
            var authResult = await _authService.SignUpAsync(request.EmailAddress, request.Password);
            if (authResult == null)
            {
                result.Errors.Add("Failed to create user account. Please try again.");
                return result;
            }

            // Create student profile using Firestore service
            var studentProfile = new StudentProfile
            {
                UserId = authResult.UserId,
                FullName = request.FullName.Trim(),
                MatriculationNumber = request.MatriculationNumber.ToUpper().Trim(),
                Department = request.Department,
                Faculty = request.Faculty,
                PhoneNumber = request.PhoneNumber.Trim(),
                EmailAddress = request.EmailAddress.ToLower().Trim(),
                Status = StudentAccountStatus.Active
            };

            // Upload profile photo if provided
            if (!string.IsNullOrEmpty(request.ProfilePhotoBase64))
            {
                var photoUrl = await UploadProfilePhotoAsync(authResult.UserId!, request.ProfilePhotoBase64);
                studentProfile.ProfilePhotoUrl = photoUrl;
            }

            // Save student profile using Firestore service
            var studentId = await _studentFirestoreService.AddAsync(studentProfile);
            if (string.IsNullOrEmpty(studentId))
            {
                result.Errors.Add("Failed to save student profile. Please contact support.");
                return result;
            }

            result.IsSuccess = true;
            result.UserId = studentId;
            result.Profile = studentProfile;
            
            _logger.LogInformation("Successfully registered student: {MatricNumber}", 
                request.MatriculationNumber);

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
            _logger.LogInformation("Fetching student profile for user: {UserId}", userId);
            
            return await _studentFirestoreService.GetByIdAsync(userId);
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
            _logger.LogInformation("Updating student profile for user: {UserId}", userId);
            
            // Prevent matriculation number changes (REQ-STU-003)
            var existingProfile = await _studentFirestoreService.GetByIdAsync(userId);
            if (existingProfile != null)
            {
                profile.MatriculationNumber = existingProfile.MatriculationNumber;
                profile.CreatedAt = existingProfile.CreatedAt;
            }
            
            profile.UpdateTimestamp();
            
            return await _studentFirestoreService.UpdateAsync(profile);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating student profile for user: {UserId}", userId);
            return false;
        }
    }

    public async Task<ValidationResult> ValidateMatriculationNumberAsync(string matriculationNumber)
    {
        var result = new ValidationResult();
        
        try
        {
            // Validate format: Assuming format like "U16CS1001" (University of Jos format)
            var matricPattern = @"^U\d{2}[A-Z]{2,4}\d{4}$";
            if (!Regex.IsMatch(matriculationNumber.ToUpper(), matricPattern))
            {
                result.ErrorMessage = "Invalid matriculation number format. Expected format: U16CS1001";
                return result;
            }

            // Check uniqueness using Firestore service
            var isUnique = await _studentFirestoreService.IsMatriculationNumberUniqueAsync(matriculationNumber);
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
            _logger.LogError(ex, "Error validating matriculation number: {MatricNumber}", matriculationNumber);
            result.ErrorMessage = "Unable to validate matriculation number. Please try again.";
            return result;
        }
    }

    public async Task<ValidationResult> ValidateEmailAsync(string email)
    {
        var result = new ValidationResult();
        
        try
        {
            // Validate email format
            var emailPattern = @"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$";
            if (!Regex.IsMatch(email, emailPattern))
            {
                result.ErrorMessage = "Please enter a valid email address.";
                return result;
            }

            // Prefer institutional email
            if (!email.ToLower().Contains("unijos.edu.ng") && !email.ToLower().Contains("student.unijos.edu.ng"))
            {
                // Just a warning, not an error
                _logger.LogInformation("Non-institutional email used: {Email}", email);
            }

            // Check uniqueness using Firestore service
            var isUnique = await _studentFirestoreService.IsEmailUniqueAsync(email);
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
            result.ErrorMessage = "Unable to validate email address. Please try again.";
            return result;
        }
    }

    public async Task<string?> UploadProfilePhotoAsync(string userId, string base64Image)
    {
        try
        {
            _logger.LogInformation("Uploading profile photo for user: {UserId}", userId);
            
            // TODO: Implement Firebase Storage upload
            // For now, return a placeholder URL
            await Task.Delay(1000); // Simulate upload time
            
            return $"https://storage.firebase.com/profile_photos/{userId}.jpg";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading profile photo for user: {UserId}", userId);
            return null;
        }
    }

    /// <summary>
    /// Scan QR code and log ride - REQ-STU-005, REQ-STU-006
    /// </summary>
    public async Task<RideLogResult> ScanQRCodeAndLogRideAsync(string qrCodeData)
    {
        var result = new RideLogResult();

        try
        {
            _logger.LogInformation("Processing QR code scan for ride logging");

            // Get current student
            var currentUserId = await _authService.GetCurrentUserIdAsync();
            if (string.IsNullOrEmpty(currentUserId))
            {
                result.Errors.Add("Please sign in to log rides");
                return result;
            }

            var student = await _studentFirestoreService.GetByIdAsync(currentUserId);
            if (student == null)
            {
                result.Errors.Add("Student profile not found");
                return result;
            }

            // Parse and validate QR code
            var scanResult = await _qrCodeService.ParseQRCodeDataAsync(qrCodeData);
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

            // Create and log the ride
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

            _logger.LogInformation("Ride logged successfully: {RideId} for Student: {StudentId}, Driver: {DriverId}", 
                rideId, currentUserId, scanResult.DriverId);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing QR code scan for ride logging");
            result.Errors.Add("An unexpected error occurred while logging ride. Please try again.");
            return result;
        }
    }

    /// <summary>
    /// Get student's ride history - REQ-STU-007
    /// </summary>
    public async Task<IEnumerable<Ride>> GetStudentRideHistoryAsync(string userId)
    {
        try
        {
            _logger.LogInformation("Fetching ride history for student: {UserId}", userId);
            
            return await _rideFirestoreService.GetByStudentIdAsync(userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching ride history for student: {UserId}", userId);
            return Enumerable.Empty<Ride>();
        }
    }

    private async Task<List<string>> ValidateRegistrationRequestAsync(StudentRegistrationRequest request)
    {
        var errors = new List<string>();

        // Required field validations
        if (string.IsNullOrWhiteSpace(request.FullName))
            errors.Add("Full name is required.");

        if (string.IsNullOrWhiteSpace(request.MatriculationNumber))
            errors.Add("Matriculation number is required.");

        if (string.IsNullOrWhiteSpace(request.Department))
            errors.Add("Department is required.");

        if (string.IsNullOrWhiteSpace(request.Faculty))
            errors.Add("Faculty is required.");

        if (string.IsNullOrWhiteSpace(request.PhoneNumber))
            errors.Add("Phone number is required.");

        if (string.IsNullOrWhiteSpace(request.EmailAddress))
            errors.Add("Email address is required.");

        if (string.IsNullOrWhiteSpace(request.Password))
            errors.Add("Password is required.");

        // Password validation
        if (request.Password.Length < 8)
            errors.Add("Password must be at least 8 characters long.");

        if (request.Password != request.ConfirmPassword)
            errors.Add("Passwords do not match.");

        // Validate phone number format
        var phonePattern = @"^(\+234|0)[789]\d{9}$";
        if (!string.IsNullOrWhiteSpace(request.PhoneNumber) && 
            !Regex.IsMatch(request.PhoneNumber, phonePattern))
        {
            errors.Add("Please enter a valid Nigerian phone number.");
        }

        // Validate faculty and department combination
        if (!string.IsNullOrWhiteSpace(request.Faculty) && 
            !string.IsNullOrWhiteSpace(request.Department))
        {
            var departments = UniversityData.GetDepartments(request.Faculty);
            if (!departments.Contains(request.Department))
            {
                errors.Add("Invalid department for the selected faculty.");
            }
        }

        // Validate matriculation number format and uniqueness
        if (!string.IsNullOrWhiteSpace(request.MatriculationNumber))
        {
            var matricValidation = await ValidateMatriculationNumberAsync(request.MatriculationNumber);
            if (!matricValidation.IsValid)
            {
                errors.Add(matricValidation.ErrorMessage);
            }
        }

        // Validate email format and uniqueness
        if (!string.IsNullOrWhiteSpace(request.EmailAddress))
        {
            var emailValidation = await ValidateEmailAsync(request.EmailAddress);
            if (!emailValidation.IsValid)
            {
                errors.Add(emailValidation.ErrorMessage);
            }
        }

        return errors;
    }
}