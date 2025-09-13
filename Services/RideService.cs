using CampusSafeRide.Extensions;
using CampusSafeRide.Models;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CampusSafeRide.Services;

public class RideService : IRideService
{
    private readonly ILogger<RideService> _logger;
    private readonly IActivityService _activityService;
    private readonly IStudentService _studentService;

    public RideService(ILogger<RideService> logger,
                       IActivityService activityService,
                       IStudentService studentService)
    {
        _logger = logger;
        _activityService = activityService;
        _studentService = studentService;
    }

    public async Task<QRCodeScanResult> ScanDriverQRCodeAsync(string qrCodeData)
    {
        var result = new QRCodeScanResult();
        
        try
        {
            _logger.LogInformation("Processing QR code scan: {QRCode}", qrCodeData);

            // Log activity
            await _activityService.LogActivityAsync("QRCodeScan", "Student scanned QR code for ride logging");

            // Parse QR code data (assuming JSON format like: {"driverId":"DRV001","vehicleId":"ABC-123-XY","timestamp":"2024-01-01T10:00:00Z"})
            var qrData = JsonSerializer.Deserialize<Dictionary<string, string>>(qrCodeData);
            
            if (qrData == null || !qrData.ContainsKey("driverId") || !qrData.ContainsKey("vehicleId"))
            {
                result.ErrorMessage = "Invalid QR code format. Please scan a valid driver QR code.";
                return result;
            }

            var driverId = qrData["driverId"];
            var vehicleId = qrData["vehicleId"];

            // Validate driver is active
            var isDriverActive = await ValidateDriverStatusAsync(driverId);
            if (!isDriverActive)
            {
                result.ErrorMessage = "Driver is not currently active. Please contact university transport unit.";
                await _activityService.LogActivityAsync("QRCodeScanFailed", $"Inactive driver scan attempted: {driverId}");
                return result;
            }

            // Get driver information
            var driverInfo = await GetDriverInfoAsync(driverId);
            if (driverInfo == null)
            {
                result.ErrorMessage = "Driver not found in system. Please ensure QR code is valid.";
                return result;
            }

            // Check QR code timestamp (should be recent to prevent replay attacks)
            if (qrData.ContainsKey("timestamp"))
            {
                if (DateTime.TryParse(qrData["timestamp"], out var qrTimestamp))
                {
                    var timeDiff = DateTime.UtcNow - qrTimestamp;
                    if (timeDiff.TotalMinutes > 5) // QR codes expire after 5 minutes
                    {
                        result.ErrorMessage = "QR code has expired. Please ask the driver to generate a new one.";
                        return result;
                    }
                }
            }

            result.IsSuccess = true;
            result.DriverId = driverId;
            result.VehicleId = vehicleId;
            result.DriverName = driverInfo.FullName;

            await _activityService.LogActivityAsync("QRCodeScanSuccess", 
                $"Successful QR scan - Driver: {driverId}, Vehicle: {vehicleId}");

            _logger.LogInformation("QR code scan successful: Driver {DriverId}, Vehicle {VehicleId}", driverId, vehicleId);

            return result;
        }
        catch (JsonException)
        {
            result.ErrorMessage = "Invalid QR code format. Please scan a valid driver QR code.";
            await _activityService.LogActivityAsync("QRCodeScanError", "Invalid QR code format");
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing QR code scan");
            result.ErrorMessage = "Error processing QR code. Please try again.";
            await _activityService.LogActivityAsync("QRCodeScanError", $"QR scan error: {ex.Message}");
            return result;
        }
    }

    public async Task<RideLogResult> LogRideAsync(RideLogRequest request)
    {
        var result = new RideLogResult();
        
        try
        {
            _logger.LogInformation("Logging ride for student {StudentId} with driver {DriverId}", 
                request.StudentId, request.DriverId);

            // Validate request
            var validationErrors = ValidateRideLogRequest(request);
            if (validationErrors.Count > 0)
            {
                result.Errors = validationErrors;
                return result;
            }

            // Get student info for matriculation number
            var studentProfile = await _studentService.GetStudentProfileAsync(request.StudentId);
            if (studentProfile == null)
            {
                result.Errors.Add("Student profile not found.");
                return result;
            }

            // Get driver info
            var driverInfo = await GetDriverInfoAsync(request.DriverId);
            if (driverInfo == null)
            {
                result.Errors.Add("Driver information not found.");
                return result;
            }

            // Create ride record
            var ride = new Ride
            {
                StudentId = request.StudentId,
                StudentMatriculationNumber = studentProfile.MatriculationNumber,
                DriverId = request.DriverId,
                DriverName = driverInfo.FullName,
                VehicleId = request.VehicleId,
                QrCodeData = request.QrCodeData,
                StartLocation = request.StartLocation,
                EndLocation = request.EndLocation,
                Latitude = request.Latitude,
                Longitude = request.Longitude,
                Notes = request.Notes,
                Timestamp = DateTime.UtcNow.ToFirestoreTimestamp(),
                Status = RideStatus.Completed
            };

            // Save ride to database
            var saved = await SaveRideAsync(ride);
            if (!saved)
            {
                result.Errors.Add("Failed to save ride information. Please try again.");
                return result;
            }

            result.IsSuccess = true;
            result.RideId = ride.Id;
            result.Ride = ride;
            result.ConfirmationMessage = $"Ride logged successfully! Ride ID: {ride.Id}";

            await _activityService.LogActivityAsync("RideLogged", 
                $"Ride logged - Student: {studentProfile.MatriculationNumber}, Driver: {request.DriverId}, Vehicle: {request.VehicleId}",
                request.StudentId);

            _logger.LogInformation("Ride logged successfully: {RideId}", ride.Id);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error logging ride");
            result.Errors.Add("An unexpected error occurred while logging the ride. Please try again.");
            await _activityService.LogActivityAsync("RideLogError", $"Ride log error: {ex.Message}", request.StudentId);
            return result;
        }
    }

