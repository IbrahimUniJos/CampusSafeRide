using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CampusSafeRide.Models;
using CampusSafeRide.Services;
using Microsoft.Extensions.Logging;

namespace CampusSafeRide.ViewModels;

public partial class StudentRegistrationViewModel : ObservableObject
{
    private readonly IStudentService _studentService;
    private readonly IActivityService _activityService;
    private readonly ILogger<StudentRegistrationViewModel> _logger;

    [ObservableProperty]
    private string fullName = string.Empty;

    [ObservableProperty]
    private string matriculationNumber = string.Empty;

    [ObservableProperty]
    private string selectedFaculty = string.Empty;

    [ObservableProperty]
    private string selectedDepartment = string.Empty;

    [ObservableProperty]
    private string phoneNumber = string.Empty;

    [ObservableProperty]
    private string emailAddress = string.Empty;

    [ObservableProperty]
    private string password = string.Empty;

    [ObservableProperty]
    private string confirmPassword = string.Empty;

    [ObservableProperty]
    private string? profilePhotoBase64;

    [ObservableProperty]
    private bool isLoading = false;

    [ObservableProperty]
    private string errorMessage = string.Empty;

    [ObservableProperty]
    private string successMessage = string.Empty;

    [ObservableProperty]
    private bool showValidationErrors = false;

    [ObservableProperty]
    private bool isMatriculationValid = false;

    [ObservableProperty]
    private bool isEmailValid = false;

    [ObservableProperty]
    private string matriculationValidationMessage = string.Empty;

    [ObservableProperty]
    private string emailValidationMessage = string.Empty;

    [ObservableProperty]
    private double registrationProgress = 0.0;

    [ObservableProperty]
    private string currentStep = "Fill Registration Form";

    [ObservableProperty]
    private bool hasProfilePhoto = false;

    public ObservableCollection<string> Faculties { get; } = new();
    public ObservableCollection<string> Departments { get; } = new();
    public ObservableCollection<string> ValidationErrors { get; } = new();

    public StudentRegistrationViewModel(IStudentService studentService, IActivityService activityService, ILogger<StudentRegistrationViewModel> logger)
    {
        _studentService = studentService;
        _activityService = activityService;
        _logger = logger;
        
        LoadFaculties();
        
        // Log page visit
        _ = Task.Run(async () => await _activityService.LogActivityAsync("PageVisit", "Student registration page visited"));
    }

    [RelayCommand]
    private async Task RegisterStudent()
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
            await _activityService.LogActivityAsync("StudentRegistrationAttempt", 
                $"Student registration attempt for matriculation: {MatriculationNumber}");

            var request = new StudentRegistrationRequest
            {
                FullName = FullName.Trim(),
                MatriculationNumber = MatriculationNumber.ToUpper().Trim(),
                Faculty = SelectedFaculty,
                Department = SelectedDepartment,
                PhoneNumber = PhoneNumber.Trim(),
                EmailAddress = EmailAddress.ToLower().Trim(),
                Password = Password,
                ConfirmPassword = ConfirmPassword,
                ProfilePhotoBase64 = ProfilePhotoBase64
            };

            _logger.LogInformation("Attempting to register student: {MatricNumber}", request.MatriculationNumber);

            RegistrationProgress = 0.4;
            CurrentStep = "Validating Student Data";

            var result = await _studentService.RegisterStudentAsync(request);

