using System.Text.Json;
using System.Text.RegularExpressions;
using CampusSafeRide.Models;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;
using Google.Cloud.Firestore;
using CampusSafeRide.Extensions;
using CampusSafeRide.Services.Interfaces;
using QRCodeGenerationResult = CampusSafeRide.Services.Interfaces.QRCodeGenerationResult;

namespace CampusSafeRide.Services;

public class DriverService : IDriverService
{
    private readonly ILogger<DriverService> _logger;
    private readonly IAuthenticationService _authService;
    private readonly FirestoreDb _firestoreDb;
    private readonly IQRCodeService _qrCodeService;
    private readonly IRideFirestoreService _rideFirestoreService;
    private readonly IActivityService _activityService;
    private const string DRIVERS_COLLECTION = "drivers";

    public DriverService(
        ILogger<DriverService> logger,
        IAuthenticationService authService,
        FirestoreDb firestoreDb,
        IQRCodeService qrCodeService,
        IRideFirestoreService rideFirestoreService,
        IActivityService activityService)
    {
        _logger = logger;
        _authService = authService;
        _firestoreDb = firestoreDb;
        _qrCodeService = qrCodeService;
        _rideFirestoreService = rideFirestoreService;
        _activityService = activityService;
    }

    // ================= Registration & Profile =================
    public async Task<DriverRegistrationResult> RegisterDriverAsync(DriverRegistrationRequest request)
    {
        var result = new DriverRegistrationResult();
        
        try
        {
            _logger.LogInformation("Starting driver registration for driver ID: {DriverId}", request.DriverId);

            // Validate the registration request
            var validationErrors = await ValidateDriverRegistrationRequestAsync(request);
            if (validationErrors.Any())
            {
                result.Errors = validationErrors;
                return result;
            }

            // Create Firebase user account first
            var authResult = await _authService.SignUpAsync(request.EmailAddress, request.Password);
            if (authResult == null)
            {
                result.Errors.Add("Failed to create driver account. Please try again.");
                return result;
            }

            // Create document reference first and set ID
            var driverRef = _firestoreDb.Collection(DRIVERS_COLLECTION).Document();

            // Create driver profile
            var driverProfile = new DriverProfile
            {
                Id = driverRef.Id,  // Set the ID from the document reference
                UserId = authResult.UserId,
                FullName = request.FullName.Trim(),
                DriverId = request.DriverId.ToUpper().Trim(),
                PhoneNumber = request.PhoneNumber.Trim(),
                EmailAddress = request.EmailAddress.ToLower().Trim(),
                NationalIdOrLicense = request.NationalIdOrLicense.Trim(),
                AssignedKekeId = request.AssignedKekeId.ToUpper().Trim(),
                EmergencyContact = request.EmergencyContact?.Trim(),
                LicenseExpiryDate = request.LicenseExpiryDate.HasValue 
                    ? Timestamp.FromDateTime(request.LicenseExpiryDate.Value.ToUniversalTime()) 
                    : null,
                YearsOfExperience = request.YearsOfExperience,
                Status = DriverAccountStatus.Pending // Requires admin approval
                // CreatedAt and UpdatedAt are automatically set by BaseFirestoreEntity
            };

            // Upload driver photo (mandatory)
            if (!string.IsNullOrEmpty(request.ProfilePhotoBase64))
            {
                var photoUrl = await UploadDriverPhotoAsync(authResult.UserId!, request.ProfilePhotoBase64);
                driverProfile.ProfilePhotoUrl = photoUrl;
            }

            // Use the document reference to set the data
            await driverRef.SetAsync(driverProfile).ConfigureAwait(false);

            // Log activity
            await _activityService.LogActivityAsync("DriverRegistration", 
                $"Driver {request.DriverId} registered and pending approval", authResult.UserId);

            result.IsSuccess = true;
            result.UserId = authResult.UserId;
            result.Profile = driverProfile;
            result.RequiresApproval = true;
            
            _logger.LogInformation("Successfully registered driver: {DriverId} - Pending approval", request.DriverId);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during driver registration");
            result.Errors.Add("An unexpected error occurred during registration. Please try again.");
            return result;
        }
    }

