using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CampusSafeRide.Services;
using CampusSafeRide.Models;
using Microsoft.Extensions.Logging;

namespace CampusSafeRide.ViewModels;

public partial class StudentHomePageViewModel : ObservableObject
{
    private readonly IStudentService _studentService;
    private readonly IAuthenticationService _authService;
    private readonly IUserRoleService _userRoleService;
    private readonly IActivityService _activityService;
    private readonly ILogger<StudentHomePageViewModel> _logger;

    [ObservableProperty]
    private StudentProfile? studentProfile;

    [ObservableProperty]
    private string welcomeMessage = "Welcome, Student!";

    [ObservableProperty]
    private int totalRides = 0;

    [ObservableProperty]
    private IEnumerable<Ride> recentRides = new List<Ride>();

    [ObservableProperty]
    private bool isLoading = false;

    [ObservableProperty]
    private string errorMessage = string.Empty;

    [ObservableProperty]
    private bool hasRecentRides = false;

    public StudentHomePageViewModel(
        IStudentService studentService,
        IAuthenticationService authService,
        IUserRoleService userRoleService,
        IActivityService activityService,
        ILogger<StudentHomePageViewModel> logger)
    {
        _studentService = studentService;
        _authService = authService;
        _userRoleService = userRoleService;
        _activityService = activityService;
        _logger = logger;
    }

    [RelayCommand]
    private async Task LoadStudentData()
    {
        IsLoading = true;
        ErrorMessage = string.Empty;

        try
        {
            var userId = await _authService.GetCurrentUserIdAsync();
            if (string.IsNullOrEmpty(userId))
            {
                ErrorMessage = "User not authenticated";
                return;
            }

            // Load student profile
            StudentProfile = await _studentService.GetStudentProfileAsync(userId);
            if (StudentProfile == null)
            {
                ErrorMessage = "Student profile not found";
                return;
            }

            WelcomeMessage = $"Welcome, {StudentProfile.FullName.Split(' ')[0]}!";

            // Load ride statistics
            var studentWithRides = await _studentService.GetStudentWithRidesAsync(userId);
            if (studentWithRides != null)
            {
                TotalRides = (int)studentWithRides.TotalRides;
                RecentRides = studentWithRides.RecentRides;
                HasRecentRides = RecentRides.Any();
            }

            await _activityService.LogActivityAsync("StudentHomePageLoaded", 
                $"Student {StudentProfile.MatriculationNumber} accessed homepage", userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading student data");
            ErrorMessage = "An error occurred while loading your information";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task ScanQRCode()
    {
        try
        {
            await _activityService.LogActivityAsync("ScanQRCodeInitiated", "Student initiated QR code scan");
            await Shell.Current.GoToAsync("qrscanner");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error navigating to QR scanner");
            ErrorMessage = "Unable to open QR scanner";
        }
    }

    [RelayCommand]
    private async Task ViewRideHistory()
    {
        try
        {
            await _activityService.LogActivityAsync("ViewRideHistoryInitiated", "Student accessed ride history");
            await Shell.Current.GoToAsync("ridehistory");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error navigating to ride history");
            ErrorMessage = "Unable to open ride history";
        }
    }

    [RelayCommand]
    private async Task ReportIncident()
    {
        try
        {
            await _activityService.LogActivityAsync("ReportIncidentInitiated", "Student initiated incident report");
            await Shell.Current.GoToAsync("incidentreport");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error navigating to incident report");
            ErrorMessage = "Unable to open incident report";
        }
    }

    [RelayCommand]
    private async Task ViewProfile()
    {
        try
        {
            await _activityService.LogActivityAsync("ViewProfileInitiated", "Student accessed profile");
            await Shell.Current.GoToAsync("profile");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error navigating to profile");
            ErrorMessage = "Unable to open profile";
        }
    }

    [RelayCommand]
    private async Task ViewMyReports()
    {
        try
        {
            await _activityService.LogActivityAsync("ViewMyReportsInitiated", "Student accessed their reports");
            await Shell.Current.GoToAsync("myreports");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error navigating to my reports");
            ErrorMessage = "Unable to open your reports";
        }
    }

    [RelayCommand]
    private async Task RefreshData()
    {
        await LoadStudentData();
    }

    [RelayCommand]
    private async Task SignOut()
    {
        try
        {
            await _authService.SignOutAsync();
            await Shell.Current.GoToAsync("//login");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error signing out");
            ErrorMessage = "Error signing out";
        }
    }

    partial void OnStudentProfileChanged(StudentProfile? value)
    {
        if (value != null)
        {
            WelcomeMessage = $"Welcome, {value.FullName.Split(' ')[0]}!";
        }
    }
}