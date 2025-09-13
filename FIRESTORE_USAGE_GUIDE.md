# Firestore Setup with DateTime and Enum Converters

This document explains how to use the Firestore setup with custom DateTime and Enum converters in your .NET MAUI project.

## Overview

The project now includes:
- **Google.Cloud.Firestore** NuGet package
- **Base Firestore Entity** with common properties
- **Generic Repository Pattern** with best practices
- **Custom Converters** for DateTime and Enum handling
- **Service Extensions** for easy dependency injection setup
- **Domain-specific Services** for each entity type

## Key Components

### 1. Base Entity (`BaseFirestoreEntity`)
All Firestore entities inherit from this base class which provides:
- `Id` - Unique identifier
- `CreatedAt` - Creation timestamp
- `UpdatedAt` - Last update timestamp
- `IsDeleted` - Soft delete flag
- `Version` - Optimistic concurrency control

### 2. Custom Converters

#### DateTime Converters
- `DateTimeConverter` - Converts between `DateTime` and Firestore `Timestamp`
- `NullableDateTimeConverter` - Converts between `DateTime?` and Firestore `Timestamp`

#### Enum Converters
- `EnumConverter<T>` - Generic converter for any enum type
- `NullableEnumConverter<T>` - Generic converter for nullable enum types
- Specific converters for each enum in your project

### 3. Helper Properties
Models include helper properties for easier DateTime handling in ViewModels:

```csharp
// In IncidentReport model
public DateTime? IncidentDateTimeAsDateTime
{
    get => IncidentDateTime?.ToDateTime();
    set => IncidentDateTime = value.HasValue ? Timestamp.FromDateTime(value.Value.ToUniversalTime()) : null;
}
```

## Usage Examples

### 1. Basic CRUD Operations

```csharp
public class ExampleService
{
    private readonly IStudentFirestoreService _studentService;
    private readonly IRideFirestoreService _rideService;

    public ExampleService(IStudentFirestoreService studentService, IRideFirestoreService rideService)
    {
        _studentService = studentService;
        _rideService = rideService;
    }

    // Create a new student
    public async Task<string> CreateStudentAsync()
    {
        var student = new StudentProfile
        {
            FullName = "John Doe",
            MatriculationNumber = "CS2024001",
            EmailAddress = "john.doe@university.edu",
            Status = StudentAccountStatus.Active
        };

        return await _studentService.AddAsync(student);
    }

    // Update student status
    public async Task<bool> UpdateStudentStatusAsync(string studentId, StudentAccountStatus newStatus)
    {
        var student = await _studentService.GetByIdAsync(studentId);
        if (student == null) return false;

        student.Status = newStatus;
        return await _studentService.UpdateAsync(student);
    }

    // Query students by faculty
    public async Task<IEnumerable<StudentProfile>> GetStudentsByFacultyAsync(string faculty)
    {
        return await _studentService.GetByFacultyAsync(faculty);
    }
}
```

### 2. Working with DateTime

```csharp
public async Task<bool> LogRideAsync(string studentId, string driverId)
{
    var ride = new Ride
    {
        StudentId = studentId,
        DriverId = driverId,
        VehicleId = "KEKE001",
        Status = RideStatus.Active
        // Timestamp is automatically set in the constructor
    };

    // You can also use the helper property for DateTime operations
    ride.TimestampAsDateTime = DateTime.Now;

    var rideId = await _rideService.AddAsync(ride);
    return !string.IsNullOrEmpty(rideId);
}
```

### 3. Working with Incident Reports

```csharp
public async Task<bool> CreateIncidentReportAsync(IncidentReportRequest request)
{
    var report = new IncidentReport
    {
        RideId = request.RideId,
        StudentId = request.StudentId,
        IncidentType = request.IncidentType, // Enum is automatically converted
        Description = request.Description,
        Priority = IncidentPriority.Medium,
        Status = IncidentReportStatus.Pending
    };

    // Using helper property for DateTime
    if (request.IncidentDateTime.HasValue)
    {
        report.IncidentDateTimeAsDateTime = request.IncidentDateTime;
    }

    var reportId = await _incidentReportService.AddAsync(report);
    return !string.IsNullOrEmpty(reportId);
}
```

