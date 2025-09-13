using Google.Cloud.Firestore;
using CampusSafeRide.Models.Base;
using CampusSafeRide.Converters;

namespace CampusSafeRide.Models;

/// <summary>
/// Ride entity model based on REQ-STU-005 to REQ-STU-007
/// </summary>
[FirestoreData]
public class Ride : BaseFirestoreEntity
{
    /// <summary>
    /// Student who took the ride
    /// </summary>
    [FirestoreProperty("studentId")]
    public string StudentId { get; set; } = string.Empty;
    
    /// <summary>
    /// Student's matriculation number for easy identification
    /// </summary>
    [FirestoreProperty("studentMatriculationNumber")]
    public string StudentMatriculationNumber { get; set; } = string.Empty;
    
    /// <summary>
    /// Driver who provided the ride
    /// </summary>
    [FirestoreProperty("driverId")]
    public string DriverId { get; set; } = string.Empty;
    
    /// <summary>
    /// Driver's name for display
    /// </summary>
    [FirestoreProperty("driverName")]
    public string DriverName { get; set; } = string.Empty;
    
    /// <summary>
    /// Vehicle identification/plate number
    /// </summary>
    [FirestoreProperty("vehicleId")]
    public string VehicleId { get; set; } = string.Empty;
    
    /// <summary>
    /// Date and time when ride was logged
    /// </summary>
    [FirestoreProperty("timestamp")]
    public Timestamp Timestamp { get; set; } = Google.Cloud.Firestore.Timestamp.GetCurrentTimestamp();
    
    /// <summary>
    /// Route information (if available)
    /// </summary>
    [FirestoreProperty("routeInformation")]
    public string? RouteInformation { get; set; }
    
    /// <summary>
    /// Starting location (optional)
    /// </summary>
    [FirestoreProperty("startLocation")]
    public string? StartLocation { get; set; }
    
    /// <summary>
    /// Destination location (optional)
    /// </summary>
    [FirestoreProperty("endLocation")]
    public string? EndLocation { get; set; }
    
    /// <summary>
    /// QR code that was scanned
    /// </summary>
    [FirestoreProperty("qrCodeData")]
    public string? QrCodeData { get; set; }
    
    /// <summary>
    /// Device location when ride was logged (if available)
    /// </summary>
    [FirestoreProperty("latitude")]
    public double? Latitude { get; set; }
    
    [FirestoreProperty("longitude")]
    public double? Longitude { get; set; }
    
    /// <summary>
    /// Status of the ride
    /// </summary>
    [FirestoreProperty("status", ConverterType = typeof(RideStatusConverter))]
    public RideStatus Status { get; set; } = RideStatus.Completed;
    
    /// <summary>
    /// Any additional notes about the ride
    /// </summary>
    [FirestoreProperty("notes")]
    public string? Notes { get; set; }

    // Helper properties for easier DateTime handling in ViewModels
    /// <summary>
    /// Helper property to get/set Timestamp as DateTime
    /// </summary>
    public DateTime TimestampAsDateTime
    {
        get => Timestamp.ToDateTime();
        set => Timestamp = Google.Cloud.Firestore.Timestamp.FromDateTime(value.ToUniversalTime());
    }
}

/// <summary>
/// Ride status enumeration
/// </summary>
public enum RideStatus
{
    Active,
    Completed,
    Cancelled,
    Disputed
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
    public string ErrorMessage { get; set; } = string.Empty;
    public DateTime ScanTimestamp { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Ride logging request model
/// </summary>
public class RideLogRequest
{
    public string StudentId { get; set; } = string.Empty;
    public string DriverId { get; set; } = string.Empty;
    public string VehicleId { get; set; } = string.Empty;
    public string QrCodeData { get; set; } = string.Empty;
    public string? StartLocation { get; set; }
    public string? EndLocation { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string? Notes { get; set; }
}

/// <summary>
/// Ride logging result
/// </summary>
public class RideLogResult
{
    public bool IsSuccess { get; set; }
    public string? RideId { get; set; }
    public Ride? Ride { get; set; }
    public List<string> Errors { get; set; } = new();
    public string ConfirmationMessage { get; set; } = string.Empty;
}