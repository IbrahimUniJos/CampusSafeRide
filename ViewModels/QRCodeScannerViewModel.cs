using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CampusSafeRide.Services.Interfaces;
using CampusSafeRide.Services;
using CampusSafeRide.Models;
using Microsoft.Extensions.Logging;
using ZXing.Net.Maui;
using ZXing.Net.Maui.Controls;

namespace CampusSafeRide.ViewModels;

/// <summary>
/// ViewModel for QR code scanning functionality - REQ-STU-005, REQ-STU-006
/// </summary>
public partial class QRCodeScannerViewModel : ObservableObject
{
    private readonly IQRCodeService _qrCodeService;
    private readonly IRideFirestoreService _rideService;
    private readonly IStudentFirestoreService _studentService;
    private readonly IAuthenticationService _authService;
    private readonly ILogger<QRCodeScannerViewModel> _logger;

    [ObservableProperty]
    private bool isScanning = true;

    [ObservableProperty]
    private bool isLoading = false;

    [ObservableProperty]
    private string statusMessage = "Point your camera at the driver's QR code";

    [ObservableProperty]
    private bool isSuccess = false;

    [ObservableProperty]
    private string driverName = string.Empty;

    [ObservableProperty]
    private string vehicleId = string.Empty;

    [ObservableProperty]
    private string errorMessage = string.Empty;

    [ObservableProperty]
    private bool showResults = false;

    [ObservableProperty]
    private CameraBarcodeReaderView? cameraView;

    public ObservableCollection<string> ScanHistory { get; } = new();

    public QRCodeScannerViewModel(
        IQRCodeService qrCodeService,
        IRideFirestoreService rideService,
        IStudentFirestoreService studentService,
        IAuthenticationService authService,
        ILogger<QRCodeScannerViewModel> logger)
    {
        _qrCodeService = qrCodeService;
        _rideService = rideService;
        _studentService = studentService;
        _authService = authService;
        _logger = logger;
    }

    /// <summary>
    /// Public method to handle barcode detection from the page
    /// </summary>
    public async Task ProcessBarcodeDetectionAsync(BarcodeDetectionEventArgs args)
    {
        if (IsLoading || !IsScanning)
            return;

        var barcode = args.Results?.FirstOrDefault();
        if (barcode == null)
            return;

        // Stop scanning to prevent multiple scans
        IsScanning = false;
        IsLoading = true;
        StatusMessage = "Processing QR code...";

        try
        {
            await ProcessQRCodeAsync(barcode.Value);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing detected barcode");
            ErrorMessage = "An error occurred while processing the QR code";
            ShowResults = true;
        }
        finally
        {
            IsLoading = false;
        }
    }

    /// <summary>
    /// Handle barcode detection from camera - RelayCommand version
    /// </summary>
    [RelayCommand]
    private async Task OnBarcodeDetected(BarcodeDetectionEventArgs args)
    {
        await ProcessBarcodeDetectionAsync(args);
    }

    /// <summary>
    /// Process scanned QR code and log ride
    /// </summary>
    private async Task ProcessQRCodeAsync(string qrCodeData)
    {
        try
        {
            _logger.LogInformation("Processing QR code scan");

            // Parse QR code data
            var scanResult = await _qrCodeService.ParseQRCodeDataAsync(qrCodeData);
            
            if (!scanResult.IsSuccess)
            {
                ErrorMessage = scanResult.ErrorMessage;
                ShowResults = true;
                ResetScannerAfterDelay();
                return;
            }

            if (scanResult.IsExpired)
            {
                ErrorMessage = "QR code has expired. Please ask the driver to generate a new one.";
                ShowResults = true;
                ResetScannerAfterDelay();
                return;
            }

            // Get current student
            var currentUserId = await _authService.GetCurrentUserIdAsync();
            if (string.IsNullOrEmpty(currentUserId))
            {
                ErrorMessage = "Please sign in to log rides";
                ShowResults = true;
                ResetScannerAfterDelay();
                return;
            }

            var student = await _studentService.GetByIdAsync(currentUserId);
            if (student == null)
            {
                ErrorMessage = "Student profile not found";
                ShowResults = true;
                ResetScannerAfterDelay();
                return;
            }

            // Create and log the ride
            var ride = new Ride
            {
                StudentId = currentUserId,
                StudentMatriculationNumber = student.MatriculationNumber,
                DriverId = scanResult.DriverId!,
                DriverName = scanResult.DriverName!,
                VehicleId = scanResult.VehicleId!,
                QrCodeData = qrCodeData,
                Status = RideStatus.Completed
            };

            var rideId = await _rideService.AddAsync(ride);
            
            if (string.IsNullOrEmpty(rideId))
            {
                ErrorMessage = "Failed to log ride. Please try again.";
                ShowResults = true;
                ResetScannerAfterDelay();
                return;
            }

            // Success
            IsSuccess = true;
            DriverName = scanResult.DriverName!;
            VehicleId = scanResult.VehicleId!;
            StatusMessage = "Ride logged successfully!";
            ShowResults = true;
            
            // Add to scan history
            ScanHistory.Insert(0, $"{DateTime.Now:HH:mm} - {DriverName} ({VehicleId})");
            
            _logger.LogInformation("Ride logged successfully: {RideId} for Student: {StudentId}, Driver: {DriverId}", 
                rideId, currentUserId, scanResult.DriverId);

            // Navigate back after showing success
            await Task.Delay(3000);
            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing QR code");
            ErrorMessage = "An unexpected error occurred. Please try again.";
            ShowResults = true;
            ResetScannerAfterDelay();
        }
    }

    /// <summary>
    /// Reset scanner state after showing results
    /// </summary>
    private async void ResetScannerAfterDelay()
    {
        await Task.Delay(3000);
        ResetScanner();
    }

    /// <summary>
    /// Reset scanner to scan again
    /// </summary>
    [RelayCommand]
    private void ResetScanner()
    {
        IsScanning = true;
        IsLoading = false;
        IsSuccess = false;
        ShowResults = false;
        ErrorMessage = string.Empty;
        DriverName = string.Empty;
        VehicleId = string.Empty;
        StatusMessage = "Point your camera at the driver's QR code";
    }

    /// <summary>
    /// Cancel scanning and go back
    /// </summary>
    [RelayCommand]
    private async Task CancelScanning()
    {
        await Shell.Current.GoToAsync("..");
    }

    /// <summary>
    /// Toggle flashlight if supported
    /// </summary>
    [RelayCommand]
    private void ToggleFlashlight()
    {
        if (CameraView != null)
        {
            CameraView.IsTorchOn = !CameraView.IsTorchOn;
        }
    }
}