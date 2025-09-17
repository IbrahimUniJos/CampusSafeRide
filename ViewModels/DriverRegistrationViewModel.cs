using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CampusSafeRide.Models;
using CampusSafeRide.Services;
using Microsoft.Extensions.Logging;

namespace CampusSafeRide.ViewModels;

public partial class DriverRegistrationViewModel : ObservableValidator
{
    private readonly IDriverService _driverService;
    private readonly IActivityService _activityService;
    private readonly ILogger<DriverRegistrationViewModel> _logger;

    [ObservableProperty]
    [Required(ErrorMessage = "Full name is required")]
    [MinLength(2, ErrorMessage = "Full name must be at least 2 characters")]
    [MaxLength(100, ErrorMessage = "Full name cannot exceed 100 characters")]
    [NotifyDataErrorInfo]
    private string fullName = string.Empty;

    [ObservableProperty]
    [Required(ErrorMessage = "Driver ID is required")]
    [RegularExpression(@"^(UNIJOS-)?DRV-?\d{3,6}$", ErrorMessage = "Invalid driver ID format. Expected format: DRV001 or UNIJOS-DRV-001")]
    [NotifyDataErrorInfo]
    private string driverId = string.Empty;

    [ObservableProperty]
    [Required(ErrorMessage = "Phone number is required")]
    [RegularExpression(@"^(\+234|0)[789]\d{9}$", ErrorMessage = "Please enter a valid Nigerian phone number")]
    [NotifyDataErrorInfo]
    private string phoneNumber = string.Empty;

