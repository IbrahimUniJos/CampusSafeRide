using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CampusSafeRide.Services;
using CampusSafeRide.Models;
using Microsoft.Extensions.Logging;

namespace CampusSafeRide.ViewModels;

public partial class DriverHomePageViewModel : ObservableObject
{
    private readonly IDriverService _driverService;
    private readonly IAuthenticationService _authService;
    private readonly IUserRoleService _userRoleService;
    private readonly IActivityService _activityService;
    private readonly ILogger<DriverHomePageViewModel> _logger;

    [ObservableProperty]
    private DriverProfile? driverProfile;

    [ObservableProperty]
    private string welcomeMessage = "Welcome, Driver!";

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

    [ObservableProperty]
    private bool isDriverActive = false;

    [ObservableProperty]
    private string accountStatusMessage = string.Empty;

    [ObservableProperty]
    private int pendingReports = 0;

    public DriverHomePageViewModel(
        IDriverService driverService,
        IAuthenticationService authService,
        IUserRoleService userRoleService,
        IActivityService activityService,
        ILogger<DriverHomePageViewModel> logger)
    {
        _driverService = driverService;
        _authService = authService;
        _userRoleService = userRoleService;
        _activityService = activityService;
        _logger = logger;
    }

    [RelayCommand]
    private async Task LoadDriverData()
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

            // Load driver profile
            DriverProfile = await _driverService.GetDriverProfileAsync(userId);
            if (DriverProfile == null)
            {
                ErrorMessage = "Driver profile not found";
                return;
            }

            WelcomeMessage = $"Welcome, {DriverProfile.FullName.Split(' ')[0]}!";
            IsDriverActive = DriverProfile.Status == DriverAccountStatus.Active;
            
            // Set account status message
            AccountStatusMessage = DriverProfile.Status switch
            {
                DriverAccountStatus.Pending => "Your account is pending approval by administration.",
                DriverAccountStatus.Active => "Your account is active and ready for use.",
                DriverAccountStatus.Suspended => "Your account has been suspended. Contact administration.",
                _ => "Account status unknown."
            };

            // Load ride statistics only if driver is active
            if (IsDriverActive)
            {
                var driverWithRides = await _driverService.GetDriverWithRidesAsync(DriverProfile.DriverId);
                if (driverWithRides != null)
                {
                    TotalRides = (int)driverWithRides.TotalRides;
                    RecentRides = driverWithRides.RecentRides;
                    HasRecentRides = RecentRides.Any();
                }

                // Load pending reports count
                var reports = await _driverService.GetDriverReportsAsync(DriverProfile.DriverId);
                PendingReports = reports.Count(r => r.Status == IncidentReportStatus.Pending);
            }

            await _activityService.LogActivityAsync("DriverHomePageLoaded", 
                $"Driver {DriverProfile.DriverId} accessed homepage", userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading driver data");
            ErrorMessage = "An error occurred while loading your information";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanPerformDriverActions))]
    private async Task GenerateQRCode()
    {
        try
        {
            if (DriverProfile == null) return;

            await _activityService.LogActivityAsync("GenerateQRCodeInitiated", 
                $"Driver {DriverProfile.DriverId} initiated QR code generation");
            await Shell.Current.GoToAsync("qrgenerator");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error navigating to QR generator");
            ErrorMessage = "Unable to open QR code generator";
        }
    }

    [RelayCommand(CanExecute = nameof(CanPerformDriverActions))]
    private async Task ViewRideHistory()
    {
        try
        {
            await _activityService.LogActivityAsync("ViewRideHistoryInitiated", "Driver accessed ride history");
            await Shell.Current.GoToAsync("driverridehistory");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error navigating to ride history");
            ErrorMessage = "Unable to open ride history";
        }
    }

    [RelayCommand(CanExecute = nameof(CanPerformDriverActions))]
    private async Task ViewReportsAndFeedback()
    {
        try
        {
            await _activityService.LogActivityAsync("ViewReportsInitiated", "Driver accessed reports and feedback");
            await Shell.Current.GoToAsync("driverreports");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error navigating to reports");
            ErrorMessage = "Unable to open reports and feedback";
        }
    }

    [RelayCommand]
    private async Task ViewProfile()
    {
        try
        {
            await _activityService.LogActivityAsync("ViewProfileInitiated", "Driver accessed profile");
            await Shell.Current.GoToAsync("driverprofile");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error navigating to profile");
            ErrorMessage = "Unable to open profile";
        }
    }

    [RelayCommand]
    private async Task ContactSupport()
    {
        try
        {
            await Shell.Current.DisplayAlert("Contact Support", 
                "For account status inquiries, please contact:\n\n" +
                "University Transport Unit\n" +
                "Phone: +234 XXX XXX XXXX\n" +
                "Email: transport@unijos.edu.ng", "OK");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error showing contact support");
        }
    }

    [RelayCommand]
    private async Task RefreshData()
    {
        await LoadDriverData();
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

    private bool CanPerformDriverActions()
    {
        return IsDriverActive && !IsLoading;
    }

    partial void OnDriverProfileChanged(DriverProfile? value)
    {
        if (value != null)
        {
            WelcomeMessage = $"Welcome, {value.FullName.Split(' ')[0]}!";
            IsDriverActive = value.Status == DriverAccountStatus.Active;
            
            // Notify command can execute changed
            GenerateQRCodeCommand.NotifyCanExecuteChanged();
            ViewRideHistoryCommand.NotifyCanExecuteChanged();
            ViewReportsAndFeedbackCommand.NotifyCanExecuteChanged();
        }
    }

    partial void OnIsLoadingChanged(bool value)
    {
        GenerateQRCodeCommand.NotifyCanExecuteChanged();
        ViewRideHistoryCommand.NotifyCanExecuteChanged();
        ViewReportsAndFeedbackCommand.NotifyCanExecuteChanged();
    }

    partial void OnIsDriverActiveChanged(bool value)
    {
        GenerateQRCodeCommand.NotifyCanExecuteChanged();
        ViewRideHistoryCommand.NotifyCanExecuteChanged();
        ViewReportsAndFeedbackCommand.NotifyCanExecuteChanged();
    }
}