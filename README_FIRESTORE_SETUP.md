# Firestore Setup with Embedded Credentials

This guide explains how to set up Firestore in your .NET MAUI application using an embedded `google-services.json` credentials file.

## Overview

The application now supports loading Firestore credentials from an embedded file in the app package, making it easier to deploy without external file dependencies.

## Setup Steps

### 1. Download Service Account Key

1. Go to the [Google Cloud Console](https://console.cloud.google.com/)
2. Select your project (`campussaferideunijos`)
3. Navigate to **IAM & Admin** > **Service Accounts**
4. Select or create a service account with Firestore permissions
5. Click **Keys** > **Add Key** > **Create New Key**
6. Choose **JSON** format and download the file

### 2. Add Credentials File to Project

1. Rename the downloaded file to `google-services.json`
2. Copy it to your project root directory (same level as `MauiProgram.cs`)
3. In Visual Studio, right-click the file and select **Properties**
4. Set **Build Action** to `MauiAsset`
5. This embeds the file in your app package

### 3. Project Configuration

The `MauiProgram.cs` is already configured to use the embedded credentials:

```csharp
var firestoreSettings = new FirestoreSettings
{
    ProjectId = "campussaferideunijos",
    UseEmulator = false, // Production mode
    CredentialsFileName = "google-services.json", // Embedded file
    Collections = new CollectionNames
    {
        Students = "students",
        Drivers = "drivers", 
        Rides = "rides",
        IncidentReports = "incident_reports",
        UserActivities = "user_activities"
    }
};
```

### 4. Service Account Permissions

Ensure your service account has the following roles:
- **Cloud Datastore User** (for read/write operations)
- **Firebase Admin SDK Administrator Service Agent** (for Firebase integration)

## Configuration Options

### Development Mode (Emulator)
```csharp
var firestoreSettings = new FirestoreSettings
{
    ProjectId = "campussaferideunijos",
    UseEmulator = true,
    EmulatorHost = "localhost:8080"
};
```

### Production Mode (Embedded Credentials)
```csharp
var firestoreSettings = new FirestoreSettings
{
    ProjectId = "campussaferideunijos",
    UseEmulator = false,
    CredentialsFileName = "google-services.json"
};
```

### Production Mode (External File Path)
```csharp
var firestoreSettings = new FirestoreSettings
{
    ProjectId = "campussaferideunijos",
    UseEmulator = false,
    ServiceAccountKeyPath = "/path/to/service-account-key.json"
};
```

## How It Works

The `FirestoreServiceExtensions` now includes logic to:

1. Check if emulator mode is enabled
2. If not, look for `CredentialsFileName` and load it from the app package using `FileSystem.OpenAppPackageFileAsync()`
3. Parse the JSON credentials and create a `GoogleCredential` object
4. Configure the `FirestoreDbBuilder` with the credential
5. Fall back to `ServiceAccountKeyPath` if `CredentialsFileName` is not available

## Error Handling

The implementation includes comprehensive error handling:

- Validates that the credentials file exists in the app package
- Provides detailed error messages if file loading fails
- Falls back to alternative authentication methods
- Throws descriptive exceptions for troubleshooting

## Security Considerations

### For Mobile Apps
- The embedded approach is suitable for mobile apps where the credentials are packaged with the app
- Consider the security implications of embedding service account keys
- For highly sensitive applications, consider using Firebase App Check or similar security measures

### For Production
- Use a service account with minimal required permissions
- Regularly rotate service account keys
- Monitor service account usage through Google Cloud Console
- Consider using Workload Identity Federation for enhanced security

## Troubleshooting

### Common Issues

1. **File Not Found Error**
   - Ensure `google-services.json` is in the project root
   - Verify Build Action is set to `MauiAsset`
   - Check that the file name matches exactly in configuration

2. **Authentication Error**
   - Verify the service account has correct permissions
   - Check that the project ID matches your Google Cloud project
   - Ensure the JSON file is valid and not corrupted

3. **Permission Denied**
   - Verify Firestore API is enabled in Google Cloud Console
   - Check service account roles and permissions
   - Ensure the service account is active

### Debug Steps

1. Enable detailed logging to see credential loading process
2. Verify the file can be loaded: `await FileSystem.OpenAppPackageFileAsync("google-services.json")`
3. Check Google Cloud Console for authentication attempts
4. Test with Firestore emulator first to isolate authentication issues

## Migration from Previous Setup

If you were previously using the emulator or external file paths:

1. Download and add the `google-services.json` file as described above
2. Update your configuration to set `UseEmulator = false` and `CredentialsFileName = "google-services.json"`
3. Test the connection before deploying

## Additional Resources

- [Google Cloud Firestore Documentation](https://cloud.google.com/firestore/docs)
- [Service Account Key Management](https://cloud.google.com/iam/docs/service-accounts)
- [.NET MAUI File System](https://docs.microsoft.com/en-us/dotnet/maui/platform-integration/storage/file-system-helpers)