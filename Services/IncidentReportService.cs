using CampusSafeRide.Extensions;
using CampusSafeRide.Models;
using Microsoft.Extensions.Logging;

namespace CampusSafeRide.Services;

public class IncidentReportService : IIncidentReportService
{
    private readonly ILogger<IncidentReportService> _logger;
    private readonly IActivityService _activityService;
    private readonly IStudentService _studentService;
    private readonly IRideService _rideService;

    public IncidentReportService(ILogger<IncidentReportService> logger,
                                 IActivityService activityService,
                                 IStudentService studentService,
                                 IRideService rideService)
    {
        _logger = logger;
        _activityService = activityService;
        _studentService = studentService;
        _rideService = rideService;
    }

    public async Task<IncidentReportResult> SubmitIncidentReportAsync(IncidentReportRequest request)
    {
        var result = new IncidentReportResult();
        
        try
        {
            _logger.LogInformation("Submitting incident report for student {StudentId}, ride {RideId}", 
                request.StudentId, request.RideId);

            // Validate request
            var validationErrors = await ValidateIncidentReportRequestAsync(request);
            if (validationErrors.Any())
            {
                result.Errors = validationErrors;
                return result;
            }

            // Get student and ride information
            var studentProfile = await _studentService.GetStudentProfileAsync(request.StudentId);
            var ride = await _rideService.GetRideByIdAsync(request.RideId);

            if (studentProfile == null)
            {
                result.Errors.Add("Student profile not found.");
                return result;
            }

            if (ride == null)
            {
                result.Errors.Add("Ride information not found.");
                return result;
            }

            // Upload photos if provided
            var photoUrls = new List<string>();
            if (request.PhotoBase64List.Any())
            {
                foreach (var photoBase64 in request.PhotoBase64List)
                {
                    var photoUrl = await UploadIncidentPhotoAsync("temp-" + Guid.NewGuid().ToString(), photoBase64);
                    if (!string.IsNullOrEmpty(photoUrl))
                    {
                        photoUrls.Add(photoUrl);
                    }
                }
            }

            // Create incident report
            var report = new IncidentReport
            {
                RideId = request.RideId,
                StudentId = request.StudentId,
                StudentMatriculationNumber = studentProfile.MatriculationNumber,
                DriverId = ride.DriverId,
                VehicleId = ride.VehicleId,
                IncidentType = request.IncidentType,
                CustomIncidentType = request.CustomIncidentType,
                Description = request.Description,
                PhotoUrls = photoUrls,
                IncidentDateTime = request.IncidentDateTime?.ToFirestoreTimestamp() ?? ride.Timestamp,
                Location = request.Location,
                IsAnonymous = request.IsAnonymous,
                ContactInfo = request.IsAnonymous ? null : request.ContactInfo,
                Priority = DeterminePriority(request.IncidentType),
                Status = IncidentReportStatus.Pending,
                ReportedAt = DateTime.UtcNow.ToFirestoreTimestamp(),
                UpdatedAt = DateTime.UtcNow.ToFirestoreTimestamp(),
            };

            // Save report to database
            var saved = await SaveIncidentReportAsync(report);
            if (!saved)
            {
                result.Errors.Add("Failed to save incident report. Please try again.");
                return result;
            }

            result.IsSuccess = true;
            result.ReportId = report.Id;
            result.Report = report;
            result.ConfirmationMessage = $"Incident report submitted successfully! Report ID: {report.Id}. You will be notified of any updates.";

            // Log activity
            await _activityService.LogActivityAsync("IncidentReportSubmitted", 
                $"Incident report submitted - Type: {request.IncidentType}, Ride: {request.RideId}", 
                request.StudentId);

            // Notify administrators (in real implementation)
            await NotifyAdministratorsAsync(report);

            _logger.LogInformation("Incident report submitted successfully: {ReportId}", report.Id);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error submitting incident report");
            result.Errors.Add("An unexpected error occurred while submitting the report. Please try again.");
            await _activityService.LogActivityAsync("IncidentReportError", 
                $"Incident report submission error: {ex.Message}", request.StudentId);
            return result;
        }
    }

    public async Task<List<IncidentReport>> GetStudentReportsAsync(string studentId)
    {
        try
        {
            _logger.LogInformation("Fetching incident reports for student: {StudentId}", studentId);

            await _activityService.LogActivityAsync("IncidentReportsViewed", 
                "Student viewed their incident reports", studentId);

            // TODO: Implement database query
            await Task.Delay(200);

            return new List<IncidentReport>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching student reports: {StudentId}", studentId);
            return new List<IncidentReport>();
        }
    }

    public async Task<IncidentReport?> GetReportStatusAsync(string reportId)
    {
        try
        {
            _logger.LogInformation("Fetching report status: {ReportId}", reportId);

            // TODO: Implement database query
            await Task.Delay(100);

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching report status: {ReportId}", reportId);
            return null;
        }
    }

    public async Task<List<ReportStatusUpdate>> GetReportUpdatesAsync(string studentId)
    {
        try
        {
            _logger.LogInformation("Fetching report updates for student: {StudentId}", studentId);

            await _activityService.LogActivityAsync("ReportUpdatesViewed", 
                "Student checked report status updates", studentId);

            // TODO: Implement database query
            await Task.Delay(200);

            return new List<ReportStatusUpdate>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching report updates: {StudentId}", studentId);
            return new List<ReportStatusUpdate>();
        }
    }

