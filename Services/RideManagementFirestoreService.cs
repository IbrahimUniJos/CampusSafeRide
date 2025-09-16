using CampusSafeRide.Models;
using CampusSafeRide.Services;
using Microsoft.Extensions.Logging;
using Google.Cloud.Firestore;

namespace CampusSafeRide.Services;

/// <summary>
/// Example service demonstrating ride operations with Firestore
/// Shows best practices for complex business logic and data relationships
/// </summary>
public class RideManagementFirestoreService
{
    private readonly IRideFirestoreService _rideFirestoreService;
    private readonly FirestoreDb _firestoreDb;
    private readonly ILogger<RideManagementFirestoreService> _logger;
    private const string STUDENTS_COLLECTION = "students";
    private const string DRIVERS_COLLECTION = "drivers";

    public RideManagementFirestoreService(
        IRideFirestoreService rideFirestoreService,
        FirestoreDb firestoreDb,
        ILogger<RideManagementFirestoreService> logger)
    {
        _rideFirestoreService = rideFirestoreService;
        _firestoreDb = firestoreDb;
        _logger = logger;
    }

    /// <summary>
    /// Log a ride with comprehensive validation and related data population
    /// </summary>
    public async Task<RideLogResult> LogRideAsync(RideLogRequest request)
    {
        var result = new RideLogResult();

        try
        {
            // Validate the request
            var validationErrors = await ValidateRideLogRequestAsync(request);
            if (validationErrors.Any())
            {
                result.Errors.AddRange(validationErrors);
                return result;
            }

            // Get student and driver information using direct Firestore queries
            var student = await GetStudentByIdAsync(request.StudentId);
            var driver = await GetDriverByIdAsync(request.DriverId);

            if (student == null)
            {
                result.Errors.Add("Student not found");
                return result;
            }

            if (driver == null)
            {
                result.Errors.Add("Driver not found");
                return result;
            }

            // Create ride entity
            var ride = new Ride
            {
                StudentId = request.StudentId,
                StudentMatriculationNumber = student.MatriculationNumber,
                DriverId = request.DriverId,
                DriverName = driver.FullName,
                VehicleId = request.VehicleId,
                QrCodeData = request.QrCodeData,
                StartLocation = request.StartLocation,
                EndLocation = request.EndLocation,
                Latitude = request.Latitude,
                Longitude = request.Longitude,
                Notes = request.Notes,
                Status = RideStatus.Completed
            };

            // Save the ride
            var rideId = await _rideFirestoreService.AddAsync(ride);
            
            result.IsSuccess = true;
            result.RideId = rideId;
            result.Ride = ride;
            result.ConfirmationMessage = $"Ride logged successfully for {student.FullName}";

            _logger.LogInformation("Ride logged successfully: {RideId} for Student: {StudentId}, Driver: {DriverId}", 
                rideId, request.StudentId, request.DriverId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error logging ride for Student: {StudentId}, Driver: {DriverId}", 
                request.StudentId, request.DriverId);
            result.Errors.Add("An unexpected error occurred while logging the ride. Please try again.");
        }

        return result;
    }

    /// <summary>
    /// Get comprehensive ride history for a student
    /// </summary>
    public async Task<StudentRideHistoryDto> GetStudentRideHistoryAsync(string studentId, int pageSize = 20, string? lastRideId = null)
    {
        try
        {
            var student = await GetStudentByIdAsync(studentId);
            if (student == null)
            {
                return new StudentRideHistoryDto
                {
                    ErrorMessage = "Student not found"
                };
            }

            // Get paginated rides
            var ridesResult = await _rideFirestoreService.GetPagedAsync(
                pageSize, 
                lastRideId,
                query => query.WhereEqualTo("studentId", studentId).OrderByDescending("timestamp")
            );

            // Get ride statistics
            var totalRideCount = await _rideFirestoreService.GetRideCountByStudentAsync(studentId);

            return new StudentRideHistoryDto
            {
                Student = student,
                Rides = ridesResult.Items,
                TotalRideCount = totalRideCount,
                HasMoreRides = ridesResult.HasMore,
                LastRideId = ridesResult.LastDocumentId
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting ride history for student: {StudentId}", studentId);
            return new StudentRideHistoryDto
            {
                ErrorMessage = "Error retrieving ride history"
            };
        }
    }

    /// <summary>
    /// Get comprehensive ride statistics for analytics
    /// </summary>
    public async Task<RideAnalyticsDto> GetRideAnalyticsAsync(DateTime startDate, DateTime endDate)
    {
        try
        {
            // Get rides in date range
            var rides = await _rideFirestoreService.GetByDateRangeAsync(startDate, endDate);
            var ridesList = rides.ToList();

            // Calculate statistics
            var analytics = new RideAnalyticsDto
            {
                DateRange = new DateRange { StartDate = startDate, EndDate = endDate },
                TotalRides = ridesList.Count,
                UniqueStudents = ridesList.Select(r => r.StudentId).Distinct().Count(),
                UniqueDrivers = ridesList.Select(r => r.DriverId).Distinct().Count(),
                RidesByStatus = ridesList.GroupBy(r => r.Status)
                    .ToDictionary(g => g.Key.ToString(), g => g.Count()),
                RidesByHour = ridesList.GroupBy(r => r.Timestamp.ToDateTime().Hour)
                    .ToDictionary(g => g.Key, g => g.Count()),
                TopDrivers = ridesList.GroupBy(r => new { r.DriverId, r.DriverName })
                    .OrderByDescending(g => g.Count())
                    .Take(10)
                    .ToDictionary(g => g.Key.DriverName, g => g.Count()),
                RidesByDay = ridesList.GroupBy(r => r.Timestamp.ToDateTime().Date)
                    .ToDictionary(g => g.Key, g => g.Count())
            };

            return analytics;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting ride analytics for date range: {StartDate} - {EndDate}", 
                startDate, endDate);
            return new RideAnalyticsDto
            {
                ErrorMessage = "Error retrieving ride analytics"
            };
        }
    }

