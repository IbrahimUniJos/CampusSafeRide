using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CampusSafeRide.Models;
using CampusSafeRide.Services;
using Microsoft.Extensions.Logging;

namespace CampusSafeRide.ViewModels;

public partial class RideViewModel : ObservableObject
{
    private readonly IRideService _rideService;
    private readonly IActivityService _activityService;
    private readonly IStudentAuthService _studentAuthService;
    private readonly ILogger<RideViewModel> _logger;

    [ObservableProperty]
    private bool isLoading = false;

    [ObservableProperty]
    private bool isQrScannerVisible = false;

    [ObservableProperty]
    private string errorMessage = string.Empty;

    [ObservableProperty]
    private string successMessage = string.Empty;

    [ObservableProperty]
    private string currentStep = "Ready to scan";

    [ObservableProperty]
    private double scanProgress = 0.0;

    [ObservableProperty]
    private Ride? lastRide;

    [ObservableProperty]
    private RideStatistics? rideStats;

    [ObservableProperty]
    private string startLocation = string.Empty;

    [ObservableProperty]
    private string endLocation = string.Empty;

    [ObservableProperty]
    private string rideNotes = string.Empty;

    [ObservableProperty]
    private string manualQrCode = string.Empty; // For manual QR code input

    public ObservableCollection<Ride> RecentRides { get; } = new();
    public ObservableCollection<Ride> RideHistory { get; } = new();

    public RideViewModel(
        IRideService rideService,
        IActivityService activityService,
        IStudentAuthService studentAuthService,
        ILogger<RideViewModel> logger)
    {
        _rideService = rideService;
        _activityService = activityService;
        _studentAuthService = studentAuthService;
        _logger = logger;

        LoadInitialData();
    }

