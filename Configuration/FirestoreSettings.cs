using Google.Cloud.Firestore;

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
        }

        // Use service account key if provided
        if (!string.IsNullOrWhiteSpace(settings.ServiceAccountKeyPath) && File.Exists(settings.ServiceAccountKeyPath))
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
            UseEmulator = true, // Set to false for production
            Collections = new CollectionNames()
        };
    }
}