# QR Code Implementation Guide - ZXing.Net.Maui

This document explains the QR code scanning and generation functionality implemented using ZXing.Net.Maui for the Campus Safe Ride project.

## Overview

The QR code system enables:
- **Students (REQ-STU-005, REQ-STU-006)**: Scan driver QR codes to log rides
- **Drivers (REQ-DRV-005, REQ-DRV-006)**: Generate QR codes for passengers to scan
- **Security**: QR codes expire after 30 minutes
- **Validation**: Real-time driver and vehicle verification

## Architecture

### Components

1. **IQRCodeService** - Core service interface for QR operations
2. **QRCodeService** - Implementation with validation and Firestore integration
3. **QRCodeScannerViewModel** - Student scanning functionality
4. **QRCodeGeneratorViewModel** - Driver QR generation
5. **QRCodeScannerPage** - Camera-based scanning UI
6. **QRCodeGeneratorPage** - QR display and management UI

### Data Flow

```mermaid
graph TB
    Driver[Driver] --> Generate[Generate QR Code]
    Generate --> Validate[Validate Driver Status]
    Validate --> Create[Create QR Data]
    Create --> Display[Display QR Code]
    
    Student[Student] --> Scan[Scan QR Code]
    Scan --> Parse[Parse QR Data]
    Parse --> Verify[Verify Driver/Vehicle]
    Verify --> LogRide[Log Ride to Firestore]
```

## QR Code Data Structure

QR codes contain JSON data with the following structure:

```json
{
  "driverId": "DRV001",
  "vehicleId": "KEKE001", 
  "timestamp": "2024-01-15T10:30:00Z",
  "version": "1.0",
  "appName": "CampusSafeRide"
}
```

### Security Features

- **Expiration**: QR codes expire after 30 minutes
- **Driver Validation**: Real-time check of driver status
- **Vehicle Verification**: Ensures vehicle assignment matches
- **Timestamp Verification**: Prevents replay attacks

## Implementation Details

### 1. Driver QR Code Generation (REQ-DRV-005)

```csharp
// In QRCodeGeneratorViewModel
[RelayCommand]
private async Task GenerateQRCode()
{
    var result = await _qrCodeService.GenerateDriverQRCodeAsync(driverId, vehicleId);
    if (result.IsSuccess)
    {
        QrCodeImage = result.QRCodeImage;
        ExpiryTime = result.ExpiryTime;
        // Start expiry timer...
    }
}
```

**Features:**
- Validates driver is active before generation
- Creates time-limited QR codes
- Displays countdown timer
- Automatic expiry handling

### 2. Student QR Code Scanning (REQ-STU-005, REQ-STU-006)

```csharp
// In QRCodeScannerViewModel
private async Task ProcessQRCodeAsync(string qrCodeData)
{
    var scanResult = await _qrCodeService.ParseQRCodeDataAsync(qrCodeData);
    if (scanResult.IsSuccess && !scanResult.IsExpired)
    {
        // Log ride to Firestore
        var ride = new Ride { /* ride details */ };
        await _rideService.AddAsync(ride);
    }
}
```

**Features:**
- Real-time camera scanning
- QR code validation
- Automatic ride logging
- Success/error feedback

### 3. Firestore Integration

```csharp
// QR scanning automatically creates ride records
var ride = new Ride
{
    StudentId = currentUserId,
    StudentMatriculationNumber = student.MatriculationNumber,
    DriverId = scanResult.DriverId,
    DriverName = scanResult.DriverName,
    VehicleId = scanResult.VehicleId,
    QrCodeData = qrCodeData,
    Status = RideStatus.Completed
};

var rideId = await _rideFirestoreService.AddAsync(ride);
```

## User Interface

### QR Code Scanner (Students)

- **Camera View**: Full-screen camera with overlay
- **Scanning Guide**: Visual frame with corner indicators
- **Controls**: Cancel button and flashlight toggle
- **Results**: Success/error overlay with ride details
- **Permissions**: Automatic camera permission request

### QR Code Generator (Drivers)

- **Driver Info**: Display name, ID, and vehicle
- **QR Display**: Large, scannable QR code
- **Status Indicator**: Active/inactive with color coding
- **Timer**: Countdown showing time remaining
- **Controls**: Generate, regenerate, share, deactivate
- **History**: Recent generation activity log

## Usage Scenarios

### Scenario 1: Normal Ride Logging

1. **Driver** opens QR Generator page
2. **Driver** taps "Generate QR Code"
3. **System** validates driver status and creates QR code
4. **Driver** shows QR code to student
5. **Student** opens QR Scanner page
6. **Student** points camera at QR code
7. **System** automatically scans and validates
8. **System** logs ride to Firestore
9. **Student** sees success confirmation

### Scenario 2: Expired QR Code