    public async Task<List<Ride>> GetStudentRideHistoryAsync(string studentId, int limit = 50)
    {
        try
        {
            _logger.LogInformation("Fetching ride history for student: {StudentId}", studentId);

            await _activityService.LogActivityAsync("RideHistoryViewed", "Student viewed ride history", studentId);

            // TODO: Implement database query to fetch rides
            // This is a placeholder - in real implementation, query from Firestore
            await Task.Delay(200); // Simulate database call

            return new List<Ride>(); // Return empty list for now
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching ride history for student: {StudentId}", studentId);
            return new List<Ride>();
        }
    }

    public async Task<Ride?> GetRideByIdAsync(string rideId)
    {
        try
        {
            _logger.LogInformation("Fetching ride details for: {RideId}", rideId);

            // TODO: Implement database query
            await Task.Delay(100);

            return null; // Placeholder
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching ride: {RideId}", rideId);
            return null;
        }
    }

    public async Task<List<Ride>> GetRecentRidesAsync(string studentId, int limit = 10)
    {
        return await GetStudentRideHistoryAsync(studentId, limit);
    }

    public async Task<List<Ride>> SearchRidesByDateAsync(string studentId, DateTime from, DateTime to)
    {
        try
        {
            _logger.LogInformation("Searching rides for student {StudentId} from {From} to {To}", 
                studentId, from, to);

            await _activityService.LogActivityAsync("RideHistorySearch", 
                $"Student searched rides from {from:yyyy-MM-dd} to {to:yyyy-MM-dd}", studentId);

            // TODO: Implement database query with date filter
            await Task.Delay(300);

            return new List<Ride>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching rides by date for student: {StudentId}", studentId);
            return new List<Ride>();
        }
    }

    public async Task<RideStatistics> GetRideStatisticsAsync(string studentId)
    {
        try
        {
            _logger.LogInformation("Fetching ride statistics for student: {StudentId}", studentId);

            await _activityService.LogActivityAsync("RideStatsViewed", "Student viewed ride statistics", studentId);

            // TODO: Implement database aggregation queries
            await Task.Delay(500);

            return new RideStatistics
            {
                TotalRides = 0,
                RidesThisMonth = 0,
                RidesThisWeek = 0,
                IncidentReportsCount = 0
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching ride statistics for student: {StudentId}", studentId);
            return new RideStatistics();
        }
    }

    private List<string> ValidateRideLogRequest(RideLogRequest request)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(request.StudentId))
            errors.Add("Student ID is required.");

        if (string.IsNullOrWhiteSpace(request.DriverId))
            errors.Add("Driver ID is required.");

        if (string.IsNullOrWhiteSpace(request.VehicleId))
            errors.Add("Vehicle ID is required.");

        if (string.IsNullOrWhiteSpace(request.QrCodeData))
            errors.Add("QR code data is required.");

        return errors;
    }

    private async Task<bool> ValidateDriverStatusAsync(string driverId)
    {
        try
        {
            // TODO: Query driver status from database
            await Task.Delay(100);
            return true; // Assume active for now
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating driver status: {DriverId}", driverId);
            return false;
        }
    }

    private async Task<DriverProfile?> GetDriverInfoAsync(string driverId)
    {
        try
        {
            // TODO: Query driver information from database
            await Task.Delay(100);
            
            // Return mock data for now
            return new DriverProfile
            {
                DriverId = driverId,
                FullName = $"Driver {driverId}",
                Status = DriverAccountStatus.Active
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching driver info: {DriverId}", driverId);
            return null;
        }
    }

    private async Task<bool> SaveRideAsync(Ride ride)
    {
        try
        {
            // TODO: Save ride to Firestore
            _logger.LogInformation("Saving ride to database: {RideId}", ride.Id);
            await Task.Delay(200);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving ride: {RideId}", ride.Id);
            return false;
        }
    }
}