    /// <summary>
    /// Bulk import rides with validation and error handling
    /// </summary>
    public async Task<BulkRideImportResult> BulkImportRidesAsync(IEnumerable<RideLogRequest> requests)
    {
        var result = new BulkRideImportResult();
        var validRides = new List<Ride>();

        try
        {
            foreach (var request in requests.Select((req, index) => new { Request = req, Index = index }))
            {
                var validationErrors = await ValidateRideLogRequestAsync(request.Request);
                if (validationErrors.Any())
                {
                    result.Errors.Add($"Row {request.Index + 1}: {string.Join(", ", validationErrors)}");
                    continue;
                }

                // Get related entities
                var student = await GetStudentByIdAsync(request.Request.StudentId);
                var driver = await GetDriverByIdAsync(request.Request.DriverId);

                if (student == null || driver == null)
                {
                    result.Errors.Add($"Row {request.Index + 1}: Student or Driver not found");
                    continue;
                }

                // Create ride entity
                var ride = new Ride
                {
                    StudentId = request.Request.StudentId,
                    StudentMatriculationNumber = student.MatriculationNumber,
                    DriverId = request.Request.DriverId,
                    DriverName = driver.FullName,
                    VehicleId = request.Request.VehicleId,
                    QrCodeData = request.Request.QrCodeData,
                    StartLocation = request.Request.StartLocation,
                    EndLocation = request.Request.EndLocation,
                    Latitude = request.Request.Latitude,
                    Longitude = request.Request.Longitude,
                    Notes = request.Request.Notes,
                    Status = RideStatus.Completed
                };

                validRides.Add(ride);
            }

            // Batch insert valid rides
            if (validRides.Any())
            {
                var success = await _rideFirestoreService.BatchAddAsync(validRides);
                if (success)
                {
                    result.SuccessfulImports = validRides.Count;
                    result.IsSuccess = true;
                }
                else
                {
                    result.Errors.Add("Failed to import rides to database");
                }
            }

            _logger.LogInformation("Bulk ride import completed. Success: {SuccessCount}, Errors: {ErrorCount}", 
                result.SuccessfulImports, result.Errors.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during bulk ride import");
            result.Errors.Add("An unexpected error occurred during bulk import");
        }

        return result;
    }

    private async Task<StudentProfile?> GetStudentByIdAsync(string studentId)
    {
        try
        {
            var docRef = _firestoreDb.Collection(STUDENTS_COLLECTION).Document(studentId);
            var snapshot = await docRef.GetSnapshotAsync();
            
            if (snapshot.Exists)
            {
                return snapshot.ConvertTo<StudentProfile>();
            }
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching student by ID: {StudentId}", studentId);
            return null;
        }
    }

    private async Task<DriverProfile?> GetDriverByIdAsync(string driverId)
    {
        try
        {
            var docRef = _firestoreDb.Collection(DRIVERS_COLLECTION).Document(driverId);
            var snapshot = await docRef.GetSnapshotAsync();
            
            if (snapshot.Exists)
            {
                return snapshot.ConvertTo<DriverProfile>();
            }
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching driver by ID: {DriverId}", driverId);
            return null;
        }
    }

    private async Task<List<string>> ValidateRideLogRequestAsync(RideLogRequest request)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(request.StudentId))
            errors.Add("Student ID is required");

        if (string.IsNullOrWhiteSpace(request.DriverId))
            errors.Add("Driver ID is required");

        if (string.IsNullOrWhiteSpace(request.VehicleId))
            errors.Add("Vehicle ID is required");

        // Validate that driver is active
        if (!string.IsNullOrWhiteSpace(request.DriverId))
        {
            var driver = await GetDriverByIdAsync(request.DriverId);
            if (driver?.Status != DriverAccountStatus.Active)
            {
                errors.Add("Driver is not active");
            }
        }

        return errors;
    }
}

/// <summary>
/// DTO for student ride history with pagination
/// </summary>
public class StudentRideHistoryDto
{
    public StudentProfile? Student { get; set; }
    public IEnumerable<Ride> Rides { get; set; } = new List<Ride>();
    public long TotalRideCount { get; set; }
    public bool HasMoreRides { get; set; }
    public string? LastRideId { get; set; }
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// DTO for ride analytics
/// </summary>
public class RideAnalyticsDto
{
    public DateRange DateRange { get; set; } = new();
    public int TotalRides { get; set; }
    public int UniqueStudents { get; set; }
    public int UniqueDrivers { get; set; }
    public Dictionary<string, int> RidesByStatus { get; set; } = new();
    public Dictionary<int, int> RidesByHour { get; set; } = new();
    public Dictionary<string, int> TopDrivers { get; set; } = new();
    public Dictionary<DateTime, int> RidesByDay { get; set; } = new();
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// DTO for date range
/// </summary>
public class DateRange
{
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
}

/// <summary>
/// Result for bulk ride import operations
/// </summary>
public class BulkRideImportResult
{
    public bool IsSuccess { get; set; }
    public int SuccessfulImports { get; set; }
    public List<string> Errors { get; set; } = new();
}