    public async Task<string?> UploadIncidentPhotoAsync(string reportId, string base64Photo)
    {
        try
        {
            _logger.LogInformation("Uploading incident photo for report: {ReportId}", reportId);

            // TODO: Implement photo upload to Firebase Storage
            await Task.Delay(1000);

            return $"https://storage.firebase.com/incident_photos/{reportId}_{Guid.NewGuid()}.jpg";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading incident photo: {ReportId}", reportId);
            return null;
        }
    }

    public async Task<List<IncidentTypeInfo>> GetIncidentTypesAsync()
    {
        try
        {
            // Return predefined incident types
            var incidentTypes = new List<IncidentTypeInfo>
            {
                new() { Type = IncidentType.RecklessDriving, DisplayName = "Reckless Driving", Description = "Dangerous or irresponsible driving behavior", DefaultPriority = IncidentPriority.High },
                new() { Type = IncidentType.Harassment, DisplayName = "Harassment", Description = "Inappropriate behavior or verbal harassment", DefaultPriority = IncidentPriority.High },
                new() { Type = IncidentType.Overcharging, DisplayName = "Overcharging", Description = "Charging more than the agreed fare", DefaultPriority = IncidentPriority.Medium },
                new() { Type = IncidentType.VehicleCondition, DisplayName = "Vehicle Condition", Description = "Poor vehicle maintenance or safety issues", DefaultPriority = IncidentPriority.Medium },
                new() { Type = IncidentType.RouteDeviation, DisplayName = "Route Deviation", Description = "Driver took unauthorized or unsafe route", DefaultPriority = IncidentPriority.Medium },
                new() { Type = IncidentType.Accident, DisplayName = "Accident", Description = "Traffic accident or collision", DefaultPriority = IncidentPriority.Critical },
                new() { Type = IncidentType.Theft, DisplayName = "Theft", Description = "Theft of personal belongings", DefaultPriority = IncidentPriority.High },
                new() { Type = IncidentType.InappropriateBehavior, DisplayName = "Inappropriate Behavior", Description = "Unprofessional or inappropriate conduct", DefaultPriority = IncidentPriority.Medium },
                new() { Type = IncidentType.SafetyConcern, DisplayName = "Safety Concern", Description = "General safety-related issues", DefaultPriority = IncidentPriority.High },
                new() { Type = IncidentType.Other, DisplayName = "Other", Description = "Other issues not listed above", DefaultPriority = IncidentPriority.Medium }
            };

            await Task.Delay(50); // Simulate async operation

            return incidentTypes;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching incident types");
            return new List<IncidentTypeInfo>();
        }
    }

    private async Task<List<string>> ValidateIncidentReportRequestAsync(IncidentReportRequest request)
    {
        var errors = new List<string>();

        // Required field validations
        if (string.IsNullOrWhiteSpace(request.StudentId))
            errors.Add("Student ID is required.");

        if (string.IsNullOrWhiteSpace(request.RideId))
            errors.Add("Associated ride ID is required.");

        if (string.IsNullOrWhiteSpace(request.Description) || request.Description.Length < 10)
            errors.Add("Detailed description is required (minimum 10 characters).");

        if (request.IncidentType == IncidentType.Other && string.IsNullOrWhiteSpace(request.CustomIncidentType))
            errors.Add("Please specify the incident type when selecting 'Other'.");

        // Validate photos (if provided)
        if (request.PhotoBase64List.Count > 5)
            errors.Add("Maximum 5 photos allowed per incident report.");

        // Validate incident date
        if (request.IncidentDateTime.HasValue && request.IncidentDateTime.Value > DateTime.Now)
            errors.Add("Incident date cannot be in the future.");

        // Validate contact info if not anonymous
        if (!request.IsAnonymous && string.IsNullOrWhiteSpace(request.ContactInfo))
            errors.Add("Contact information is required for non-anonymous reports.");

        return errors;
    }

    private IncidentPriority DeterminePriority(IncidentType incidentType)
    {
        return incidentType switch
        {
            IncidentType.Accident => IncidentPriority.Critical,
            IncidentType.Harassment => IncidentPriority.High,
            IncidentType.RecklessDriving => IncidentPriority.High,
            IncidentType.Theft => IncidentPriority.High,
            IncidentType.SafetyConcern => IncidentPriority.High,
            IncidentType.Overcharging => IncidentPriority.Medium,
            IncidentType.VehicleCondition => IncidentPriority.Medium,
            IncidentType.RouteDeviation => IncidentPriority.Medium,
            IncidentType.InappropriateBehavior => IncidentPriority.Medium,
            IncidentType.Other => IncidentPriority.Medium,
            _ => IncidentPriority.Medium
        };
    }

    private async Task<bool> SaveIncidentReportAsync(IncidentReport report)
    {
        try
        {
            // TODO: Save incident report to Firestore
            _logger.LogInformation("Saving incident report to database: {ReportId}", report.Id);
            await Task.Delay(300);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving incident report: {ReportId}", report.Id);
            return false;
        }
    }

    private async Task NotifyAdministratorsAsync(IncidentReport report)
    {
        try
        {
            // TODO: Send notifications to administrators based on priority
            _logger.LogInformation("Notifying administrators of new incident report: {ReportId}, Priority: {Priority}", 
                report.Id, report.Priority);

            // For critical incidents, send immediate notifications
            if (report.Priority == IncidentPriority.Critical)
            {
                // TODO: Send push notifications, emails, SMS etc.
            }

            await Task.Delay(100);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error notifying administrators: {ReportId}", report.Id);
        }
    }
}