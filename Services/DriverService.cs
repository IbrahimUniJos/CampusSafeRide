using System.Text.Json;
using System.Text.RegularExpressions;
using CampusSafeRide.Models;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;
using Google.Cloud.Firestore;
using CampusSafeRide.Extensions;

namespace CampusSafeRide.Services;

public class DriverService : IDriverService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<DriverService> _logger;
    private readonly IAuthenticationService _authService;
    private readonly IActivityService _activityService;

    public DriverService(
        HttpClient httpClient, 
        ILogger<DriverService> logger,
        IAuthenticationService authService,
        IActivityService activityService)
    {
        _httpClient = httpClient;
        _logger = logger;
        _authService = authService;
        _activityService = activityService;
    }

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

            // Create driver profile
            var driverProfile = new DriverProfile
            {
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
                CreatedAt = DateTime.UtcNow.ToFirestoreTimestamp(),
                UpdatedAt = DateTime.UtcNow.ToFirestoreTimestamp(),
                Status = DriverAccountStatus.Pending // Requires admin approval
            };

            // Upload driver photo (mandatory)
            if (!string.IsNullOrEmpty(request.ProfilePhotoBase64))
            {
                var photoUrl = await UploadDriverPhotoAsync(authResult.UserId!, request.ProfilePhotoBase64);
                driverProfile.ProfilePhotoUrl = photoUrl;
            }

            // Save driver profile to database
            var saved = await SaveDriverProfileAsync(driverProfile);
            if (!saved)
            {
                result.Errors.Add("Failed to save driver profile. Please contact support.");
                return result;
            }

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
            _logger.LogInformation("Fetching driver profile for user: {UserId}", userId);
            
            // TODO: Implement Firestore retrieval
            return null;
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
            _logger.LogInformation("Updating driver profile for user: {UserId}", userId);
            
            // Prevent critical field changes (REQ-DRV-003)
            var existingProfile = await GetDriverProfileAsync(userId);
            if (existingProfile != null)
            {
                profile.DriverId = existingProfile.DriverId;
                profile.AssignedKekeId = existingProfile.AssignedKekeId;
                profile.Status = existingProfile.Status;
                profile.CreatedAt = existingProfile.CreatedAt;
                profile.ApprovedAt = existingProfile.ApprovedAt;
                profile.ApprovedBy = existingProfile.ApprovedBy;
            }
            
            profile.UpdatedAt = DateTime.UtcNow.ToFirestoreTimestamp();
            
            // Log activity
            await _activityService.LogActivityAsync("ProfileUpdate", "Driver profile updated", userId);
            
            // TODO: Implement Firestore update
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating driver profile for user: {UserId}", userId);
            return false;
        }
    }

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
            var isUnique = await CheckDriverIdUniquenessAsync(driverId);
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
            var isAvailable = await CheckKekeIdAvailabilityAsync(kekeId);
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

    public async Task<string?> UploadDriverPhotoAsync(string userId, string base64Image)
    {
        try
        {
            _logger.LogInformation("Uploading driver photo for user: {UserId}", userId);
            
            // TODO: Implement Firebase Storage upload
            await Task.Delay(1000); // Simulate upload time
            
            return $"https://storage.firebase.com/driver_photos/{userId}.jpg";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading driver photo for user: {UserId}", userId);
            return null;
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

        if (string.IsNullOrWhiteSpace(request.ProfilePhotoBase64))
            errors.Add("Profile photo is required for drivers.");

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

    private async Task<bool> SaveDriverProfileAsync(DriverProfile profile)
    {
        try
        {
            // TODO: Implement Firestore save
            _logger.LogInformation("Saving driver profile to Firestore: {UserId}", profile.UserId);
            
            await Task.Delay(500);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving driver profile: {UserId}", profile.UserId);
            return false;
        }
    }

    private async Task<bool> CheckDriverIdUniquenessAsync(string driverId)
    {
        try
        {
            // TODO: Implement Firestore query
            _logger.LogInformation("Checking driver ID uniqueness: {DriverId}", driverId);
            
            await Task.Delay(200);
            return true; // For now, assume all are unique
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking driver ID uniqueness: {DriverId}", driverId);
            return false;
        }
    }

    private async Task<bool> CheckKekeIdAvailabilityAsync(string kekeId)
    {
        try
        {
            // TODO: Implement Firestore query
            _logger.LogInformation("Checking keke ID availability: {KekeId}", kekeId);
            
            await Task.Delay(200);
            return true; // For now, assume all are available
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking keke ID availability: {KekeId}", kekeId);
            return false;
        }
    }
}