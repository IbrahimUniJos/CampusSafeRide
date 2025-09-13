using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CampusSafeRide.Models;
using CampusSafeRide.Services;
using Microsoft.Extensions.Logging;

namespace CampusSafeRide.ViewModels;

public partial class DriverRegistrationViewModel : ObservableObject
{
    private readonly IDriverService _driverService;
    private readonly IActivityService _activityService;
    private readonly ILogger<DriverRegistrationViewModel> _logger;

    [ObservableProperty]
    private string fullName = string.Empty;

    [ObservableProperty]
    private string driverId = string.Empty;

    [ObservableProperty]
    private string phoneNumber = string.Empty;

    [ObservableProperty]
    private string emailAddress = string.Empty;

    [ObservableProperty]
    private string nationalIdOrLicense = string.Empty;

    [ObservableProperty]
    private string assignedKekeId = string.Empty;

    [ObservableProperty]
    private string password = string.Empty;

    [ObservableProperty]
    private string confirmPassword = string.Empty;

    [ObservableProperty]
    private string profilePhotoBase64 = string.Empty;

    [ObservableProperty]
    private string? emergencyContact;

    [ObservableProperty]
    private DateTime? licenseExpiryDate;

    [ObservableProperty]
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

    public ObservableCollection<string> ValidationErrors { get; } = new();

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

        if (!await ValidateFormAsync())
        {
            ShowValidationErrors = true;
            CurrentStep = "Please fix validation errors";
            RegistrationProgress = 0.0;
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
                ValidationErrors.Clear();
                foreach (var error in result.Errors)
                {
                    ValidationErrors.Add(error);
                }
                
                ErrorMessage = "Registration failed. Please check the errors below.";
                ShowValidationErrors = true;
                RegistrationProgress = 0.0;
                CurrentStep = "Registration Failed";
                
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
            DriverIdValidationMessage = result.IsValid ? "? Valid" : result.ErrorMessage;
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
            KekeIdValidationMessage = result.IsValid ? "? Available" : result.ErrorMessage;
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
                var stream = await result.OpenReadAsync();
                var bytes = new byte[stream.Length];
                await stream.ReadAsync(bytes, 0, (int)stream.Length);
                ProfilePhotoBase64 = Convert.ToBase64String(bytes);
                HasProfilePhoto = true;
                
                await _activityService.LogActivityAsync("PhotoSelected", "Driver profile photo selected");
                _logger.LogInformation("Driver profile photo selected");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error selecting driver photo");
            await Application.Current!.MainPage!.DisplayAlert("Error", "Failed to select photo. Please try again.", "OK");
        }
    }

    [RelayCommand]
    private async Task NavigateToLogin()
    {
        await Shell.Current.GoToAsync("//login");
    }

    private async Task<bool> ValidateFormAsync()
    {
        ValidationErrors.Clear();

        // Required field validations
        if (string.IsNullOrWhiteSpace(FullName))
            ValidationErrors.Add("Full name is required");

        if (string.IsNullOrWhiteSpace(DriverId))
            ValidationErrors.Add("Driver ID is required");

        if (string.IsNullOrWhiteSpace(PhoneNumber))
            ValidationErrors.Add("Phone number is required");

        if (string.IsNullOrWhiteSpace(EmailAddress))
            ValidationErrors.Add("Email address is required");

        if (string.IsNullOrWhiteSpace(NationalIdOrLicense))
            ValidationErrors.Add("National ID or Driver's License is required");

        if (string.IsNullOrWhiteSpace(AssignedKekeId))
            ValidationErrors.Add("Assigned Keke ID is required");

        if (string.IsNullOrWhiteSpace(Password))
            ValidationErrors.Add("Password is required");

        if (string.IsNullOrWhiteSpace(ProfilePhotoBase64))
            ValidationErrors.Add("Profile photo is required for drivers");

        if (Password != ConfirmPassword)
            ValidationErrors.Add("Passwords do not match");

        if (Password.Length < 8)
            ValidationErrors.Add("Password must be at least 8 characters long");

        // License expiry validation
        if (LicenseExpiryDate.HasValue && LicenseExpiryDate.Value <= DateTime.Now)
            ValidationErrors.Add("Driver's license must be valid for at least the next month");

        // Experience validation
        if (YearsOfExperience.HasValue && YearsOfExperience.Value < 0)
            ValidationErrors.Add("Years of experience cannot be negative");

        // Validate driver ID format and availability
        if (!IsDriverIdValid && !string.IsNullOrWhiteSpace(DriverId))
        {
            await ValidateDriverId();
            if (!IsDriverIdValid)
                ValidationErrors.Add(DriverIdValidationMessage);
        }

        // Validate keke ID format and availability
        if (!IsKekeIdValid && !string.IsNullOrWhiteSpace(AssignedKekeId))
        {
            await ValidateKekeId();
            if (!IsKekeIdValid)
                ValidationErrors.Add(KekeIdValidationMessage);
        }

        return ValidationErrors.Count == 0;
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

    partial void OnProfilePhotoBase64Changed(string value)
    {
        HasProfilePhoto = !string.IsNullOrEmpty(value);
    }
}