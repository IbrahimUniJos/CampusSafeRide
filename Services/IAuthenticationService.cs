namespace CampusSafeRide.Services;

public interface IAuthenticationService
{
    Task<AuthResult?> SignInAsync(string email, string password);
    Task<AuthResult?> SignUpAsync(string email, string password);
    Task SignOutAsync();
    Task<string?> GetCurrentUserIdAsync();
    Task<bool> IsUserSignedInAsync();
    Task<AuthResult?> RefreshTokenAsync();
    event EventHandler<AuthenticationStateChangedEventArgs> AuthenticationStateChanged;
}

public class AuthResult
{
    public string? UserId { get; set; }
    public string? Email { get; set; }
    public string? IdToken { get; set; }
    public string? RefreshToken { get; set; }
    public DateTime ExpiresAt { get; set; }
}

public class AuthenticationStateChangedEventArgs : EventArgs
{
    public bool IsAuthenticated { get; set; }
    public string? UserId { get; set; }
    public string? Email { get; set; }
}