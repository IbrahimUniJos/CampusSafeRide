using Google.Cloud.Firestore;
using CampusSafeRide.Models.Base;
using CampusSafeRide.Converters;

namespace CampusSafeRide.Models;

/// <summary>
/// Student profile model based on REQ-STU-001 requirements
/// </summary>
[FirestoreData]
public class StudentProfile : BaseFirestoreEntity
{
    [FirestoreProperty("userId")]
    public string? UserId { get; set; }
    
    /// <summary>
    /// Student's complete legal name - Required
    /// </summary>
    [FirestoreProperty("fullName")]
    public string FullName { get; set; } = string.Empty;
    
    /// <summary>
    /// Unique university identifier - Required, Immutable after registration
    /// </summary>
    [FirestoreProperty("matriculationNumber")]
    public string MatriculationNumber { get; set; } = string.Empty;
    
    /// <summary>
    /// Academic department - Required
    /// </summary>
    [FirestoreProperty("department")]
    public string Department { get; set; } = string.Empty;
    
    /// <summary>
    /// Academic faculty - Required
    /// </summary>
    [FirestoreProperty("faculty")]
    public string Faculty { get; set; } = string.Empty;
    
    /// <summary>
    /// Active mobile number - Required
    /// </summary>
    [FirestoreProperty("phoneNumber")]
    public string PhoneNumber { get; set; } = string.Empty;
    
    /// <summary>
    /// Preferably institutional email - Required
    /// </summary>
    [FirestoreProperty("emailAddress")]
    public string EmailAddress { get; set; } = string.Empty;
    
    /// <summary>
    /// Optional profile picture URL/Path
    /// </summary>
    [FirestoreProperty("profilePhotoUrl")]
    public string? ProfilePhotoUrl { get; set; }
    
    /// <summary>
    /// Account status (Active, Suspended, etc.)
    /// </summary>
    [FirestoreProperty("status", ConverterType = typeof(StudentAccountStatusConverter))]
    public StudentAccountStatus Status { get; set; } = StudentAccountStatus.Active;
    
    /// <summary>
    /// Email verification status
    /// </summary>
    [FirestoreProperty("isEmailVerified")]
    public bool IsEmailVerified { get; set; } = false;
    
    /// <summary>
    /// Phone verification status
    /// </summary>
    [FirestoreProperty("isPhoneVerified")]
    public bool IsPhoneVerified { get; set; } = false;
}

/// <summary>
/// Student account status enumeration
/// </summary>
public enum StudentAccountStatus
{
    Active,
    Suspended,
    Pending,
    Disabled
}

/// <summary>
/// Student registration request model
/// </summary>
public class StudentRegistrationRequest
{
    public string FullName { get; set; } = string.Empty;
    public string MatriculationNumber { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Faculty { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string EmailAddress { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string ConfirmPassword { get; set; } = string.Empty;
    public string? ProfilePhotoBase64 { get; set; }
}

/// <summary>
/// University faculties and departments
/// </summary>
public static class UniversityData
{
    public static readonly Dictionary<string, List<string>> FacultiesAndDepartments = new()
    {
        {
            "Faculty of Natural Sciences",
            new List<string>
            {
                "Computer Science",
                "Mathematics",
                "Physics",
                "Chemistry",
                "Biology",
                "Geology",
                "Geography"
            }
        },
        {
            "Faculty of Social Sciences",
            new List<string>
            {
                "Economics",
                "Political Science",
                "Sociology",
                "Psychology",
                "International Relations"
            }
        },
        {
            "Faculty of Arts",
            new List<string>
            {
                "English Language",
                "History",
                "Philosophy",
                "Religious Studies",
                "Fine Arts",
                "Theatre Arts"
            }
        },
        {
            "Faculty of Management Sciences",
            new List<string>
            {
                "Accounting",
                "Business Administration",
                "Banking and Finance",
                "Marketing",
                "Public Administration"
            }
        },
        {
            "Faculty of Engineering",
            new List<string>
            {
                "Civil Engineering",
                "Electrical Engineering",
                "Mechanical Engineering",
                "Chemical Engineering",
                "Computer Engineering"
            }
        },
        {
            "Faculty of Medical Sciences",
            new List<string>
            {
                "Medicine and Surgery",
                "Nursing",
                "Medical Laboratory Science",
                "Anatomy",
                "Physiology",
                "Pharmacology"
            }
        },
        {
            "Faculty of Law",
            new List<string>
            {
                "Law"
            }
        },
        {
            "Faculty of Education",
            new List<string>
            {
                "Educational Foundations",
                "Science Education",
                "Arts Education",
                "Educational Psychology"
            }
        }
    };
    
    public static List<string> GetFaculties() => FacultiesAndDepartments.Keys.ToList();
    
    public static List<string> GetDepartments(string faculty)
    {
        return FacultiesAndDepartments.ContainsKey(faculty) 
            ? FacultiesAndDepartments[faculty] 
            : new List<string>();
    }
}