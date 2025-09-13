using Google.Cloud.Firestore;
using CampusSafeRide.Models.Base;
using CampusSafeRide.Converters;

namespace CampusSafeRide.Models;

/// <summary>
/// Driver profile model based on REQ-DRV-001 requirements
/// </summary>
[FirestoreData]
public class DriverProfile : BaseFirestoreEntity
{
    [FirestoreProperty("userId")]
    public string? UserId { get; set; }
    
    /// <summary>
    /// Driver's complete legal name - Required
    /// </summary>
    [FirestoreProperty("fullName")]
    public string FullName { get; set; } = string.Empty;
    
    /// <summary>
    /// Unique ID issued by University Transport Unit - Required, Immutable
    /// </summary>
    [FirestoreProperty("driverId")]
    public string DriverId { get; set; } = string.Empty;
    
    /// <summary>
    /// Active mobile contact number - Required
    /// </summary>
    [FirestoreProperty("phoneNumber")]
    public string PhoneNumber { get; set; } = string.Empty;
    
    /// <summary>
    /// Government-issued identification - Required
    /// </summary>
    [FirestoreProperty("nationalIdOrLicense")]
    public string NationalIdOrLicense { get; set; } = string.Empty;
    
    /// <summary>
    /// Vehicle identification number - Required
    /// </summary>
    [FirestoreProperty("assignedKekeId")]
    public string AssignedKekeId { get; set; } = string.Empty;
    
    /// <summary>
    /// Mandatory driver identification photo URL/Path - Required
    /// </summary>
    [FirestoreProperty("profilePhotoUrl")]
    public string? ProfilePhotoUrl { get; set; }
    
    /// <summary>
    /// Account status controlled by admin - Required
    /// </summary>
    [FirestoreProperty("status", ConverterType = typeof(DriverAccountStatusConverter))]
    public DriverAccountStatus Status { get; set; } = DriverAccountStatus.Pending;
    
    /// <summary>
    /// Email address for communication
    /// </summary>
    [FirestoreProperty("emailAddress")]
    public string EmailAddress { get; set; } = string.Empty;
    
    /// <summary>
    /// Emergency contact information
    /// </summary>
    [FirestoreProperty("emergencyContact")]
    public string? EmergencyContact { get; set; }
    
    /// <summary>
    /// Driver's license expiry date
    /// </summary>
    [FirestoreProperty("licenseExpiryDate")]
    public Timestamp? LicenseExpiryDate { get; set; }
    
    /// <summary>
    /// Years of driving experience
    /// </summary>
    [FirestoreProperty("yearsOfExperience")]
    public int? YearsOfExperience { get; set; }
    
    /// <summary>
    /// Admin approval timestamp
    /// </summary>
    [FirestoreProperty("approvedAt")]
    public Timestamp? ApprovedAt { get; set; }
    
    /// <summary>
    /// Admin who approved the driver
    /// </summary>
    [FirestoreProperty("approvedBy")]
    public string? ApprovedBy { get; set; }

    // Helper properties for easier DateTime handling in ViewModels
    /// <summary>
    /// Helper property to get/set LicenseExpiryDate as DateTime?
    /// </summary>
    public DateTime? LicenseExpiryDateAsDateTime
    {
        get => LicenseExpiryDate?.ToDateTime();
        set => LicenseExpiryDate = value.HasValue ? Timestamp.FromDateTime(value.Value.ToUniversalTime()) : null;
    }

    /// <summary>
    /// Helper property to get/set ApprovedAt as DateTime?
    /// </summary>
    public DateTime? ApprovedAtAsDateTime
    {
        get => ApprovedAt?.ToDateTime();
        set => ApprovedAt = value.HasValue ? Timestamp.FromDateTime(value.Value.ToUniversalTime()) : null;
    }
}

/// <summary>
/// Driver account status enumeration
/// </summary>
public enum DriverAccountStatus
{
    Pending,
    Active,
    Suspended,
    Disabled,
    Rejected
}

/// <summary>
/// Driver registration request model
/// </summary>
public class DriverRegistrationRequest
{
    public string FullName { get; set; } = string.Empty;
    public string DriverId { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string EmailAddress { get; set; } = string.Empty;
    public string NationalIdOrLicense { get; set; } = string.Empty;
    public string AssignedKekeId { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string ConfirmPassword { get; set; } = string.Empty;
    public string ProfilePhotoBase64 { get; set; } = string.Empty; // Required for drivers
    public string? EmergencyContact { get; set; }
    public DateTime? LicenseExpiryDate { get; set; }
    public int? YearsOfExperience { get; set; }
}

/// <summary>
/// Driver registration result
/// </summary>
public class DriverRegistrationResult
{
    public bool IsSuccess { get; set; }
    public string? UserId { get; set; }
    public List<string> Errors { get; set; } = new();
    public DriverProfile? Profile { get; set; }
    public bool RequiresApproval { get; set; } = true; // Drivers require admin approval
}

/// <summary>
/// Activity tracking for user actions
/// </summary>
public class UserActivity
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string UserId { get; set; } = string.Empty;
    public string UserType { get; set; } = string.Empty; // Student, Driver, Admin
    public string ActivityType { get; set; } = string.Empty; // Login, Registration, ProfileUpdate, etc.
    public string Description { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string? IpAddress { get; set; }
    public string? DeviceInfo { get; set; }
    public Dictionary<string, object>? AdditionalData { get; set; }
}