    public async Task<DriverProfile?> GetDriverProfileAsync(string userId)
    {
        try
        {
            var snapshot = await _firestoreDb.Collection(DRIVERS_COLLECTION)
                .WhereEqualTo("userId", userId)
                .Limit(1)
                .GetSnapshotAsync().ConfigureAwait(false);
            
            return snapshot.Documents.FirstOrDefault()?.ConvertTo<DriverProfile>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching driver profile for user: {UserId}", userId);
            return null;
        }
    }

    public async Task<bool> UpdateDriverProfileAsync(string userId, DriverProfile profile)
    {
        try
        {
            var existingProfile = await GetDriverProfileAsync(userId);
            if (existingProfile == null)
                return false;

            // Prevent critical field changes (REQ-DRV-003)
            profile.DriverId = existingProfile.DriverId;
            profile.AssignedKekeId = existingProfile.AssignedKekeId;
            profile.Status = existingProfile.Status;
            profile.CreatedAt = existingProfile.CreatedAt;
            profile.ApprovedAt = existingProfile.ApprovedAt;
            profile.ApprovedBy = existingProfile.ApprovedBy;
            profile.Id = existingProfile.Id;
            profile.UpdatedAt = TimestampExtensions.ToFirestoreTimestamp(DateTime.UtcNow);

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

            var docRef = _firestoreDb.Collection(DRIVERS_COLLECTION).Document(userId);
            await docRef.SetAsync(profile, SetOptions.Overwrite).ConfigureAwait(false);
            
            // Log activity
            await _activityService.LogActivityAsync("ProfileUpdate", "Driver profile updated", userId);
            
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating driver profile for user: {UserId}", userId);
            return false;
        }
    }

    // ================= Validation =================
    public async Task<ValidationResult> ValidateDriverIdAsync(string driverId)
    {
        var result = new ValidationResult();
        
        try
        {
            // Validate format: Assuming format like "DRV001" or "UNIJOS-DRV-001"
            var driverPattern = @"^(UNIJOS-)?DRV-?\d{3,6}$";
            if (!Regex.IsMatch(driverId.ToUpper(), driverPattern))
            {
                result.ErrorMessage = "Invalid driver ID format. Expected format: DRV001 or UNIJOS-DRV-001";
                return result;
            }

            // Check uniqueness in database
            var isUnique = await IsDriverIdUniqueAsync(driverId);
            if (!isUnique)
            {
                result.ErrorMessage = "This driver ID is already registered.";
                return result;
            }

            result.IsValid = true;
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating driver ID: {DriverId}", driverId);
            result.ErrorMessage = "Unable to validate driver ID. Please try again.";
            return result;
        }
    }

    public async Task<ValidationResult> ValidateKekeIdAsync(string kekeId)
    {
        var result = new ValidationResult();
        
        try
        {
            // Validate format: Vehicle plate number format
            var kekePattern = @"^[A-Z]{2,3}-?\d{3,4}-?[A-Z]{1,2}$";
            if (!Regex.IsMatch(kekeId.ToUpper(), kekePattern))
            {
                result.ErrorMessage = "Invalid vehicle ID format. Expected format: ABC-123-XY";
                return result;
            }

            // Check availability
            var isAvailable = await IsVehicleIdUniqueAsync(kekeId);
            if (!isAvailable)
            {
                result.ErrorMessage = "This vehicle ID is already assigned to another driver.";
                return result;
            }

            result.IsValid = true;
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating keke ID: {KekeId}", kekeId);
            result.ErrorMessage = "Unable to validate vehicle ID. Please try again.";
            return result;
        }
    }

    // ================= Media =================
    public async Task<string?> UploadDriverPhotoAsync(string userId, string base64Image)
    {
        try
        {
            // TODO: Implement Firebase Storage upload
            await Task.Delay(250); // Simulate upload time
            return $"https://storage.example.com/driver_photos/{userId}.jpg";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading driver photo for user: {UserId}", userId);
            return null;
        }
    }

