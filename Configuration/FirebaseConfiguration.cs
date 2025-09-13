namespace CampusSafeRide.Configuration;

public class FirebaseConfiguration
{
    public const string SectionName = "Firebase";
    
    public string ApiKey { get; set; } = string.Empty;
    public string ProjectId { get; set; } = string.Empty;
    public string AuthDomain { get; set; } = string.Empty;
    public string StorageBucket { get; set; } = string.Empty;
    public string MessagingSenderId { get; set; } = string.Empty;
    public string AppId { get; set; } = string.Empty;
}