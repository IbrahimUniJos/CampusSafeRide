using ZXing.Net.Maui;
using ZXing;

namespace CampusSafeRide.Services.Interfaces;

/// <summary>
/// Interface for QR code operations including generation and scanning
/// </summary>
public interface IQRCodeService
{
    /// <summary>
    /// Generate QR code data for a driver's ride session
    /// </summary>
    Task<QRCodeGenerationResult> GenerateDriverQRCodeAsync(string driverId, string vehicleId);

    /// <summary>
    /// Parse scanned QR code data and extract ride information
    /// </summary>
    Task<QRCodeScanResult> ParseQRCodeDataAsync(string qrCodeData);

    /// <summary>
    /// Validate QR code data format and integrity
    /// </summary>
    Task<bool> ValidateQRCodeAsync(string qrCodeData);

    /// <summary>
    /// Create QR code data string from driver information
    /// </summary>
    string CreateQRCodeData(string driverId, string vehicleId, DateTime timestamp);

    /// <summary>
    /// Generate QR code image as byte array
    /// </summary>
    Task<byte[]?> GenerateQRCodeImageAsync(string data, int width = 300, int height = 300);
}

/// <summary>
/// Result model for QR code generation
/// </summary>
public class QRCodeGenerationResult
{
    public bool IsSuccess { get; set; }
    public string? QRCodeData { get; set; }
    public byte[]? QRCodeImage { get; set; }
    public DateTime ExpiryTime { get; set; }
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// QR Code scan result for ride logging
/// </summary>
public class QRCodeScanResult
{
    public bool IsSuccess { get; set; }
    public string? DriverId { get; set; }
    public string? VehicleId { get; set; }
    public string? DriverName { get; set; }
    public DateTime Timestamp { get; set; }
    public bool IsExpired { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;
    public DateTime ScanTimestamp { get; set; } = DateTime.UtcNow;
}