1. **Student** scans QR code older than 30 minutes
2. **System** detects expiration
3. **Student** sees "QR code expired" message
4. **Student** asks driver to generate new code
5. **Driver** taps "Regenerate QR Code"

### Scenario 3: Inactive Driver

1. **Student** scans QR code from suspended driver
2. **System** validates driver status
3. **Student** sees "Driver account not active" message
4. **Ride logging is prevented**

## Configuration

### Camera Permissions

```xml
<!-- Android -->
<uses-permission android:name="android.permission.CAMERA" />

<!-- iOS -->
<key>NSCameraUsageDescription</key>
<string>This app needs camera access to scan QR codes for ride logging</string>
```

### ZXing.Net.Maui Setup

```csharp
// In MauiProgram.cs
builder
    .UseMauiApp<App>()
    .UseBarcodeReader() // Enable ZXing.Net.Maui
```

### Service Registration

```csharp
// Register QR code services
builder.Services.AddScoped<IQRCodeService, QRCodeService>();
builder.Services.AddTransient<QRCodeScannerViewModel>();
builder.Services.AddTransient<QRCodeGeneratorViewModel>();
```

## Navigation

### Shell Routes

```xml
<ShellContent Route="qr-scanner" 
              ContentTemplate="{DataTemplate local:QRCodeScannerPage}" />
<ShellContent Route="qr-generator" 
              ContentTemplate="{DataTemplate local:QRCodeGeneratorPage}" />
```

### Navigation Commands

```csharp
// Navigate to scanner (for students)
await Shell.Current.GoToAsync("//qr-scanner");

// Navigate to generator (for drivers)  
await Shell.Current.GoToAsync("//qr-generator");
```

## Error Handling

### Common Error Scenarios

1. **Camera Permission Denied**
   - Show permission request dialog
   - Navigate back if denied

2. **Invalid QR Code Format**
   - Display "Invalid QR code" message
   - Allow retry

3. **Network Connectivity Issues**
   - Show "Connection error" message
   - Suggest retry when online

4. **Driver Account Issues**
   - "Driver not found"
   - "Driver account suspended"
   - "Vehicle assignment mismatch"

### Error Recovery

```csharp
try
{
    var result = await _qrCodeService.ParseQRCodeDataAsync(qrCodeData);
    // Handle result...
}
catch (Exception ex)
{
    _logger.LogError(ex, "QR code processing failed");
    ErrorMessage = "An unexpected error occurred. Please try again.";
    ShowResults = true;
}
```

## Testing

### Unit Tests

```csharp
[Test]
public async Task ParseQRCodeDataAsync_ValidData_ReturnsSuccess()
{
    // Arrange
    var qrData = CreateValidQRCodeData();
    
    // Act
    var result = await _qrCodeService.ParseQRCodeDataAsync(qrData);
    
    // Assert
    Assert.IsTrue(result.IsSuccess);
    Assert.AreEqual("DRV001", result.DriverId);
}
```

### Integration Tests

```csharp
[Test]
public async Task ScanAndLogRide_EndToEnd_Success()
{
    // Test complete flow from QR generation to ride logging
}
```

## Performance Considerations

### Camera Optimization

- Start camera only when page is visible
- Stop camera when page disappears
- Handle device rotation properly

### QR Code Generation

- Cache generated images
- Generate codes asynchronously
- Limit concurrent generations

### Memory Management

- Dispose of camera resources
- Clean up timers in ViewModels
- Handle page lifecycle properly

## Troubleshooting

### Common Issues

1. **Camera not working**
   - Check permissions
   - Verify device has camera
   - Test on physical device (not simulator)

2. **QR codes not scanning**
   - Ensure good lighting
   - Check QR code quality
   - Verify camera focus

3. **Permission errors**
   - Check platform-specific permissions
   - Handle permission denial gracefully

### Debug Tips

```csharp
// Enable detailed logging
_logger.LogDebug("QR code data: {QRCodeData}", qrCodeData);
_logger.LogDebug("Parse result: {@Result}", scanResult);
```

## Best Practices

1. **Security**
   - Always validate QR code age
   - Verify driver status in real-time
   - Log all scanning attempts

2. **User Experience**
   - Provide clear visual feedback
   - Handle errors gracefully
   - Show loading states

3. **Performance**
   - Optimize camera startup time
   - Cache frequently used data
   - Handle network failures

4. **Accessibility**
   - Support screen readers
   - Provide alternative input methods
   - Use sufficient color contrast

## Future Enhancements

1. **NFC Support (REQ-DRV-006)**
   - Implement NFC-based ride logging
   - Fallback to QR codes when NFC unavailable

2. **Offline Support**
   - Cache driver data for offline validation
   - Queue rides for sync when online

3. **Advanced Security**
   - Digital signatures for QR codes
   - Biometric verification integration

4. **Analytics**
   - Track scanning success rates
   - Monitor QR code usage patterns
   - Generate driver performance metrics