            if (result.IsSuccess)
            {
                RegistrationProgress = 0.8;
                CurrentStep = "Registration Successful";

                SuccessMessage = "Registration successful! Welcome to Campus Safe Ride.";
                
                await _activityService.LogActivityAsync("StudentRegistrationSuccess", 
                    $"Student {request.MatriculationNumber} registered successfully", result.UserId);
                
                _logger.LogInformation("Student registration successful: {MatricNumber}", request.MatriculationNumber);
                
                RegistrationProgress = 1.0;
                CurrentStep = "Complete";
                
                // Show success message briefly and navigate
                await Task.Delay(2000);
                await Shell.Current.GoToAsync("//main");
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
                
                await _activityService.LogActivityAsync("StudentRegistrationFailed", 
                    $"Student registration failed for matriculation: {MatriculationNumber} - Errors: {string.Join(", ", result.Errors)}");
                
                _logger.LogWarning("Student registration failed: {Errors}", string.Join(", ", result.Errors));
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = "An unexpected error occurred. Please try again.";
            RegistrationProgress = 0.0;
            CurrentStep = "Error Occurred";
            
            await _activityService.LogActivityAsync("StudentRegistrationError", 
                $"Unexpected error during student registration: {ex.Message}");
            
            _logger.LogError(ex, "Unexpected error during student registration");
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task ValidateMatriculationNumber()
    {
        if (string.IsNullOrWhiteSpace(MatriculationNumber))
        {
            IsMatriculationValid = false;
            MatriculationValidationMessage = string.Empty;
            return;
        }

        try
        {
            var result = await _studentService.ValidateMatriculationNumberAsync(MatriculationNumber);
            IsMatriculationValid = result.IsValid;
            MatriculationValidationMessage = result.IsValid ? "? Valid" : result.ErrorMessage;
            
            await _activityService.LogActivityAsync("MatriculationValidation", 
                $"Matriculation number validation: {MatriculationNumber} - {(result.IsValid ? "Valid" : "Invalid")}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating matriculation number");
            IsMatriculationValid = false;
            MatriculationValidationMessage = "Unable to validate. Please try again.";
        }
    }

    [RelayCommand]
    private async Task ValidateEmail()
    {
        if (string.IsNullOrWhiteSpace(EmailAddress))
        {
            IsEmailValid = false;
            EmailValidationMessage = string.Empty;
            return;
        }

        try
        {
            var result = await _studentService.ValidateEmailAsync(EmailAddress);
            IsEmailValid = result.IsValid;
            EmailValidationMessage = result.IsValid ? "? Available" : result.ErrorMessage;
            
            await _activityService.LogActivityAsync("EmailValidation", 
                $"Email validation: {EmailAddress} - {(result.IsValid ? "Valid" : "Invalid")}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating email");
            IsEmailValid = false;
            EmailValidationMessage = "Unable to validate. Please try again.";
        }
    }

    [RelayCommand]
    private async Task SelectProfilePhoto()
    {
        try
        {
            var result = await MediaPicker.PickPhotoAsync(new MediaPickerOptions
            {
                Title = "Select Profile Photo"
            });

            if (result != null)
            {
                var stream = await result.OpenReadAsync();
                var bytes = new byte[stream.Length];
                await stream.ReadAsync(bytes, 0, (int)stream.Length);
                ProfilePhotoBase64 = Convert.ToBase64String(bytes);
                HasProfilePhoto = true;
                
                await _activityService.LogActivityAsync("PhotoSelected", "Student profile photo selected");
                _logger.LogInformation("Profile photo selected");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error selecting profile photo");
            await Application.Current!.MainPage!.DisplayAlert("Error", "Failed to select photo. Please try again.", "OK");
        }
    }

    [RelayCommand]
    private async Task NavigateToLogin()
    {
        await Shell.Current.GoToAsync("//login");
    }

    private void LoadFaculties()
    {
        Faculties.Clear();
        foreach (var faculty in UniversityData.GetFaculties())
        {
            Faculties.Add(faculty);
        }
    }

    private void LoadDepartments()
    {
        Departments.Clear();
        if (!string.IsNullOrEmpty(SelectedFaculty))
        {
            foreach (var department in UniversityData.GetDepartments(SelectedFaculty))
            {
                Departments.Add(department);
            }
        }
    }

    private async Task<bool> ValidateFormAsync()
    {
        ValidationErrors.Clear();

        // Required field validations
        if (string.IsNullOrWhiteSpace(FullName))
            ValidationErrors.Add("Full name is required");

        if (string.IsNullOrWhiteSpace(MatriculationNumber))
            ValidationErrors.Add("Matriculation number is required");

        if (string.IsNullOrWhiteSpace(SelectedFaculty))
            ValidationErrors.Add("Faculty is required");

        if (string.IsNullOrWhiteSpace(SelectedDepartment))
            ValidationErrors.Add("Department is required");

        if (string.IsNullOrWhiteSpace(PhoneNumber))
            ValidationErrors.Add("Phone number is required");

        if (string.IsNullOrWhiteSpace(EmailAddress))
            ValidationErrors.Add("Email address is required");

        if (string.IsNullOrWhiteSpace(Password))
            ValidationErrors.Add("Password is required");

        if (Password != ConfirmPassword)
            ValidationErrors.Add("Passwords do not match");

        if (Password.Length < 8)
            ValidationErrors.Add("Password must be at least 8 characters long");

        // Validate matriculation number format and availability
        if (!IsMatriculationValid && !string.IsNullOrWhiteSpace(MatriculationNumber))
        {
            await ValidateMatriculationNumber();
            if (!IsMatriculationValid)
                ValidationErrors.Add(MatriculationValidationMessage);
        }

        // Validate email format and availability
        if (!IsEmailValid && !string.IsNullOrWhiteSpace(EmailAddress))
        {
            await ValidateEmail();
            if (!IsEmailValid)
                ValidationErrors.Add(EmailValidationMessage);
        }

        return ValidationErrors.Count == 0;
    }

    partial void OnSelectedFacultyChanged(string value)
    {
        SelectedDepartment = string.Empty;
        LoadDepartments();
        
        _ = Task.Run(async () => await _activityService.LogActivityAsync("FacultySelected", $"Faculty selected: {value}"));
    }

    partial void OnMatriculationNumberChanged(string value)
    {
        if (!string.IsNullOrWhiteSpace(value) && value.Length >= 8)
        {
            _ = Task.Run(async () => await ValidateMatriculationNumberCommand.ExecuteAsync(null));
        }
        else
        {
            IsMatriculationValid = false;
            MatriculationValidationMessage = string.Empty;
        }
    }

    partial void OnEmailAddressChanged(string value)
    {
        if (!string.IsNullOrWhiteSpace(value) && value.Contains("@"))
        {
            _ = Task.Run(async () => await ValidateEmailCommand.ExecuteAsync(null));
        }
        else
        {
            IsEmailValid = false;
            EmailValidationMessage = string.Empty;
        }
    }

    partial void OnProfilePhotoBase64Changed(string? value)
    {
        HasProfilePhoto = !string.IsNullOrEmpty(value);
    }
}