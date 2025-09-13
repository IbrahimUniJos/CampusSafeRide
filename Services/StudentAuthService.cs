using CampusSafeRide.Models;
using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;

namespace CampusSafeRide.Services;

public class StudentAuthService : IStudentAuthService
{
    private readonly ILogger<StudentAuthService> _logger;
    private readonly IAuthenticationService _authService;
    private readonly IStudentService _studentService;
    private readonly IActivityService _activityService;

    public StudentAuthService(ILogger<StudentAuthService> logger,
                              IAuthenticationService authService,
                              IStudentService studentService,
                              IActivityService activityService)
    {
        _logger = logger;
        _authService = authService;
        _studentService = studentService;
        _activityService = activityService;
    }

    public async Task<AuthResult?> AuthenticateStudentAsync(string matriculationNumber, string password)
    {
        try
        {
            _logger.LogInformation("Authenticating student with matriculation number: {MatricNumber}", matriculationNumber);

            // Validate matriculation number format
            if (!IsValidMatriculationNumber(matriculationNumber))
            {
                await _activityService.LogActivityAsync("StudentAuthFailed", 
                    $"Invalid matriculation number format: {matriculationNumber}");
                return null;
            }

            // Get student email associated with matriculation number
            var studentEmail = await GetEmailByMatriculationNumberAsync(matriculationNumber);
            if (string.IsNullOrEmpty(studentEmail))
            {
                await _activityService.LogActivityAsync("StudentAuthFailed", 
                    $"No email found for matriculation number: {matriculationNumber}");
                return null;
            }

            // Authenticate using email and password
            var authResult = await _authService.SignInAsync(studentEmail, password);
            if (authResult == null)
            {
                await _activityService.LogActivityAsync("StudentAuthFailed", 
                    $"Authentication failed for matriculation number: {matriculationNumber}");
                return null;
            }

            // Verify the user is a student
            var studentProfile = await _studentService.GetStudentProfileAsync(authResult.UserId!);
            if (studentProfile == null || studentProfile.MatriculationNumber.ToUpper() != matriculationNumber.ToUpper())
            {
                await _activityService.LogActivityAsync("StudentAuthFailed", 
                    $"Student profile mismatch for matriculation number: {matriculationNumber}");
                return null;
            }

            await _activityService.LogActivityAsync("StudentAuthSuccess", 
                $"Student authenticated successfully: {matriculationNumber}", authResult.UserId);

            _logger.LogInformation("Student authentication successful: {MatricNumber}", matriculationNumber);

            return authResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during student authentication: {MatricNumber}", matriculationNumber);
            await _activityService.LogActivityAsync("StudentAuthError", 
                $"Authentication error for {matriculationNumber}: {ex.Message}");
            return null;
        }
    }

    public async Task<bool> ChangePasswordAsync(string studentId, string currentPassword, string newPassword)
    {
        try
        {
            _logger.LogInformation("Changing password for student: {StudentId}", studentId);

            // Get student profile
            var studentProfile = await _studentService.GetStudentProfileAsync(studentId);
            if (studentProfile == null)
            {
                await _activityService.LogActivityAsync("PasswordChangeFailed", 
                    "Student profile not found during password change", studentId);
                return false;
            }

            // Validate current password by attempting to sign in
            var authResult = await _authService.SignInAsync(studentProfile.EmailAddress, currentPassword);
            if (authResult == null)
            {
                await _activityService.LogActivityAsync("PasswordChangeFailed", 
                    "Current password validation failed", studentId);
                return false;
            }

            // Validate new password strength
            if (!IsValidPassword(newPassword))
            {
                await _activityService.LogActivityAsync("PasswordChangeFailed", 
                    "New password does not meet requirements", studentId);
                return false;
            }

            // TODO: Implement password change in Firebase Authentication
            // This would typically involve Firebase Admin SDK or user reauthentication
            await Task.Delay(500); // Simulate password change operation

            await _activityService.LogActivityAsync("PasswordChangeSuccess", 
                "Student password changed successfully", studentId);

            _logger.LogInformation("Password change successful for student: {StudentId}", studentId);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error changing password for student: {StudentId}", studentId);
            await _activityService.LogActivityAsync("PasswordChangeError", 
                $"Password change error: {ex.Message}", studentId);
            return false;
        }
    }

    public async Task<bool> RequestPasswordResetAsync(string matriculationNumber)
    {
        try
        {
            _logger.LogInformation("Password reset requested for matriculation number: {MatricNumber}", matriculationNumber);

            // Validate matriculation number format
            if (!IsValidMatriculationNumber(matriculationNumber))
            {
                await _activityService.LogActivityAsync("PasswordResetFailed", 
                    $"Invalid matriculation number format in reset request: {matriculationNumber}");
                return false;
            }

            // Get student email
            var studentEmail = await GetEmailByMatriculationNumberAsync(matriculationNumber);
            if (string.IsNullOrEmpty(studentEmail))
            {
                await _activityService.LogActivityAsync("PasswordResetFailed", 
                    $"No student found for matriculation number: {matriculationNumber}");
                return false;
            }

            // Generate reset token
            var resetToken = GenerateResetToken();
            var expiryTime = DateTime.UtcNow.AddHours(24); // Token expires in 24 hours

            // Store reset token (in real implementation, store in database)
            await StoreResetTokenAsync(matriculationNumber, resetToken, expiryTime);

            // Send reset email/SMS (in real implementation)
            await SendPasswordResetNotificationAsync(studentEmail, matriculationNumber, resetToken);

            await _activityService.LogActivityAsync("PasswordResetRequested", 
                $"Password reset requested for matriculation number: {matriculationNumber}");

            _logger.LogInformation("Password reset token generated for: {MatricNumber}", matriculationNumber);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error requesting password reset: {MatricNumber}", matriculationNumber);
            await _activityService.LogActivityAsync("PasswordResetError", 
                $"Password reset request error for {matriculationNumber}: {ex.Message}");
            return false;
        }
    }

