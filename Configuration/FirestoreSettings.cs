using Google.Cloud.Firestore;
using Google.Api.Gax.ResourceNames;
using Google.Apis.Auth.OAuth2;
using System.Text;

namespace CampusSafeRide.Configuration;

/// <summary>
/// Firestore configuration settings
/// </summary>
public class FirestoreSettings
{
    /// <summary>
    /// Google Cloud Project ID
    /// </summary>
    public string ProjectId { get; set; } = string.Empty;

    /// <summary>
    /// Path to the service account key file (optional for local development)
    /// </summary>
    public string? ServiceAccountKeyPath { get; set; }

    /// <summary>
    /// Name of the credentials file in the app package (e.g., "google-services.json")
    /// </summary>
    public string? CredentialsFileName { get; set; }

    /// <summary>
    /// Collection names for different entities
    /// </summary>
    public CollectionNames Collections { get; set; } = new();

    /// <summary>
    /// Whether to use the emulator for local development
    /// </summary>
    public bool UseEmulator { get; set; } = false;

    /// <summary>
    /// Emulator host (default: localhost:8080)
    /// </summary>
    public string EmulatorHost { get; set; } = "localhost:8080";
}

/// <summary>
/// Collection names for Firestore collections
/// </summary>
public class CollectionNames
{
    public string Students { get; set; } = "students";
    public string Drivers { get; set; } = "drivers";
    public string Rides { get; set; } = "rides";
    public string IncidentReports { get; set; } = "incident_reports";
    public string UserActivities { get; set; } = "user_activities";
    public string QrCodes { get; set; } = "qr_codes";
    public string Notifications { get; set; } = "notifications";
}

/// <summary>
/// Firestore configuration helper
/// </summary>
public static class FirestoreConfiguration
{
    /// <summary>
    /// Creates FirestoreDb instance based on configuration
    /// </summary>
    public static FirestoreDb CreateFirestoreDb(FirestoreSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.ProjectId))
            throw new ArgumentException("ProjectId is required", nameof(settings));

        var firestoreDbBuilder = new FirestoreDbBuilder
        {
            ProjectId = settings.ProjectId
        };

        // Use emulator for local development
        if (settings.UseEmulator)
        {
            Environment.SetEnvironmentVariable("FIRESTORE_EMULATOR_HOST", settings.EmulatorHost);
            return firestoreDbBuilder.Build();
        }

        // Use embedded credentials file from app package
        if (!string.IsNullOrWhiteSpace(settings.CredentialsFileName))
        {
            try
            {
                using var stream = FileSystem.OpenAppPackageFileAsync(settings.CredentialsFileName).GetAwaiter().GetResult();
                using var reader = new StreamReader(stream);
                var jsonCredentials = reader.ReadToEnd();
                
                if (!string.IsNullOrWhiteSpace(jsonCredentials))
                {
                    var credential = GoogleCredential.FromJson(jsonCredentials);
                    firestoreDbBuilder.Credential = credential;
                }
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Failed to load credentials from app package file '{settings.CredentialsFileName}': {ex.Message}", ex);
            }
        }
        // Use service account key file if provided (fallback)
        else if (!string.IsNullOrWhiteSpace(settings.ServiceAccountKeyPath) && File.Exists(settings.ServiceAccountKeyPath))
        {
            firestoreDbBuilder.CredentialsPath = settings.ServiceAccountKeyPath;
        }

        return firestoreDbBuilder.Build();
    }

    /// <summary>
    /// Creates FirestoreDb instance using embedded credentials file
    /// </summary>
    public static async Task<FirestoreDb> CreateFirestoreDbAsync(FirestoreSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.ProjectId))
            throw new ArgumentException("ProjectId is required", nameof(settings));

        var firestoreDbBuilder = new FirestoreDbBuilder
        {
            ProjectId = settings.ProjectId
        };

        // Use emulator for local development
        if (settings.UseEmulator)
        {
            Environment.SetEnvironmentVariable("FIRESTORE_EMULATOR_HOST", settings.EmulatorHost);
            return firestoreDbBuilder.Build();
        }

        // Use embedded credentials file from app package
        if (!string.IsNullOrWhiteSpace(settings.CredentialsFileName))
        {
            try
            {
                using var stream = await FileSystem.OpenAppPackageFileAsync(settings.CredentialsFileName);
                using var reader = new StreamReader(stream);
                var jsonCredentials = await reader.ReadToEndAsync();
                
                if (!string.IsNullOrWhiteSpace(jsonCredentials))
                {
                    var credential = GoogleCredential.FromJson(jsonCredentials);
                    firestoreDbBuilder.Credential = credential;
                }
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Failed to load credentials from app package file '{settings.CredentialsFileName}': {ex.Message}", ex);
            }
        }
        // Use service account key file if provided (fallback)
        else if (!string.IsNullOrWhiteSpace(settings.ServiceAccountKeyPath) && File.Exists(settings.ServiceAccountKeyPath))
        {
            firestoreDbBuilder.CredentialsPath = settings.ServiceAccountKeyPath;
        }

        return firestoreDbBuilder.Build();
    }

    /// <summary>
    /// Gets default Firestore settings for development
    /// </summary>
    public static FirestoreSettings GetDefaultSettings()
    {
        return new FirestoreSettings
        {
            ProjectId = "campus-safe-ride-dev", // Change this to your project ID
            UseEmulator = false, // Set to false for production
            CredentialsFileName = "google-services.json", // Default credentials file name
            Collections = new CollectionNames()
        };
    }
}