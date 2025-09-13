using CampusSafeRide.Models;
using CampusSafeRide.Services;
using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;

namespace CampusSafeRide.Services;

/// <summary>
/// Example service showing how to use Firestore services alongside existing services
/// This demonstrates best practices for data validation, error handling, and business logic
/// </summary>
public class StudentRegistrationFirestoreService
{
    private readonly IStudentFirestoreService _studentFirestoreService;
    private readonly ILogger<StudentRegistrationFirestoreService> _logger;

    public StudentRegistrationFirestoreService(
        IStudentFirestoreService studentFirestoreService,
        ILogger<StudentRegistrationFirestoreService> logger)
    {
        _studentFirestoreService = studentFirestoreService;
        _logger = logger;
    }

    /// <summary>
    /// Register a new student with comprehensive validation
    /// </summary>
    public async Task<StudentRegistrationResult> RegisterStudentAsync(StudentRegistrationRequest request)
    {
        var result = new StudentRegistrationResult();

        try
        {
            // Validate the request
            var validationErrors = await ValidateRegistrationRequestAsync(request);
            if (validationErrors.Any())
            {
                result.Errors.AddRange(validationErrors);
                return result;
            }

            // Create student profile from request
            var studentProfile = new StudentProfile
            {
                FullName = request.FullName.Trim(),
                MatriculationNumber = request.MatriculationNumber.Trim().ToUpperInvariant(),
                Department = request.Department.Trim(),
                Faculty = request.Faculty.Trim(),
                PhoneNumber = request.PhoneNumber.Trim(),
                EmailAddress = request.EmailAddress.Trim().ToLowerInvariant(),
                ProfilePhotoUrl = !string.IsNullOrWhiteSpace(request.ProfilePhotoBase64) 
                    ? await SaveProfilePhotoAsync(request.ProfilePhotoBase64) 
                    : null,
                Status = StudentAccountStatus.Active,
                IsEmailVerified = false,
                IsPhoneVerified = false
            };

            // Save to Firestore
            var studentId = await _studentFirestoreService.AddAsync(studentProfile);
            
            result.IsSuccess = true;
            result.UserId = studentId;
            result.Profile = studentProfile;

            _logger.LogInformation("Student registered successfully with ID: {StudentId}", studentId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error registering student: {Email}", request.EmailAddress);
            result.Errors.Add("An unexpected error occurred during registration. Please try again.");
        }

        return result;
    }

    /// <summary>
    /// Update student profile with validation
    /// </summary>
    public async Task<bool> UpdateStudentProfileAsync(string studentId, StudentProfile updatedProfile)
    {
        try
        {
            // Validate that student exists
            var existingStudent = await _studentFirestoreService.GetByIdAsync(studentId);
            if (existingStudent == null)
            {
                _logger.LogWarning("Attempted to update non-existent student: {StudentId}", studentId);
                return false;
            }

            // Validate unique constraints if they're being changed
            if (existingStudent.MatriculationNumber != updatedProfile.MatriculationNumber)
            {
                var isMatricUnique = await _studentFirestoreService.IsMatriculationNumberUniqueAsync(
                    updatedProfile.MatriculationNumber, studentId);
                if (!isMatricUnique)
                {
                    _logger.LogWarning("Attempted to update student with duplicate matriculation number: {MatricNumber}", 
                        updatedProfile.MatriculationNumber);
                    return false;
                }
            }

            if (existingStudent.EmailAddress != updatedProfile.EmailAddress)
            {
                var isEmailUnique = await _studentFirestoreService.IsEmailUniqueAsync(
                    updatedProfile.EmailAddress, studentId);
                if (!isEmailUnique)
                {
                    _logger.LogWarning("Attempted to update student with duplicate email: {Email}", 
                        updatedProfile.EmailAddress);
                    return false;
                }
            }

            // Update the profile
            updatedProfile.Id = studentId;
            var success = await _studentFirestoreService.UpdateAsync(updatedProfile);

            if (success)
            {
                _logger.LogInformation("Student profile updated successfully: {StudentId}", studentId);
            }

            return success;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating student profile: {StudentId}", studentId);
            return false;
        }
    }

    /// <summary>
    /// Get student with rides history
    /// </summary>
    public async Task<StudentWithRidesDto?> GetStudentWithRidesAsync(string studentId)
    {
        try
        {
            var student = await _studentFirestoreService.GetByIdAsync(studentId);
            if (student == null)
                return null;

            // You would inject IRideFirestoreService to get rides
            // For now, this is just an example structure
            return new StudentWithRidesDto
            {
                Student = student,
                TotalRides = 0, // await rideService.GetRideCountByStudentAsync(studentId)
                RecentRides = new List<Ride>() // await rideService.GetByStudentIdAsync(studentId, limit: 5)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting student with rides: {StudentId}", studentId);
            return null;
        }
    }

    private async Task<List<string>> ValidateRegistrationRequestAsync(StudentRegistrationRequest request)
    {
        var errors = new List<string>();

        // Basic validation
        if (string.IsNullOrWhiteSpace(request.FullName))
            errors.Add("Full name is required");

        if (string.IsNullOrWhiteSpace(request.MatriculationNumber))
            errors.Add("Matriculation number is required");

        if (string.IsNullOrWhiteSpace(request.Department))
            errors.Add("Department is required");

        if (string.IsNullOrWhiteSpace(request.Faculty))
            errors.Add("Faculty is required");

        if (string.IsNullOrWhiteSpace(request.PhoneNumber))
            errors.Add("Phone number is required");

        if (string.IsNullOrWhiteSpace(request.EmailAddress))
            errors.Add("Email address is required");

        // Email format validation
        if (!string.IsNullOrWhiteSpace(request.EmailAddress) && 
            !new EmailAddressAttribute().IsValid(request.EmailAddress))
        {
            errors.Add("Invalid email format");
        }

        // Check if matriculation number is unique
        if (!string.IsNullOrWhiteSpace(request.MatriculationNumber))
        {
            var isMatricUnique = await _studentFirestoreService.IsMatriculationNumberUniqueAsync(
                request.MatriculationNumber.Trim().ToUpperInvariant());
            if (!isMatricUnique)
                errors.Add("This matriculation number is already registered");
        }

        // Check if email is unique
        if (!string.IsNullOrWhiteSpace(request.EmailAddress))
        {
            var isEmailUnique = await _studentFirestoreService.IsEmailUniqueAsync(
                request.EmailAddress.Trim().ToLowerInvariant());
            if (!isEmailUnique)
                errors.Add("This email address is already registered");
        }

        // Validate faculty and department combination
        if (!string.IsNullOrWhiteSpace(request.Faculty) && !string.IsNullOrWhiteSpace(request.Department))
        {
            var validDepartments = UniversityData.GetDepartments(request.Faculty);
            if (!validDepartments.Contains(request.Department))
            {
                errors.Add("Invalid department for the selected faculty");
            }
        }

        return errors;
    }

    private async Task<string?> SaveProfilePhotoAsync(string base64Photo)
    {
        try
        {
            // Implementation would depend on your file storage solution
            // This could be Firebase Storage, Azure Blob Storage, etc.
            // For now, return a placeholder
            await Task.Delay(100); // Simulate async operation
            return $"photos/students/{Guid.NewGuid()}.jpg";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving profile photo");
            return null;
        }
    }
}

/// <summary>
/// DTO for student with rides information
/// </summary>
public class StudentWithRidesDto
{
    public StudentProfile Student { get; set; } = new();
    public long TotalRides { get; set; }
    public IEnumerable<Ride> RecentRides { get; set; } = new List<Ride>();
}

///// <summary>
///// Result model for student registration operations
///// </summary>
//public class StudentRegistrationResult
//{
//    public bool IsSuccess { get; set; }
//    public string? UserId { get; set; }
//    public List<string> Errors { get; set; } = new();
//    public StudentProfile? Profile { get; set; }
//}