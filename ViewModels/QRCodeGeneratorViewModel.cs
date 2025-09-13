using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CampusSafeRide.Services.Interfaces;
using CampusSafeRide.Services;
using CampusSafeRide.Models;
using Microsoft.Extensions.Logging;

namespace CampusSafeRide.ViewModels;

/// <summary>
/// ViewModel for QR code generation functionality for drivers - REQ-DRV-005, REQ-DRV-006
/// </summary>
public partial class QRCodeGeneratorViewModel : ObservableObject
{
    private readonly IQRCodeService _qrCodeService;
    private readonly IDriverFirestoreService _driverService;
    private readonly IAuthenticationService _authService;
    private readonly ILogger<QRCodeGeneratorViewModel> _logger;

    [ObservableProperty]
    private bool isLoading = false;

    [ObservableProperty]
    private bool hasQRCode = false;

    [ObservableProperty]
    private byte[]? qrCodeImage;

    [ObservableProperty]
    private string driverName = string.Empty;

    [ObservableProperty]
    private string vehicleId = string.Empty;

    [ObservableProperty]
    private string driverId = string.Empty;

    [ObservableProperty]
    private DateTime expiryTime;

    [ObservableProperty]
    private string timeRemaining = string.Empty;

    [ObservableProperty]
    private string errorMessage = string.Empty;

    [ObservableProperty]
    private bool isActive = false;

    [ObservableProperty]
    private string statusMessage = "Tap 'Generate QR Code' to create a code for passengers";

    private Timer? _expiryTimer;
    private string? _currentQRCodeData;

    public ObservableCollection<string> GenerationHistory { get; } = new();

    public QRCodeGeneratorViewModel(
        IQRCodeService qrCodeService,
        IDriverFirestoreService driverService,
        IAuthenticationService authService,
        ILogger<QRCodeGeneratorViewModel> logger)
    {
        _qrCodeService = qrCodeService;
        _driverService = driverService;
        _authService = authService;
        _logger = logger;
    }

    /// <summary>
    /// Generate new QR code for the current driver - REQ-DRV-005
    /// </summary>
    [RelayCommand]
    private async Task GenerateQRCode()
    {
        IsLoading = true;
        ErrorMessage = string.Empty;
        StatusMessage = "Generating QR code...";

        try
        {
            // Get current driver
            var currentUserId = await _authService.GetCurrentUserIdAsync();
            if (string.IsNullOrEmpty(currentUserId))
            {
                ErrorMessage = "Please sign in to generate QR codes";
                return;
            }

            var driver = await _driverService.GetByIdAsync(currentUserId);
            if (driver == null)
            {
                ErrorMessage = "Driver profile not found";
                return;
            }

            if (driver.Status != DriverAccountStatus.Active)
            {
                ErrorMessage = "Your driver account is not active. Please contact administration.";
                return;
            }

            // Generate QR code
            var result = await _qrCodeService.GenerateDriverQRCodeAsync(driver.DriverId, driver.AssignedKekeId);
            
            if (!result.IsSuccess)
            {
                ErrorMessage = result.ErrorMessage ?? "Failed to generate QR code";
                return;
            }

            // Update properties
            QrCodeImage = result.QRCodeImage;
            DriverName = driver.FullName;
            VehicleId = driver.AssignedKekeId;
            DriverId = driver.DriverId;
            ExpiryTime = result.ExpiryTime;
            HasQRCode = true;
            IsActive = true;
            _currentQRCodeData = result.QRCodeData;

            // Add to history
            GenerationHistory.Insert(0, $"{DateTime.Now:HH:mm} - QR Code Generated");

            // Start expiry timer
            StartExpiryTimer();

            StatusMessage = "QR Code active - passengers can scan to log rides";
            
            _logger.LogInformation("QR code generated successfully for driver: {DriverId}", driver.DriverId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating QR code");
            ErrorMessage = "An unexpected error occurred while generating QR code";
        }
        finally
        {
            IsLoading = false;
        }
    }

    /// <summary>
    /// Regenerate QR code (useful when current one is about to expire)
    /// </summary>
    [RelayCommand]
    private async Task RegenerateQRCode()
    {
        await GenerateQRCode();
    }

    /// <summary>
    /// Deactivate current QR code
    /// </summary>
    [RelayCommand]
    private void DeactivateQRCode()
    {
        HasQRCode = false;
        IsActive = false;
        QrCodeImage = null;
        _currentQRCodeData = null;
        StopExpiryTimer();
        
        StatusMessage = "QR Code deactivated";
        GenerationHistory.Insert(0, $"{DateTime.Now:HH:mm} - QR Code Deactivated");
        
        _logger.LogInformation("QR code deactivated by driver: {DriverId}", DriverId);
    }

    /// <summary>
    /// Share QR code image
    /// </summary>
    [RelayCommand]
    private async Task ShareQRCode()
    {
        try
        {
            if (QrCodeImage == null || string.IsNullOrEmpty(_currentQRCodeData))
            {
                ErrorMessage = "No QR code to share";
                return;
            }

            // In a real implementation, you would save the image and share it
            // For now, we'll show a placeholder message
            await Application.Current!.MainPage!.DisplayAlert(
                "Share QR Code", 
                "QR Code sharing functionality would be implemented here", 
                "OK");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sharing QR code");
            ErrorMessage = "Failed to share QR code";
        }
    }

    /// <summary>
    /// Start timer to track QR code expiry
    /// </summary>
    private void StartExpiryTimer()
    {
        StopExpiryTimer();
        
        _expiryTimer = new Timer(UpdateTimeRemaining, null, TimeSpan.Zero, TimeSpan.FromSeconds(1));
    }

    /// <summary>
    /// Stop expiry timer
    /// </summary>
    private void StopExpiryTimer()
    {
        _expiryTimer?.Dispose();
        _expiryTimer = null;
    }

    /// <summary>
    /// Update time remaining display
    /// </summary>
    private void UpdateTimeRemaining(object? state)
    {
        if (!HasQRCode)
            return;

        var timeLeft = ExpiryTime - DateTime.UtcNow;
        
        if (timeLeft <= TimeSpan.Zero)
        {
            // QR code has expired
            MainThread.BeginInvokeOnMainThread(() =>
            {
                IsActive = false;
                TimeRemaining = "EXPIRED";
                StatusMessage = "QR Code has expired - generate a new one";
                GenerationHistory.Insert(0, $"{DateTime.Now:HH:mm} - QR Code Expired");
                StopExpiryTimer();
            });
        }
        else
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                TimeRemaining = $"{timeLeft.Minutes:D2}:{timeLeft.Seconds:D2}";
                
                // Warning when less than 5 minutes remaining
                if (timeLeft.TotalMinutes <= 5)
                {
                    StatusMessage = "QR Code expires soon - consider regenerating";
                }
            });
        }
    }

    /// <summary>
    /// Clean up timer when view model is disposed
    /// </summary>
    public void Dispose()
    {
        StopExpiryTimer();
    }
}