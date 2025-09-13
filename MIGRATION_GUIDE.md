# Converting Existing Services to Use Firestore

Due to the introduction of Firestore with Timestamp types, existing services need to be updated. Here are the key changes needed:

## Common Conversion Patterns

### 1. DateTime.UtcNow ? Timestamp.GetCurrentTimestamp()

**Before:**
```csharp
CreatedAt = DateTime.UtcNow,
UpdatedAt = DateTime.UtcNow,
```

**After:**
```csharp
// The BaseFirestoreEntity automatically sets these in the constructor
// Or explicitly:
CreatedAt = Timestamp.GetCurrentTimestamp(),
UpdatedAt = Timestamp.GetCurrentTimestamp(),
```

### 2. DateTime? ? Timestamp?

**Before:**
```csharp
LicenseExpiryDate = request.LicenseExpiryDate,
```

**After:**
```csharp
LicenseExpiryDate = request.LicenseExpiryDate.HasValue 
    ? Timestamp.FromDateTime(request.LicenseExpiryDate.Value.ToUniversalTime()) 
    : null,
```

### 3. Using Extension Methods (Recommended)

Add this using statement to your service files:
```csharp
using CampusSafeRide.Extensions;
```

Then use the extension methods:
```csharp
// Instead of Timestamp.FromDateTime(dateTime.ToUniversalTime())
LicenseExpiryDate = request.LicenseExpiryDate.ToFirestoreTimestamp(),

// Instead of DateTime.UtcNow
UpdatedAt = TimestampExtensions.UtcNowAsTimestamp(),
```

## Quick Fixes for Current Errors

### In StudentService.cs:
```csharp
// Replace DateTime.UtcNow with Timestamp.GetCurrentTimestamp()
CreatedAt = Timestamp.GetCurrentTimestamp(),
UpdatedAt = Timestamp.GetCurrentTimestamp(),

// For updates:
profile.UpdatedAt = Timestamp.GetCurrentTimestamp();
```

### In DriverService.cs:
```csharp
// For license expiry date conversion:
LicenseExpiryDate = request.LicenseExpiryDate?.ToFirestoreTimestamp(),

// Replace DateTime.UtcNow:
CreatedAt = Timestamp.GetCurrentTimestamp(),
UpdatedAt = Timestamp.GetCurrentTimestamp(),
```

### In RideService.cs:
```csharp
// Replace DateTime.UtcNow:
Timestamp = Timestamp.GetCurrentTimestamp(),
```

### In IncidentReportService.cs:
```csharp
// For nullable comparisons, convert to same type:
IncidentDateTime = request.IncidentDateTime?.ToFirestoreTimestamp() ?? ride.Timestamp,

// Replace DateTime.UtcNow:
ReportedAt = Timestamp.GetCurrentTimestamp(),
UpdatedAt = Timestamp.GetCurrentTimestamp()
```

## Alternative Approach: Use Helper Properties

In your ViewModels and existing services, you can use the helper properties from the models:

```csharp
// Instead of working with Timestamp directly
var ride = new Ride();
ride.TimestampAsDateTime = DateTime.Now; // Uses helper property

// For incident reports
var report = new IncidentReport();
report.IncidentDateTimeAsDateTime = DateTime.Now; // Uses helper property
report.ReportedAtAsDateTime = DateTime.Now;
```

## Migration Strategy

1. **Update one service at a time** to avoid too many compilation errors
2. **Use the new Firestore services** (`IStudentFirestoreService`, etc.) for new code
3. **Gradually migrate** existing services to use Firestore
4. **Keep existing HTTP-based services** for backward compatibility during transition

## Example: Updated Service Method

```csharp
public async Task<DriverRegistrationResult> RegisterDriverAsync(DriverRegistrationRequest request)
{
    // Create using helper properties for easier DateTime handling
    var driverProfile = new DriverProfile
    {
        FullName = request.FullName.Trim(),
        DriverId = request.DriverId.Trim(),
        EmailAddress = request.EmailAddress.Trim().ToLowerInvariant(),
        Status = DriverAccountStatus.Pending
        // CreatedAt and UpdatedAt are set automatically by BaseFirestoreEntity
    };

    // Use helper property for license expiry
    if (request.LicenseExpiryDate.HasValue)
    {
        driverProfile.LicenseExpiryDateAsDateTime = request.LicenseExpiryDate;
    }

    // Save using Firestore service
    var driverId = await _driverFirestoreService.AddAsync(driverProfile);
    
    return new DriverRegistrationResult
    {
        IsSuccess = !string.IsNullOrEmpty(driverId),
        UserId = driverId,
        Profile = driverProfile
    };
}
```