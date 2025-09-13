using CampusSafeRide.Models;
using Microsoft.Extensions.Logging;

namespace CampusSafeRide.Services;

public class ActivityService : IActivityService
{
    private readonly ILogger<ActivityService> _logger;
    private readonly IAuthenticationService _authService;

    public ActivityService(ILogger<ActivityService> logger, IAuthenticationService authService)
    {
        _logger = logger;
        _authService = authService;
    }

    public async Task LogActivityAsync(UserActivity activity)
    {
        try
        {
            // Add device and IP information
            activity.DeviceInfo = DeviceInfo.Current.Name;
            activity.IpAddress = await GetCurrentIpAddressAsync();

            _logger.LogInformation("Logging activity: {ActivityType} for user {UserId}", 
                activity.ActivityType, activity.UserId);

            // TODO: Store to Firestore or analytics service
            await Task.Delay(100); // Simulate storage operation

            _logger.LogDebug("Activity logged: {Activity}", System.Text.Json.JsonSerializer.Serialize(activity));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error logging activity: {ActivityType}", activity.ActivityType);
        }
    }

    public async Task LogActivityAsync(string activityType, string description, string? userId = null)
    {
        try
        {
            // Auto-detect current user if not provided
            if (string.IsNullOrEmpty(userId))
            {
                userId = await _authService.GetCurrentUserIdAsync();
            }

            var activity = new UserActivity
            {
                UserId = userId ?? "Anonymous",
                ActivityType = activityType,
                Description = description,
                Timestamp = DateTime.UtcNow
            };

            await LogActivityAsync(activity);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error logging activity: {ActivityType}", activityType);
        }
    }

    public async Task<List<UserActivity>> GetUserActivitiesAsync(string userId, int limit = 50)
    {
        try
        {
            _logger.LogInformation("Fetching activities for user: {UserId}", userId);

            // TODO: Implement Firestore query
            await Task.Delay(200);

            // Return mock data for now
            return new List<UserActivity>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching user activities for: {UserId}", userId);
            return new List<UserActivity>();
        }
    }

    public async Task<List<UserActivity>> GetRecentActivitiesAsync(int limit = 100)
    {
        try
        {
            _logger.LogInformation("Fetching recent activities");

            // TODO: Implement Firestore query
            await Task.Delay(200);

            // Return mock data for now
            return new List<UserActivity>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching recent activities");
            return new List<UserActivity>();
        }
    }

    private async Task<string?> GetCurrentIpAddressAsync()
    {
        try
        {
            // Simple IP detection - in production, you might want a more sophisticated approach
            using var client = new HttpClient();
            client.Timeout = TimeSpan.FromSeconds(5);
            var response = await client.GetStringAsync("https://api.ipify.org");
            return response.Trim();
        }
        catch
        {
            return "Unknown";
        }
    }
}