### 4. Advanced Queries

```csharp
public async Task<IEnumerable<Ride>> GetRidesFromLastWeekAsync()
{
    var oneWeekAgo = DateTime.Now.AddDays(-7);
    return await _rideService.QueryAsync(query => 
        query.WhereGreaterThanOrEqualTo("timestamp", Timestamp.FromDateTime(oneWeekAgo.ToUniversalTime()))
             .OrderByDescending("timestamp"));
}

public async Task<IEnumerable<IncidentReport>> GetHighPriorityReportsAsync()
{
    return await _incidentReportService.GetByPriorityAsync(IncidentPriority.High);
}
```

### 5. Pagination

```csharp
public async Task<(IEnumerable<StudentProfile> Students, bool HasMore, string? LastId)> GetStudentsPagedAsync(
    int pageSize, string? lastStudentId = null)
{
    return await _studentService.GetPagedAsync(pageSize, lastStudentId);
}
```

### 6. Batch Operations

```csharp
public async Task<bool> BulkCreateStudentsAsync(IEnumerable<StudentProfile> students)
{
    return await _studentService.BatchAddAsync(students);
}
```

## Configuration

### In MauiProgram.cs

```csharp
// Configure Firestore settings
var firestoreSettings = new FirestoreSettings
{
    ProjectId = "your-project-id",
    UseEmulator = false, // Set to true for local development
    Collections = new CollectionNames
    {
        Students = "students",
        Drivers = "drivers", 
        Rides = "rides",
        IncidentReports = "incident_reports"
    }
};

// Add Firestore services
builder.Services.AddFirestoreServices(firestoreSettings);
```

### In appsettings.json

```json
{
  "Firestore": {
    "ProjectId": "your-project-id",
    "UseEmulator": false,
    "EmulatorHost": "localhost:8080",
    "ServiceAccountKeyPath": "",
    "Collections": {
      "Students": "students",
      "Drivers": "drivers",
      "Rides": "rides",
      "IncidentReports": "incident_reports",
      "UserActivities": "user_activities"
    }
  }
}
```

## Best Practices

1. **Always use helper properties** in ViewModels for DateTime operations
2. **Use domain-specific services** instead of generic repositories for business logic
3. **Implement proper error handling** in your services
4. **Use batch operations** for multiple documents
5. **Implement soft deletes** instead of hard deletes
6. **Use optimistic concurrency control** with version fields
7. **Store enums as strings** for better readability in Firestore console

## Error Handling

```csharp
public async Task<bool> SafelyUpdateStudentAsync(StudentProfile student)
{
    try
    {
        return await _studentService.UpdateAsync(student);
    }
    catch (InvalidOperationException ex) when (ex.Message.Contains("modified by another process"))
    {
        // Handle concurrency conflict
        _logger.LogWarning("Concurrency conflict updating student {StudentId}", student.Id);
        return false;
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Unexpected error updating student {StudentId}", student.Id);
        throw;
    }
}
```

## ViewModel Integration

```csharp
public partial class IncidentReportViewModel : ObservableObject
{
    private readonly IIncidentReportFirestoreService _incidentReportService;

    [ObservableProperty]
    private DateTime? incidentDateTime;

    public async Task SubmitReportAsync()
    {
        var report = new IncidentReport
        {
            // ... other properties
        };

        // Use helper property for DateTime conversion
        if (IncidentDateTime.HasValue)
        {
            report.IncidentDateTimeAsDateTime = IncidentDateTime;
        }

        var reportId = await _incidentReportService.AddAsync(report);
        // Handle result...
    }
}
```