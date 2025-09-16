namespace CampusSafeRide.Configuration;

public class FirebaseConfiguration
{
    public const string SectionName = "Firebase";
    
    public string ApiKey { get; set; } = "AIzaSyDIYB2G0ymj-OseYhYd1p8nnpeCy6VbW48";
    public string ProjectId { get; set; } = "campussaferide-c53ad";
    public string AuthDomain { get; set; } = "campussaferide-c53ad.firebaseapp.com";
    public string StorageBucket { get; set; } = "campussaferide-c53ad.firebasestorage.app";
    public string MessagingSenderId { get; set; } = string.Empty;
    public string AppId { get; set; } = "1:716331768071:android:26f2fe43ef29899ba54da2";
}