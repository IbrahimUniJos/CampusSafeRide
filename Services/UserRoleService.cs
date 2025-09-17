using Microsoft.Extensions.Logging;
using CampusSafeRide.Models;
using Google.Cloud.Firestore;

namespace CampusSafeRide.Services;

public interface IUserRoleService
{
    Task<UserRole?> GetCurrentUserRoleAsync();
    Task<UserRole?> GetUserRoleAsync(string userId);
    Task<bool> IsStudentAsync(string userId);
    Task<bool> IsDriverAsync(string userId);
    Task<bool> IsAdministratorAsync(string userId);
}

public class UserRoleService : IUserRoleService
{
    private readonly IAuthenticationService _authService;
    private readonly IStudentService _studentService;
    private readonly IDriverService _driverService;
    private readonly FirestoreDb _firestoreDb;
    private readonly ILogger<UserRoleService> _logger;
    
    private const string STUDENTS_COLLECTION = "students";
    private const string DRIVERS_COLLECTION = "drivers";
    private const string ADMINISTRATORS_COLLECTION = "administrators";

    public UserRoleService(
        IAuthenticationService authService,
        IStudentService studentService,
        IDriverService driverService,
        FirestoreDb firestoreDb,
        ILogger<UserRoleService> logger)
    {
        _authService = authService;
        _studentService = studentService;
        _driverService = driverService;
        _firestoreDb = firestoreDb;
        _logger = logger;
    }

    public async Task<UserRole?> GetCurrentUserRoleAsync()
    {
        try
        {
            var userId = await _authService.GetCurrentUserIdAsync();
            if (string.IsNullOrEmpty(userId))
                return null;

            return await GetUserRoleAsync(userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting current user role");
            return null;
        }
    }

    public async Task<UserRole?> GetUserRoleAsync(string userId)
    {
        try
        {
            // Check if user is a student
            if (await IsStudentAsync(userId))
                return UserRole.Student;

            // Check if user is a driver
            if (await IsDriverAsync(userId))
                return UserRole.Driver;

            // Check if user is an administrator
            if (await IsAdministratorAsync(userId))
                return UserRole.Administrator;

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error determining user role for user: {UserId}", userId);
            return null;
        }
    }

    public async Task<bool> IsStudentAsync(string userId)
    {
        try
        {
            var studentProfile = await _studentService.GetStudentProfileAsync(userId);
            return studentProfile != null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking if user is student: {UserId}", userId);
            return false;
        }
    }

    public async Task<bool> IsDriverAsync(string userId)
    {
        try
        {
            var driverProfile = await _driverService.GetDriverProfileAsync(userId);
            return driverProfile != null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking if user is driver: {UserId}", userId);
            return false;
        }
    }

    public async Task<bool> IsAdministratorAsync(string userId)
    {
        try
        {
            // Direct Firestore query for administrators
            var docRef = _firestoreDb.Collection(ADMINISTRATORS_COLLECTION).Document(userId);
            var snapshot = await docRef.GetSnapshotAsync();
            return snapshot.Exists;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking if user is administrator: {UserId}", userId);
            return false;
        }
    }
}

public enum UserRole
{
    Student,
    Driver,
    Administrator
}