    [ObservableProperty]
    [Required(ErrorMessage = "Email address is required")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address")]
    //[RegularExpression(@"^[a-zA-Z0-9]+@(unijos\.edu\.ng|staff\.unijos\.edu\.ng)$", 
    //    ErrorMessage = "Please enter a valid University of Jos email address")]
    [NotifyDataErrorInfo]
    private string emailAddress = string.Empty;

    [ObservableProperty]
    [Required(ErrorMessage = "National ID or Driver's License is required")]
    [MinLength(8, ErrorMessage = "ID number must be at least 8 characters")]
    [NotifyDataErrorInfo]
    private string nationalIdOrLicense = string.Empty;

    [ObservableProperty]
    [Required(ErrorMessage = "Assigned Keke ID is required")]
    [RegularExpression(@"^[A-Z]{2,3}-?\d{3,4}-?[A-Z]{1,2}$", ErrorMessage = "Invalid vehicle ID format. Expected format: ABC-123-XY")]
    [NotifyDataErrorInfo]
    private string assignedKekeId = string.Empty;

    [ObservableProperty]
    [Required(ErrorMessage = "Password is required")]
    [MinLength(8, ErrorMessage = "Password must be at least 8 characters long")]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).*$", 
        ErrorMessage = "Password must contain at least one uppercase letter, one lowercase letter, and one number")]
    [NotifyDataErrorInfo]
    private string password = string.Empty;

    [ObservableProperty]
    [Required(ErrorMessage = "Please confirm your password")]
    [NotifyDataErrorInfo]
    private string confirmPassword = string.Empty;

    [ObservableProperty]
    //[Required(ErrorMessage = "Profile photo is required for drivers")]
    //[NotifyDataErrorInfo]
    private string profilePhotoBase64 = string.Empty;

    [ObservableProperty]
    [Phone(ErrorMessage = "Please enter a valid phone number")]
    private string? emergencyContact;

    [ObservableProperty]
    [FutureDate(ErrorMessage = "License expiry date must be in the future")]
    private DateTime? licenseExpiryDate;

    [ObservableProperty]
    [Range(0, 50, ErrorMessage = "Years of experience must be between 0 and 50")]
    private int? yearsOfExperience;

    [ObservableProperty]
    private bool isLoading = false;

    [ObservableProperty]
    private string errorMessage = string.Empty;

    [ObservableProperty]
    private string successMessage = string.Empty;

    [ObservableProperty]
    private bool showValidationErrors = false;

    [ObservableProperty]
    private bool isDriverIdValid = false;

    [ObservableProperty]
    private bool isKekeIdValid = false;

    [ObservableProperty]
    private string driverIdValidationMessage = string.Empty;

    [ObservableProperty]
    private string kekeIdValidationMessage = string.Empty;

    [ObservableProperty]
    private bool hasProfilePhoto = false;

    [ObservableProperty]
    private double registrationProgress = 0.0;

    [ObservableProperty]
    private string currentStep = "Personal Information";

    public ObservableCollection<string> ValidationErrors { get; } = [];

    public DriverRegistrationViewModel(
        IDriverService driverService, 
        IActivityService activityService,
        ILogger<DriverRegistrationViewModel> logger)
    {
        _driverService = driverService;
        _activityService = activityService;
        _logger = logger;
        
        // Initialize with minimum date for license expiry
        LicenseExpiryDate = DateTime.Now.AddMonths(6); // Default to 6 months from now
    }

    [RelayCommand]
    private async Task RegisterDriver()
    {
        CurrentStep = "Validating Information";
        RegistrationProgress = 0.1;

        // Validate all properties using ObservableValidator
        ValidateAllProperties();

        if (HasErrors || !ValidatePasswordConfirmation())
        {
            CurrentStep = "Please fix validation errors";
            RegistrationProgress = 0.0;
            ShowValidationErrors = true;
            PopulateValidationErrorsCollection();
            return;
        }

        // Additional async validations
        if (!await ValidateDriverIdAvailabilityAsync() || !await ValidateKekeIdAvailabilityAsync())
        {
            CurrentStep = "Please fix validation errors";
            RegistrationProgress = 0.0;
            ShowValidationErrors = true;
            PopulateValidationErrorsCollection();
            return;
        }

        IsLoading = true;
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        RegistrationProgress = 0.2;
        CurrentStep = "Creating Account";

        try
        {
            await _activityService.LogActivityAsync("DriverRegistrationAttempt", 
                $"Driver registration attempt for ID: {DriverId}");

            var request = new DriverRegistrationRequest
            {
                FullName = FullName.Trim(),
                DriverId = DriverId.ToUpper().Trim(),
                PhoneNumber = PhoneNumber.Trim(),
                EmailAddress = EmailAddress.ToLower().Trim(),
                NationalIdOrLicense = NationalIdOrLicense.Trim(),
                AssignedKekeId = AssignedKekeId.ToUpper().Trim(),
                Password = Password,
                ConfirmPassword = ConfirmPassword,
                ProfilePhotoBase64 = ProfilePhotoBase64,
                EmergencyContact = EmergencyContact?.Trim(),
                LicenseExpiryDate = LicenseExpiryDate,
                YearsOfExperience = YearsOfExperience
            };

            _logger.LogInformation("Attempting to register driver: {DriverId}", request.DriverId);

            RegistrationProgress = 0.4;
            CurrentStep = "Validating Driver Credentials";

            var result = await _driverService.RegisterDriverAsync(request);

            if (result.IsSuccess)
            {
                RegistrationProgress = 0.8;
                CurrentStep = "Registration Successful";

                SuccessMessage = result.RequiresApproval 
                    ? "Registration successful! Your application is pending admin approval. You will be notified once approved."
                    : "Registration successful! Welcome to Campus Safe Ride.";

                await _activityService.LogActivityAsync("DriverRegistrationSuccess", 
                    $"Driver {request.DriverId} registered successfully", result.UserId);

                _logger.LogInformation("Driver registration successful: {DriverId}", request.DriverId);
                
                RegistrationProgress = 1.0;
                CurrentStep = "Complete";

                // Show success message and navigate
                await Task.Delay(3000);
                
                if (result.RequiresApproval)
                {
                    await Shell.Current.GoToAsync("//login");
                }
                else
                {
                    await Shell.Current.GoToAsync("//main");
                }
            }
            else
            {
                ErrorMessage = "Registration failed. Please check the errors below.";
                RegistrationProgress = 0.0;
                CurrentStep = "Registration Failed";
                ShowValidationErrors = true;
                
                // Add server validation errors to the collection
                ValidationErrors.Clear();
                foreach (var error in result.Errors)
                {
                    ValidationErrors.Add(error);
                }
                
                await _activityService.LogActivityAsync("DriverRegistrationFailed", 
                    $"Driver registration failed for ID: {DriverId} - Errors: {string.Join(", ", result.Errors)}");
                
                _logger.LogWarning("Driver registration failed: {Errors}", string.Join(", ", result.Errors));
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = "An unexpected error occurred. Please try again.";
            RegistrationProgress = 0.0;
            CurrentStep = "Error Occurred";
            
            await _activityService.LogActivityAsync("DriverRegistrationError", 
                $"Unexpected error during driver registration: {ex.Message}");
            
            _logger.LogError(ex, "Unexpected error during driver registration");
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task ValidateDriverId()
    {
        if (string.IsNullOrWhiteSpace(DriverId))
        {
            IsDriverIdValid = false;
            DriverIdValidationMessage = string.Empty;
            return;
        }

        try
        {
            var result = await _driverService.ValidateDriverIdAsync(DriverId);
            IsDriverIdValid = result.IsValid;
            DriverIdValidationMessage = result.IsValid ? "✓ Valid" : result.ErrorMessage;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating driver ID");
            IsDriverIdValid = false;
            DriverIdValidationMessage = "Unable to validate. Please try again.";
        }
    }

    [RelayCommand]
    private async Task ValidateKekeId()
    {
        if (string.IsNullOrWhiteSpace(AssignedKekeId))
        {
            IsKekeIdValid = false;
            KekeIdValidationMessage = string.Empty;
            return;
        }

        try
        {
            var result = await _driverService.ValidateKekeIdAsync(AssignedKekeId);
            IsKekeIdValid = result.IsValid;
            KekeIdValidationMessage = result.IsValid ? "✓ Available" : result.ErrorMessage;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating keke ID");
            IsKekeIdValid = false;
            KekeIdValidationMessage = "Unable to validate. Please try again.";
        }
    }

    [RelayCommand]
    private async Task SelectProfilePhoto()
    {
        try
        {
            var result = await MediaPicker.PickPhotoAsync(new MediaPickerOptions
            {
                Title = "Select Driver Photo (Required)"
            });

            if (result != null)
            {
                using var stream = await result.OpenReadAsync();
                using var memoryStream = new MemoryStream();
                await stream.CopyToAsync(memoryStream);
                var bytes = memoryStream.ToArray();
                ProfilePhotoBase64 = Convert.ToBase64String(bytes);
                HasProfilePhoto = true;
                
                await _activityService.LogActivityAsync("PhotoSelected", "Driver profile photo selected");
                _logger.LogInformation("Driver profile photo selected");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error selecting driver photo");
            await Shell.Current.DisplayAlert("Error", "Failed to select photo. Please try again.", "OK");
        }
    }

    [RelayCommand]
    private async Task NavigateToLogin()
    {
        await Shell.Current.GoToAsync("//login");
    }

    private bool ValidatePasswordConfirmation()
    {
        if (Password != ConfirmPassword)
        {
            // Since we can't directly add custom errors to ObservableValidator,
            // we'll handle this validation separately
            return false;
        }
        
        return true;
    }

    private async Task<bool> ValidateDriverIdAvailabilityAsync()
    {
        if (!string.IsNullOrWhiteSpace(DriverId))
        {
            await ValidateDriverId();
            return IsDriverIdValid;
        }
        return true;
    }

    private async Task<bool> ValidateKekeIdAvailabilityAsync()
    {
        if (!string.IsNullOrWhiteSpace(AssignedKekeId))
        {
            await ValidateKekeId();
            return IsKekeIdValid;
        }
        return true;
    }

    private void PopulateValidationErrorsCollection()
    {
        ValidationErrors.Clear();
        
        // Get all validation errors from the ObservableValidator
        foreach (var property in GetType().GetProperties())
        {
            var errors = GetErrors(property.Name);
            if (errors != null)
            {
                foreach (var error in errors.Cast<System.ComponentModel.DataAnnotations.ValidationResult>())
                {
                    if (error.ErrorMessage != null)
                    {
                        ValidationErrors.Add(error.ErrorMessage);
                    }
                }
            }
        }

        // Add custom validation errors
        if (Password != ConfirmPassword)
        {
            ValidationErrors.Add("Passwords do not match");
        }

        if (!IsDriverIdValid && !string.IsNullOrWhiteSpace(DriverId))
        {
            ValidationErrors.Add(DriverIdValidationMessage);
        }

        if (!IsKekeIdValid && !string.IsNullOrWhiteSpace(AssignedKekeId))
        {
            ValidationErrors.Add(KekeIdValidationMessage);
        }
    }

    partial void OnDriverIdChanged(string value)
    {
        if (!string.IsNullOrWhiteSpace(value) && value.Length >= 3)
        {
            _ = Task.Run(async () => await ValidateDriverIdCommand.ExecuteAsync(null));
        }
        else
        {
            IsDriverIdValid = false;
            DriverIdValidationMessage = string.Empty;
        }
    }

    partial void OnAssignedKekeIdChanged(string value)
    {
        if (!string.IsNullOrWhiteSpace(value) && value.Length >= 5)
        {
            _ = Task.Run(async () => await ValidateKekeIdCommand.ExecuteAsync(null));
        }
        else
        {
            IsKekeIdValid = false;
            KekeIdValidationMessage = string.Empty;
        }
    }

    partial void OnConfirmPasswordChanged(string value)
    {
        // Clear validation errors collection when password confirmation changes
        if (ValidationErrors.Contains("Passwords do not match"))
        {
            ValidationErrors.Remove("Passwords do not match");
        }
    }

    partial void OnPasswordChanged(string value)
    {
        // Clear validation errors collection when password changes
        if (ValidationErrors.Contains("Passwords do not match"))
        {
            ValidationErrors.Remove("Passwords do not match");
        }
    }

    partial void OnProfilePhotoBase64Changed(string value)
    {
        HasProfilePhoto = !string.IsNullOrEmpty(value);
    }
}

/// <summary>
/// Custom validation attribute for future dates
/// </summary>
public class FutureDateAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        if (value is DateTime dateTime)
        {
            return dateTime > DateTime.Now;
        }
        
        if (value is null)
        {
            return true; // Allow null values, use Required attribute for mandatory fields
        }
        
        return false;
    }
}