    // ================= Authentication (REQ-DRV-002) =================
    public async Task<AuthResult?> AuthenticateDriverAsync(string driverId, string password)
    {
        try
        {
            if (!IsValidDriverIdFormat(driverId))
            {
                await _activityService.LogActivityAsync("DriverAuthFailed", $"Invalid driver ID format: {driverId}");
                return null;
            }

            // Look up driver by driver ID
            var driver = await GetDriverByDriverIdAsync(driverId.ToUpper().Trim());
            if (driver == null)
            {
                await _activityService.LogActivityAsync("DriverAuthFailed", $"Driver ID not found: {driverId}");
                return null;
            }

            // Check if driver is approved
            if (driver.Status != DriverAccountStatus.Active)
            {
                await _activityService.LogActivityAsync("DriverAuthFailed", $"Driver not active: {driverId} - Status: {driver.Status}");
                return null;
            }

            var authResult = await _authService.SignInAsync(driver.EmailAddress, password);
            if (authResult == null)
            {
                await _activityService.LogActivityAsync("DriverAuthFailed", $"Password mismatch: {driverId}");
                return null;
            }

            await _activityService.LogActivityAsync("DriverAuthSuccess", $"Driver authenticated: {driverId}", authResult.UserId);
            return authResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error authenticating driver: {DriverId}", driverId);
            await _activityService.LogActivityAsync("DriverAuthError", $"Error auth {driverId}: {ex.Message}");
            return null;
        }
    }