    [RelayCommand]
    private async Task StartQrScan()
    {
        try
        {
            CurrentStep = "Preparing camera...";
            ScanProgress = 0.1;
            IsLoading = true;
            ErrorMessage = string.Empty;

            // Check camera permissions
            var hasPermission = await CheckCameraPermissionAsync();
            if (!hasPermission)
            {
                ErrorMessage = "Camera permission is required to scan QR codes. Please enable camera access in settings.";
                IsLoading = false;
                return;
            }

            CurrentStep = "Ready to scan QR code";
            ScanProgress = 0.5;
            IsQrScannerVisible = true;

            await _activityService.LogActivityAsync("QRScanStarted", "Student started QR code scanning");

            _logger.LogInformation("QR scanner activated");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error starting QR scan");
            ErrorMessage = "Failed to start QR scanner. Please try again.";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task ProcessManualQrCode()
    {
        if (string.IsNullOrWhiteSpace(ManualQrCode))
        {
            ErrorMessage = "Please enter the QR code data.";
            return;
        }

        await ProcessQrCodeData(ManualQrCode);
    }

    [RelayCommand]
    private async Task ProcessQrCodeData(string qrCodeData)
    {
        try
        {
            IsLoading = true;
            CurrentStep = "Processing QR code...";
            ScanProgress = 0.7;

            _logger.LogInformation("QR code detected: {QRCode}", qrCodeData);

            // Validate QR code
            var scanResult = await _rideService.ScanDriverQRCodeAsync(qrCodeData);
            if (!scanResult.IsSuccess)
            {
                ErrorMessage = scanResult.ErrorMessage;
                CurrentStep = "QR scan failed";
                ScanProgress = 0.0;
                return;
            }

            CurrentStep = "Logging ride...";
            ScanProgress = 0.9;

            // Get current user ID (in real implementation, get from auth service)
            var currentUserId = await GetCurrentUserIdAsync();
            if (string.IsNullOrEmpty(currentUserId))
            {
                ErrorMessage = "User not authenticated. Please sign in again.";
                return;
            }

            // Get location if available
            var location = await GetCurrentLocationAsync();

            // Log the ride
            var rideRequest = new RideLogRequest
            {
                StudentId = currentUserId,
                DriverId = scanResult.DriverId!,
                VehicleId = scanResult.VehicleId!,
                QrCodeData = qrCodeData,
                StartLocation = StartLocation,
                EndLocation = EndLocation,
                Latitude = location?.Latitude,
                Longitude = location?.Longitude,
                Notes = RideNotes
            };

            var rideResult = await _rideService.LogRideAsync(rideRequest);
            if (!rideResult.IsSuccess)
            {
                ErrorMessage = string.Join(", ", rideResult.Errors);
                CurrentStep = "Ride logging failed";
                ScanProgress = 0.0;
                return;
            }

            // Success
            SuccessMessage = rideResult.ConfirmationMessage;
            LastRide = rideResult.Ride;
            CurrentStep = "Ride logged successfully";
            ScanProgress = 1.0;

            // Clear input fields
            StartLocation = string.Empty;
            EndLocation = string.Empty;
            RideNotes = string.Empty;
            ManualQrCode = string.Empty;

            // Refresh recent rides
            await LoadRecentRides();
            await LoadRideStatistics();

            _logger.LogInformation("Ride logged successfully: {RideId}", rideResult.RideId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing QR code");
            ErrorMessage = "Error processing QR code. Please try again.";
            CurrentStep = "QR processing failed";
        }
        finally
        {
            IsLoading = false;
            IsQrScannerVisible = false;
        }
    }

    [RelayCommand]
    private void CancelQrScan()
    {
        IsQrScannerVisible = false;
        CurrentStep = "Ready to scan";
        ScanProgress = 0.0;
        ErrorMessage = string.Empty;
    }

    [RelayCommand]
    private async Task LoadRideHistory()
    {
        try
        {
            IsLoading = true;
            CurrentStep = "Loading ride history...";

            var currentUserId = await GetCurrentUserIdAsync();
            if (string.IsNullOrEmpty(currentUserId))
                return;

            var rides = await _rideService.GetStudentRideHistoryAsync(currentUserId);
            
            RideHistory.Clear();
            foreach (var ride in rides)
            {
                RideHistory.Add(ride);
            }

            _logger.LogInformation("Loaded {Count} rides in history", rides.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading ride history");
            ErrorMessage = "Failed to load ride history. Please try again.";
        }
        finally
        {
            IsLoading = false;
            CurrentStep = "Ready to scan";
        }
    }

    [RelayCommand]
    private async Task RefreshData()
    {
        await LoadRecentRides();
        await LoadRideStatistics();
        SuccessMessage = "Data refreshed successfully";
    }

    [RelayCommand]
    private async Task ViewRideDetails(Ride ride)
    {
        if (ride == null) return;

        try
        {
            await _activityService.LogActivityAsync("RideDetailsViewed", $"Student viewed ride details: {ride.Id}");
            
            // Navigate to ride details page
            await Shell.Current.GoToAsync($"//ride-details?rideId={ride.Id}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error viewing ride details");
            ErrorMessage = "Failed to load ride details.";
        }
    }

    private async Task LoadInitialData()
    {
        await LoadRecentRides();
        await LoadRideStatistics();
    }

    private async Task LoadRecentRides()
    {
        try
        {
            var currentUserId = await GetCurrentUserIdAsync();
            if (string.IsNullOrEmpty(currentUserId))
                return;

            var rides = await _rideService.GetRecentRidesAsync(currentUserId);
            
            RecentRides.Clear();
            foreach (var ride in rides)
            {
                RecentRides.Add(ride);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading recent rides");
        }
    }

    private async Task LoadRideStatistics()
    {
        try
        {
            var currentUserId = await GetCurrentUserIdAsync();
            if (string.IsNullOrEmpty(currentUserId))
                return;

            RideStats = await _rideService.GetRideStatisticsAsync(currentUserId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading ride statistics");
        }
    }

    private async Task<bool> CheckCameraPermissionAsync()
    {
        try
        {
            var status = await Permissions.CheckStatusAsync<Permissions.Camera>();
            if (status != PermissionStatus.Granted)
            {
                status = await Permissions.RequestAsync<Permissions.Camera>();
            }
            return status == PermissionStatus.Granted;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking camera permission");
            return false;
        }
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

    private async Task<Location?> GetCurrentLocationAsync()
    {
        try
        {
            var location = await Geolocation.GetLastKnownLocationAsync();
            if (location == null)
            {
                var request = new GeolocationRequest
                {
                    DesiredAccuracy = GeolocationAccuracy.Medium,
                    Timeout = TimeSpan.FromSeconds(10)
                };
                location = await Geolocation.GetLocationAsync(request);
            }
            return location;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting location");
            return null;
        }
    }
}