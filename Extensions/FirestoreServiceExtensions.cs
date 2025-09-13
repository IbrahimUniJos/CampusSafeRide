using Google.Cloud.Firestore;
using CampusSafeRide.Configuration;
using CampusSafeRide.Services;
using CampusSafeRide.Services.Interfaces;
using Microsoft.Extensions.Configuration;

namespace CampusSafeRide.Extensions;

/// <summary>
/// Extension methods for registering Firestore services in dependency injection
/// </summary>
public static class FirestoreServiceExtensions
{
    /// <summary>
    /// Registers Firestore services with the specified configuration
    /// </summary>
    public static IServiceCollection AddFirestoreServices(
        this IServiceCollection services, 
        FirestoreSettings settings)
    {
        if (settings == null)
            throw new ArgumentNullException(nameof(settings));

        // Register Firestore settings
        services.AddSingleton(settings);
        services.AddSingleton(settings.Collections);

        // Register FirestoreDb instance
        services.AddSingleton<FirestoreDb>(provider =>
        {
            return FirestoreConfiguration.CreateFirestoreDb(settings);
        });

        // Register repository services with their specific collection names
        services.AddScoped<IStudentFirestoreService>(provider =>
        {
            var firestoreDb = provider.GetRequiredService<FirestoreDb>();
            var collections = provider.GetRequiredService<CollectionNames>();
            return new StudentFirestoreService(firestoreDb, collections.Students);
        });

        services.AddScoped<IDriverFirestoreService>(provider =>
        {
            var firestoreDb = provider.GetRequiredService<FirestoreDb>();
            var collections = provider.GetRequiredService<CollectionNames>();
            return new DriverFirestoreService(firestoreDb, collections.Drivers);
        });

        services.AddScoped<IRideFirestoreService>(provider =>
        {
            var firestoreDb = provider.GetRequiredService<FirestoreDb>();
            var collections = provider.GetRequiredService<CollectionNames>();
            return new RideFirestoreService(firestoreDb, collections.Rides);
        });

        services.AddScoped<IIncidentReportFirestoreService>(provider =>
        {
            var firestoreDb = provider.GetRequiredService<FirestoreDb>();
            var collections = provider.GetRequiredService<CollectionNames>();
            return new IncidentReportFirestoreService(firestoreDb, collections.IncidentReports);
        });

        return services;
    }

    /// <summary>
    /// Registers Firestore services with default development settings
    /// </summary>
    public static IServiceCollection AddFirestoreServices(this IServiceCollection services)
    {
        var defaultSettings = FirestoreConfiguration.GetDefaultSettings();
        return services.AddFirestoreServices(defaultSettings);
    }

    /// <summary>
    /// Registers Firestore services with configuration from appsettings.json
    /// </summary>
    public static IServiceCollection AddFirestoreServices(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        var settings = new FirestoreSettings();
        configuration.GetSection("Firestore").Bind(settings);
        
        // Override with environment variables if present
        var projectId = Environment.GetEnvironmentVariable("GOOGLE_CLOUD_PROJECT");
        if (!string.IsNullOrWhiteSpace(projectId))
        {
            settings.ProjectId = projectId;
        }

        var serviceAccountPath = Environment.GetEnvironmentVariable("GOOGLE_APPLICATION_CREDENTIALS");
        if (!string.IsNullOrWhiteSpace(serviceAccountPath))
        {
            settings.ServiceAccountKeyPath = serviceAccountPath;
        }

        return services.AddFirestoreServices(settings);
    }
}