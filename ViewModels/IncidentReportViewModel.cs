using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CampusSafeRide.Models;
using CampusSafeRide.Services;
using Microsoft.Extensions.Logging;

namespace CampusSafeRide.ViewModels;

public partial class IncidentReportViewModel : ObservableObject
{
    private readonly IIncidentReportService _incidentReportService;
    private readonly IRideService _rideService;
    private readonly IActivityService _activityService;
    private readonly ILogger<IncidentReportViewModel> _logger;

    [ObservableProperty]
    private bool isLoading = false;

    [ObservableProperty]
    private string errorMessage = string.Empty;

    [ObservableProperty]
    private string successMessage = string.Empty;

    [ObservableProperty]
    private string currentStep = "Fill Report Details";

    [ObservableProperty]
    private double reportProgress = 0.0;

    [ObservableProperty]
    private string selectedRideId = string.Empty;

    [ObservableProperty]
    private Ride? selectedRide;

    [ObservableProperty]
    private IncidentType selectedIncidentType = IncidentType.Other;

    [ObservableProperty]
    private string customIncidentType = string.Empty;

    [ObservableProperty]
    private string description = string.Empty;

    [ObservableProperty]
    private DateTime? incidentDateTime;

    [ObservableProperty]
    private string location = string.Empty;

    [ObservableProperty]
    private bool isAnonymous = false;

    [ObservableProperty]
    private string contactInfo = string.Empty;

    [ObservableProperty]
    private bool showValidationErrors = false;

    [ObservableProperty]
    private int characterCount = 0;

    [ObservableProperty]
    private int maxCharacters = 1000;

    public ObservableCollection<Ride> AvailableRides { get; } = new();
    public ObservableCollection<IncidentTypeInfo> IncidentTypes { get; } = new();
    public ObservableCollection<string> PhotoPaths { get; } = new();
    public ObservableCollection<string> ValidationErrors { get; } = new();
    public ObservableCollection<IncidentReport> StudentReports { get; } = new();
    public ObservableCollection<ReportStatusUpdate> ReportUpdates { get; } = new();

    public IncidentReportViewModel(
        IIncidentReportService incidentReportService,
        IRideService rideService,
        IActivityService activityService,
        ILogger<IncidentReportViewModel> logger)
    {
        _incidentReportService = incidentReportService;
        _rideService = rideService;
        _activityService = activityService;
        _logger = logger;

        LoadInitialData();
    }