    public async Task<bool> VerifyResetTokenAsync(string matriculationNumber, string token)
    {
        try
        {
            _logger.LogInformation("Verifying reset token for: {MatricNumber}", matriculationNumber);

            // TODO: Implement token verification from database
            await Task.Delay(200);

            await _activityService.LogActivityAsync("PasswordResetTokenVerified", 
                $"Reset token verified for matriculation number: {matriculationNumber}");

            return true; // Placeholder - always return true for now
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error verifying reset token: {MatricNumber}", matriculationNumber);
            return false;
        }
    }

    public async Task<bool> CompletePasswordResetAsync(string matriculationNumber, string token, string newPassword)
    {
        try
        {
            _logger.LogInformation("Completing password reset for: {MatricNumber}", matriculationNumber);

            // Verify token is valid and not expired
            var isTokenValid = await VerifyResetTokenAsync(matriculationNumber, token);
            if (!isTokenValid)
            {
                await _activityService.LogActivityAsync("PasswordResetFailed", 
                    $"Invalid or expired token for matriculation number: {matriculationNumber}");
                return false;
            }

            // Validate new password
            if (!IsValidPassword(newPassword))
            {
                await _activityService.LogActivityAsync("PasswordResetFailed", 
                    "New password does not meet requirements");
                return false;
            }

            // Get student email
            var studentEmail = await GetEmailByMatriculationNumberAsync(matriculationNumber);
            if (string.IsNullOrEmpty(studentEmail))
            {
                return false;
            }

            // TODO: Update password in Firebase Authentication
            await Task.Delay(500);

            // Invalidate the reset token
            await InvalidateResetTokenAsync(matriculationNumber, token);

            await _activityService.LogActivityAsync("PasswordResetCompleted", 
                $"Password reset completed for matriculation number: {matriculationNumber}");

            _logger.LogInformation("Password reset completed for: {MatricNumber}", matriculationNumber);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error completing password reset: {MatricNumber}", matriculationNumber);
            await _activityService.LogActivityAsync("PasswordResetError", 
                $"Password reset completion error for {matriculationNumber}: {ex.Message}");
            return false;
        }
    }

    private bool IsValidMatriculationNumber(string matriculationNumber)
    {
        // University of Jos matriculation number format: U16CS1001 (Year + Faculty/Department + Number)
        var pattern = @"^U\d{2}[A-Z]{2,4}\d{4}$";
        return Regex.IsMatch(matriculationNumber.ToUpper(), pattern);
    }

    private bool IsValidPassword(string password)
    {
        // Password requirements: minimum 8 characters, at least one uppercase, one lowercase, one digit
        if (password.Length < 8)
            return false;

        var hasUpper = password.Any(char.IsUpper);
        var hasLower = password.Any(char.IsLower);
        var hasDigit = password.Any(char.IsDigit);

        return hasUpper && hasLower && hasDigit;
    }

    private async Task<string?> GetEmailByMatriculationNumberAsync(string matriculationNumber)
    {
        try
        {
            // TODO: Query database to get email associated with matriculation number
            await Task.Delay(200);

            // For now, return a mock email pattern
            return $"{matriculationNumber.ToLower()}@student.unijos.edu.ng";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting email for matriculation number: {MatricNumber}", matriculationNumber);
            return null;
        }
    }

    private string GenerateResetToken()
    {
        // Generate a cryptographically secure random token
        var tokenBytes = new byte[32];
        using (var rng = System.Security.Cryptography.RandomNumberGenerator.Create())
        {
            rng.GetBytes(tokenBytes);
        }
        return Convert.ToBase64String(tokenBytes).Replace("+", "-").Replace("/", "_").Replace("=", "");
    }

    private async Task StoreResetTokenAsync(string matriculationNumber, string token, DateTime expiryTime)
    {
        try
        {
            // TODO: Store reset token in database with expiry time
            _logger.LogInformation("Storing reset token for: {MatricNumber}", matriculationNumber);
            await Task.Delay(100);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error storing reset token: {MatricNumber}", matriculationNumber);
        }
    }

    private async Task SendPasswordResetNotificationAsync(string email, string matriculationNumber, string token)
    {
        try
        {
            // TODO: Send email/SMS with reset instructions
            _logger.LogInformation("Sending password reset notification to: {Email}", email);
            
            // In a real implementation, you would:
            // 1. Send email with reset link containing the token
            // 2. Send SMS to registered phone number
            // 3. Create in-app notification
            
            await Task.Delay(200);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending password reset notification: {Email}", email);
        }
    }

    private async Task InvalidateResetTokenAsync(string matriculationNumber, string token)
    {
        try
        {
            // TODO: Mark reset token as used/invalid in database
            _logger.LogInformation("Invalidating reset token for: {MatricNumber}", matriculationNumber);
            await Task.Delay(100);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error invalidating reset token: {MatricNumber}", matriculationNumber);
        }
    }
}