using Google.Cloud.Firestore;
using CampusSafeRide.Models.Base;
using CampusSafeRide.Converters;

namespace CampusSafeRide.Models;

/// <summary>
/// Incident report model based on REQ-STU-008 to REQ-STU-010
/// </summary>
[FirestoreData]
public class IncidentReport : BaseFirestoreEntity
{
    /// <summary>
    /// Associated ride ID - REQ-STU-008
    /// </summary>
    [FirestoreProperty("rideId")]
    public string RideId { get; set; } = string.Empty;
    
    /// <summary>
    /// Student who submitted the report
    /// </summary>
    [FirestoreProperty("studentId")]
    public string StudentId { get; set; } = string.Empty;
    
    /// <summary>
    /// Student's matriculation number for easy identification
    /// </summary>
    [FirestoreProperty("studentMatriculationNumber")]
    public string StudentMatriculationNumber { get; set; } = string.Empty;
    
    /// <summary>
    /// Driver involved in the incident
    /// </summary>
    [FirestoreProperty("driverId")]
    public string DriverId { get; set; } = string.Empty;
    
    /// <summary>
    /// Vehicle involved in the incident
    /// </summary>
    [FirestoreProperty("vehicleId")]
    public string VehicleId { get; set; } = string.Empty;
    
    /// <summary>
    /// Type of incident - REQ-STU-008
    /// </summary>
    [FirestoreProperty("incidentType", ConverterType = typeof(IncidentTypeConverter))]
    public IncidentType IncidentType { get; set; }
    
    /// <summary>
    /// Custom incident type if "Other" is selected
    /// </summary>
    [FirestoreProperty("customIncidentType")]
    public string? CustomIncidentType { get; set; }
    
    /// <summary>
    /// Detailed description - REQ-STU-008
    /// </summary>
    [FirestoreProperty("description")]
    public string Description { get; set; } = string.Empty;
    
    /// <summary>
    /// Optional photo evidence - REQ-STU-008
    /// </summary>
    [FirestoreProperty("photoUrls")]
    public List<string> PhotoUrls { get; set; } = new();
    
    /// <summary>
    /// When the incident was reported
    /// </summary>
    [FirestoreProperty("reportedAt")]
    public Timestamp ReportedAt { get; set; } = Google.Cloud.Firestore.Timestamp.GetCurrentTimestamp();
    
    /// <summary>
    /// When the incident actually occurred
    /// </summary>
    [FirestoreProperty("incidentDateTime")]
    public Timestamp? IncidentDateTime { get; set; }
    
    /// <summary>
    /// Location where incident occurred
    /// </summary>
    [FirestoreProperty("location")]
    public string? Location { get; set; }
    
    /// <summary>
    /// Status of the report - REQ-STU-009
    /// </summary>
    [FirestoreProperty("status", ConverterType = typeof(IncidentReportStatusConverter))]
    public IncidentReportStatus Status { get; set; } = IncidentReportStatus.Pending;
    
    /// <summary>
    /// Admin who is handling the report
    /// </summary>
    [FirestoreProperty("assignedAdminId")]
    public string? AssignedAdminId { get; set; }
    
    /// <summary>
    /// Admin's resolution notes
    /// </summary>
    [FirestoreProperty("resolutionNotes")]
    public string? ResolutionNotes { get; set; }
    
    /// <summary>
    /// When the report was resolved
    /// </summary>
    [FirestoreProperty("resolvedAt")]
    public Timestamp? ResolvedAt { get; set; }
    
    /// <summary>
    /// Priority level of the incident
    /// </summary>
    [FirestoreProperty("priority", ConverterType = typeof(IncidentPriorityConverter))]
    public IncidentPriority Priority { get; set; } = IncidentPriority.Medium;
    
    /// <summary>
    /// Whether the student wants to remain anonymous
    /// </summary>
    [FirestoreProperty("isAnonymous")]
    public bool IsAnonymous { get; set; } = false;
    
    /// <summary>
    /// Contact information for follow-up (if not anonymous)
    /// </summary>
    [FirestoreProperty("contactInfo")]
    public string? ContactInfo { get; set; }

    // Helper properties for easier DateTime handling in ViewModels
    /// <summary>
    /// Helper property to get/set IncidentDateTime as DateTime?
    /// </summary>
    public DateTime? IncidentDateTimeAsDateTime
    {
        get => IncidentDateTime?.ToDateTime();
        set => IncidentDateTime = value.HasValue ? Timestamp.FromDateTime(value.Value.ToUniversalTime()) : null;
    }

    /// <summary>
    /// Helper property to get/set ReportedAt as DateTime
    /// </summary>
    public DateTime ReportedAtAsDateTime
    {
        get => ReportedAt.ToDateTime();
        set => ReportedAt = Timestamp.FromDateTime(value.ToUniversalTime());
    }

    /// <summary>
    /// Helper property to get/set ResolvedAt as DateTime?
    /// </summary>
    public DateTime? ResolvedAtAsDateTime
    {
        get => ResolvedAt?.ToDateTime();
        set => ResolvedAt = value.HasValue ? Timestamp.FromDateTime(value.Value.ToUniversalTime()) : null;
    }
}

/// <summary>
/// Types of incidents that can be reported
/// </summary>
public enum IncidentType
{
    RecklessDriving,
    Harassment,
    Overcharging,
    VehicleCondition,
    RouteDeviation,
    Accident,
    Theft,
    InappropriateBehavior,
    SafetyConcern,
    Other
}

/// <summary>
/// Status of incident reports - REQ-STU-009
/// </summary>
public enum IncidentReportStatus
{
    Pending,
    UnderReview,
    InvestigationInProgress,
    Resolved,
    Dismissed,
    RequiresMoreInformation
}

/// <summary>
/// Priority levels for incident reports
/// </summary>
public enum IncidentPriority
{
    Low,
    Medium,
    High,
    Critical
}

/// <summary>
/// Incident report submission request
/// </summary>
public class IncidentReportRequest
{
    public string RideId { get; set; } = string.Empty;
    public string StudentId { get; set; } = string.Empty;
    public IncidentType IncidentType { get; set; }
    public string? CustomIncidentType { get; set; }
    public string Description { get; set; } = string.Empty;
    public List<string> PhotoBase64List { get; set; } = new();
    public DateTime? IncidentDateTime { get; set; }
    public string? Location { get; set; }
    public bool IsAnonymous { get; set; } = false;
    public string? ContactInfo { get; set; }
}

/// <summary>
/// Incident report submission result
/// </summary>
public class IncidentReportResult
{
    public bool IsSuccess { get; set; }
    public string? ReportId { get; set; }
    public IncidentReport? Report { get; set; }
    public List<string> Errors { get; set; } = new();
    public string ConfirmationMessage { get; set; } = string.Empty;
}

/// <summary>
/// Report status update notification
/// </summary>
public class ReportStatusUpdate
{
    public string ReportId { get; set; } = string.Empty;
    public IncidentReportStatus OldStatus { get; set; }
    public IncidentReportStatus NewStatus { get; set; }
    public string? UpdateMessage { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public string? UpdatedBy { get; set; }
}