    [RelayCommand]
    private async Task SubmitReport()
    {
        CurrentStep = "Validating report...";
        ReportProgress = 0.1;

        if (!ValidateReport())
        {
            ShowValidationErrors = true;
            CurrentStep = "Please fix validation errors";
            ReportProgress = 0.0;
            return;
        }

        IsLoading = true;
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        ReportProgress = 0.2;
        CurrentStep = "Preparing report...";

        try
        {
            var currentUserId = await GetCurrentUserIdAsync();
            if (string.IsNullOrEmpty(currentUserId))
            {
                ErrorMessage = "User not authenticated. Please sign in again.";
                return;
            }

            CurrentStep = "Uploading photos...";
            ReportProgress = 0.4;

            // Convert photo paths to base64
            var photoBase64List = new List<string>();
            foreach (var photoPath in PhotoPaths)
            {
                var base64 = await ConvertImageToBase64Async(photoPath);
                if (!string.IsNullOrEmpty(base64))
                {
                    photoBase64List.Add(base64);
                }
            }

            CurrentStep = "Submitting report...";
            ReportProgress = 0.7;

            var request = new IncidentReportRequest
            {
                RideId = SelectedRideId,
                StudentId = currentUserId,
                IncidentType = SelectedIncidentType,
                CustomIncidentType = SelectedIncidentType == IncidentType.Other ? CustomIncidentType : null,
                Description = Description.Trim(),
                PhotoBase64List = photoBase64List,
                IncidentDateTime = IncidentDateTime,
                Location = Location?.Trim(),
                IsAnonymous = IsAnonymous,
                ContactInfo = IsAnonymous ? null : ContactInfo?.Trim()
            };

            var result = await _incidentReportService.SubmitIncidentReportAsync(request);
            
            if (!result.IsSuccess)
            {
                ValidationErrors.Clear();
                foreach (var error in result.Errors)
                {
                    ValidationErrors.Add(error);
                }
                ErrorMessage = "Failed to submit report. Please check the errors below.";
                ShowValidationErrors = true;
                CurrentStep = "Submission failed";
                ReportProgress = 0.0;
                return;
            }

            // Success
            SuccessMessage = result.ConfirmationMessage;
            CurrentStep = "Report submitted successfully";
            ReportProgress = 1.0;

            // Clear form
            ClearForm();

            // Refresh reports list
            await LoadStudentReports();

            _logger.LogInformation("Incident report submitted successfully: {ReportId}", result.ReportId);

            // Navigate back after showing success message
            await Task.Delay(2000);
            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error submitting incident report");
            ErrorMessage = "An unexpected error occurred. Please try again.";
            CurrentStep = "Error occurred";
            ReportProgress = 0.0;
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task SelectRide(Ride ride)
    {
        SelectedRide = ride;
        SelectedRideId = ride.Id;
        
        // Auto-fill some fields based on ride using helper property
        if (!IncidentDateTime.HasValue)
        {
            IncidentDateTime = ride.TimestampAsDateTime; // Use helper property instead of Timestamp
        }
        
        if (string.IsNullOrEmpty(Location) && !string.IsNullOrEmpty(ride.StartLocation))
        {
            Location = ride.StartLocation;
        }

        await _activityService.LogActivityAsync("IncidentReportRideSelected", $"Ride selected for incident report: {ride.Id}");
    }

    [RelayCommand]
    private async Task AddPhoto()
    {
        try
        {
            if (PhotoPaths.Count >= 5)
            {
                ErrorMessage = "Maximum 5 photos allowed per report.";
                return;
            }

            var result = await MediaPicker.PickPhotoAsync(new MediaPickerOptions
            {
                Title = "Select Evidence Photo"
            });

            if (result != null)
            {
                PhotoPaths.Add(result.FullPath);
                await _activityService.LogActivityAsync("IncidentReportPhotoAdded", "Photo added to incident report");
                _logger.LogInformation("Photo added to incident report");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error selecting photo");
            ErrorMessage = "Failed to select photo. Please try again.";
        }
    }

    [RelayCommand]
    private void RemovePhoto(string photoPath)
    {
        PhotoPaths.Remove(photoPath);
    }

    [RelayCommand]
    private async Task LoadStudentReports()
    {
        try
        {
            IsLoading = true;
            CurrentStep = "Loading your reports...";

            var currentUserId = await GetCurrentUserIdAsync();
            if (string.IsNullOrEmpty(currentUserId))
                return;

            var reports = await _incidentReportService.GetStudentReportsAsync(currentUserId);
            
            StudentReports.Clear();
            foreach (var report in reports)
            {
                StudentReports.Add(report);
            }

            _logger.LogInformation("Loaded {Count} student reports", reports.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading student reports");
            ErrorMessage = "Failed to load reports. Please try again.";
        }
        finally
        {
            IsLoading = false;
            CurrentStep = "Ready";
        }
    }

    [RelayCommand]
    private async Task LoadReportUpdates()
    {
        try
        {
            IsLoading = true;

            var currentUserId = await GetCurrentUserIdAsync();
            if (string.IsNullOrEmpty(currentUserId))
                return;

            var updates = await _incidentReportService.GetReportUpdatesAsync(currentUserId);
            
            ReportUpdates.Clear();
            foreach (var update in updates)
            {
                ReportUpdates.Add(update);
            }

            _logger.LogInformation("Loaded {Count} report updates", updates.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading report updates");
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task ViewReportStatus(IncidentReport report)
    {
        try
        {
            await _activityService.LogActivityAsync("ReportStatusViewed", $"Student viewed report status: {report.Id}");
            
            // Navigate to report details page
            await Shell.Current.GoToAsync($"//report-details?reportId={report.Id}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error viewing report status");
            ErrorMessage = "Failed to load report details.";
        }
    }

    private async Task LoadInitialData()
    {
        await LoadAvailableRides();
        await LoadIncidentTypes();
        await LoadStudentReports();
    }

    private async Task LoadAvailableRides()
    {
        try
        {
            var currentUserId = await GetCurrentUserIdAsync();
            if (string.IsNullOrEmpty(currentUserId))
                return;

            // Load recent rides for incident reporting
            var rides = await _rideService.GetRecentRidesAsync(currentUserId, 20);
            
            AvailableRides.Clear();
            foreach (var ride in rides)
            {
                AvailableRides.Add(ride);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading available rides");
        }
    }

    private async Task LoadIncidentTypes()
    {
        try
        {
            var types = await _incidentReportService.GetIncidentTypesAsync();
            
            IncidentTypes.Clear();
            foreach (var type in types)
            {
                IncidentTypes.Add(type);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading incident types");
        }
    }

    private bool ValidateReport()
    {
        ValidationErrors.Clear();

        if (string.IsNullOrWhiteSpace(SelectedRideId))
            ValidationErrors.Add("Please select the associated ride.");

        if (string.IsNullOrWhiteSpace(Description) || Description.Length < 10)
            ValidationErrors.Add("Please provide a detailed description (minimum 10 characters).");

        if (Description.Length > MaxCharacters)
            ValidationErrors.Add($"Description cannot exceed {MaxCharacters} characters.");

        if (SelectedIncidentType == IncidentType.Other && string.IsNullOrWhiteSpace(CustomIncidentType))
            ValidationErrors.Add("Please specify the incident type when selecting 'Other'.");

        if (IncidentDateTime.HasValue && IncidentDateTime.Value > DateTime.Now)
            ValidationErrors.Add("Incident date cannot be in the future.");

        if (!IsAnonymous && string.IsNullOrWhiteSpace(ContactInfo))
            ValidationErrors.Add("Contact information is required for non-anonymous reports.");

        return ValidationErrors.Count == 0;
    }

    private void ClearForm()
    {
        SelectedRideId = string.Empty;
        SelectedRide = null;
        SelectedIncidentType = IncidentType.Other;
        CustomIncidentType = string.Empty;
        Description = string.Empty;
        IncidentDateTime = null;
        Location = string.Empty;
        IsAnonymous = false;
        ContactInfo = string.Empty;
        PhotoPaths.Clear();
        ValidationErrors.Clear();
        ShowValidationErrors = false;
    }

    private async Task<string?> GetCurrentUserIdAsync()
    {
        try
        {
            // In real implementation, get from authentication service
            await Task.Delay(50);
            return "current-user-id"; // Placeholder
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting current user ID");
            return null;
        }
    }

    private async Task<string?> ConvertImageToBase64Async(string imagePath)
    {
        try
        {
            var bytes = await File.ReadAllBytesAsync(imagePath);
            return Convert.ToBase64String(bytes);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error converting image to base64: {ImagePath}", imagePath);
            return null;
        }
    }

    partial void OnDescriptionChanged(string value)
    {
        CharacterCount = value?.Length ?? 0;
    }

    partial void OnSelectedIncidentTypeChanged(IncidentType value)
    {
        if (value != IncidentType.Other)
        {
            CustomIncidentType = string.Empty;
        }
    }

    partial void OnIsAnonymousChanged(bool value)
    {
        if (value)
        {
            ContactInfo = string.Empty;
        }
    }
}