    public async Task<bool> ChangePasswordAsync(string driverId, string currentPassword, string newPassword)
    {
        try
        {
            var profile = await GetDriverProfileAsync(driverId);
            if (profile == null) return false;

            var authResult = await _authService.SignInAsync(profile.EmailAddress, currentPassword);
            if (authResult == null) return false;

            if (!IsStrongPassword(newPassword)) return false;

            // TODO: Implement actual password change via Firebase Admin SDK.
            await Task.Delay(300);
            await _activityService.LogActivityAsync("PasswordChangeSuccess", "Driver password changed", driverId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error changing password for driver: {DriverId}", driverId);
            await _activityService.LogActivityAsync("PasswordChangeError", ex.Message, driverId);
            return false;
        }
    }

    // ================= QR Code Generation (REQ-DRV-005) =================
    public async Task<QRCodeGenerationResult> GenerateQRCodeAsync(string driverId)
    {
        try
        {
            var driver = await GetDriverByDriverIdAsync(driverId);
            if (driver == null)
            {
                return new QRCodeGenerationResult
                {
                    IsSuccess = false,
                    ErrorMessage = "Driver not found"
                };
            }

            if (driver.Status != DriverAccountStatus.Active)
            {
                return new QRCodeGenerationResult
                {
                    IsSuccess = false,
                    ErrorMessage = "Driver account is not active"
                };
            }

            // Generate QR code using the QR code service
            var qrCodeResult = await _qrCodeService.GenerateDriverQRCodeAsync(driver.DriverId, driver.AssignedKekeId);
            
            if (qrCodeResult.IsSuccess)
            {
                await _activityService.LogActivityAsync("QRCodeGenerated", $"QR code generated for driver: {driverId}", driver.UserId);
                _logger.LogInformation("QR code generated for driver: {DriverId}", driverId);
            }

            return qrCodeResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating QR code for driver: {DriverId}", driverId);
            return new QRCodeGenerationResult
            {
                IsSuccess = false,
                ErrorMessage = "Failed to generate QR code. Please try again."
            };
        }
    }

    // ================= Ride History (REQ-DRV-007) =================
    public async Task<IEnumerable<Ride>> GetDriverRideHistoryAsync(string driverId)
    {
        try
        {
            return await _rideFirestoreService.GetByDriverIdAsync(driverId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching ride history for driver: {DriverId}", driverId);
            return Enumerable.Empty<Ride>();
        }
    }

    public async Task<DriverWithRidesDto?> GetDriverWithRidesAsync(string driverId)
    {
        try
        {
            var driver = await GetDriverByDriverIdAsync(driverId);
            if (driver == null) return null;
            
            var recent = (await _rideFirestoreService.GetByDriverIdAsync(driverId))
                .OrderByDescending(r => r.Timestamp)
                .Take(10)
                .ToList();
            var total = await _rideFirestoreService.GetRideCountByDriverAsync(driverId);
            
            return new DriverWithRidesDto 
            { 
                Driver = driver, 
                TotalRides = total, 
                RecentRides = recent 
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error building driver with rides DTO: {DriverId}", driverId);
            return null;
        }
    }

    // ================= Reports & Feedback (REQ-DRV-008, REQ-DRV-009) =================
    public async Task<IEnumerable<IncidentReport>> GetDriverReportsAsync(string driverId)
    {
        try
        {
            // TODO: Implement when IIncidentReportFirestoreService is available
            await Task.Delay(100);
            return Enumerable.Empty<IncidentReport>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching reports for driver: {DriverId}", driverId);
            return Enumerable.Empty<IncidentReport>();
        }
    }

    public async Task<bool> RespondToReportAsync(string reportId, string driverId, string response)
    {
        try
        {
            // TODO: Implement report response functionality
            await _activityService.LogActivityAsync("ReportResponse", $"Driver {driverId} responded to report {reportId}", driverId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error responding to report: {ReportId} by driver: {DriverId}", reportId, driverId);
            return false;
        }
    }

    // ================= Admin Operations =================
    public async Task<bool> ApproveDriverAsync(string driverId, string approvedBy)
    {
        try
        {
            var driver = await GetDriverByDriverIdAsync(driverId);
            if (driver == null) return false;

            driver.Status = DriverAccountStatus.Active;
            driver.ApprovedAt = Timestamp.GetCurrentTimestamp();
            driver.ApprovedBy = approvedBy;
            driver.UpdatedAt = TimestampExtensions.ToFirestoreTimestamp(DateTime.UtcNow);

            var docRef = _firestoreDb.Collection(DRIVERS_COLLECTION).Document(driver.Id);
            await docRef.SetAsync(driver, SetOptions.Overwrite).ConfigureAwait(false);

            await _activityService.LogActivityAsync("DriverApproval", $"Driver {driverId} approved by {approvedBy}", driver.UserId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error approving driver: {DriverId}", driverId);
            return false;
        }
    }

    public async Task<bool> SuspendDriverAsync(string driverId, string suspendedBy)
    {
        try
        {
            var driver = await GetDriverByDriverIdAsync(driverId);
            if (driver == null) return false;

            driver.Status = DriverAccountStatus.Suspended;
            driver.ApprovedBy = suspendedBy;
            driver.UpdatedAt = TimestampExtensions.ToFirestoreTimestamp(DateTime.UtcNow);

            var docRef = _firestoreDb.Collection(DRIVERS_COLLECTION).Document(driver.Id);
            await docRef.SetAsync(driver, SetOptions.Overwrite).ConfigureAwait(false);

            await _activityService.LogActivityAsync("DriverSuspension", $"Driver {driverId} suspended by {suspendedBy}", driver.UserId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error suspending driver: {DriverId}", driverId);
            return false;
        }
    }

    public async Task<IEnumerable<DriverProfile>> GetPendingApprovalAsync()
    {
        try
        {
            var snapshot = await _firestoreDb.Collection(DRIVERS_COLLECTION)
                .WhereEqualTo("status", DriverAccountStatus.Pending)
                .GetSnapshotAsync().ConfigureAwait(false);
            
            return snapshot.Documents.Select(doc => doc.ConvertTo<DriverProfile>());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching pending driver approvals");
            return Enumerable.Empty<DriverProfile>();
        }
    }

    public async Task<bool> IsDriverApprovedAsync(string userId)
    {
        try
        {
            var profile = await GetDriverProfileAsync(userId);
            return profile?.Status == DriverAccountStatus.Active;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking driver approval status for user: {UserId}", userId);
            return false;
        }
    }

    // ================= Internal Helpers =================
    private async Task<List<string>> ValidateDriverRegistrationRequestAsync(DriverRegistrationRequest request)
    {
        var errors = new List<string>();

        // Required field validations
        if (string.IsNullOrWhiteSpace(request.FullName))
            errors.Add("Full name is required.");

        if (string.IsNullOrWhiteSpace(request.DriverId))
            errors.Add("Driver ID is required.");

        if (string.IsNullOrWhiteSpace(request.PhoneNumber))
            errors.Add("Phone number is required.");

        if (string.IsNullOrWhiteSpace(request.EmailAddress))
            errors.Add("Email address is required.");

        if (string.IsNullOrWhiteSpace(request.NationalIdOrLicense))
            errors.Add("National ID or Driver's License number is required.");

        if (string.IsNullOrWhiteSpace(request.AssignedKekeId))
            errors.Add("Assigned Keke ID is required.");

        if (string.IsNullOrWhiteSpace(request.Password))
            errors.Add("Password is required.");

        //if (string.IsNullOrWhiteSpace(request.ProfilePhotoBase64))
        //    errors.Add("Profile photo is required for drivers.");

        // Password validation
        if (request.Password.Length < 8)
            errors.Add("Password must be at least 8 characters long.");

        if (request.Password != request.ConfirmPassword)
            errors.Add("Passwords do not match.");

        // Phone number validation
        var phonePattern = @"^(\+234|0)[789]\d{9}$";
        if (!string.IsNullOrWhiteSpace(request.PhoneNumber) && 
            !Regex.IsMatch(request.PhoneNumber, phonePattern))
        {
            errors.Add("Please enter a valid Nigerian phone number.");
        }

        // License expiry validation
        if (request.LicenseExpiryDate.HasValue && request.LicenseExpiryDate.Value <= DateTime.Now)
        {
            errors.Add("Driver's license has expired. Please renew before registration.");
        }

        // Experience validation
        if (request.YearsOfExperience.HasValue && request.YearsOfExperience.Value < 0)
        {
            errors.Add("Years of experience cannot be negative.");
        }

        // Validate driver ID format and uniqueness
        if (!string.IsNullOrWhiteSpace(request.DriverId))
        {
            var driverIdValidation = await ValidateDriverIdAsync(request.DriverId);
            if (!driverIdValidation.IsValid)
            {
                errors.Add(driverIdValidation.ErrorMessage);
            }
        }

        // Validate keke ID format and availability
        if (!string.IsNullOrWhiteSpace(request.AssignedKekeId))
        {
            var kekeIdValidation = await ValidateKekeIdAsync(request.AssignedKekeId);
            if (!kekeIdValidation.IsValid)
            {
                errors.Add(kekeIdValidation.ErrorMessage);
            }
        }

        return errors;
    }

    // Direct Firestore query methods to replace repository calls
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

    private async Task<DriverProfile?> GetDriverByEmailAsync(string email)
    {
        try
        {
            var snapshot = await _firestoreDb.Collection(DRIVERS_COLLECTION)
                .WhereEqualTo("emailAddress", email.ToLowerInvariant())
                .Limit(1)
                .GetSnapshotAsync().ConfigureAwait(false);
            
            return snapshot.Documents.FirstOrDefault()?.ConvertTo<DriverProfile>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error finding driver by email: {Email}", email);
            return null;
        }
    }

    private async Task<DriverProfile?> GetDriverByVehicleIdAsync(string vehicleId)
    {
        try
        {
            var snapshot = await _firestoreDb.Collection(DRIVERS_COLLECTION)
                .WhereEqualTo("assignedKekeId", vehicleId.ToUpperInvariant())
                .Limit(1)
                .GetSnapshotAsync().ConfigureAwait(false);
            
            return snapshot.Documents.FirstOrDefault()?.ConvertTo<DriverProfile>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error finding driver by vehicle ID: {VehicleId}", vehicleId);
            return null;
        }
    }

    private async Task<bool> IsDriverIdUniqueAsync(string driverId, string? excludeId = null)
    {
        var existing = await GetDriverByDriverIdAsync(driverId);
        return existing == null || (excludeId != null && existing.Id == excludeId);
    }

    private async Task<bool> IsEmailUniqueAsync(string email, string? excludeId = null)
    {
        var existing = await GetDriverByEmailAsync(email);
        return existing == null || (excludeId != null && existing.Id == excludeId);
    }

    private async Task<bool> IsVehicleIdUniqueAsync(string vehicleId, string? excludeId = null)
    {
        var existing = await GetDriverByVehicleIdAsync(vehicleId);
        return existing == null || (excludeId != null && existing.Id == excludeId);
    }

    private bool IsValidDriverIdFormat(string driverId) => Regex.IsMatch(driverId.ToUpper(), @"^(UNIJOS-)?DRV-?\d{3,6}$");
    private bool IsStrongPassword(string password) => password.Length >= 8 && password.Any(char.IsUpper) && password.Any(char.IsLower) && password.Any(char.IsDigit);
}

/// <summary>
/// DTO for driver with rides information
/// </summary>
public class DriverWithRidesDto
{
    public DriverProfile Driver { get; set; } = new();
    public long TotalRides { get; set; }
    public IEnumerable<Ride> RecentRides { get; set; } = new List<Ride>();
}