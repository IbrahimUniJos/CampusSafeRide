using System.Text.Json;
using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using CampusSafeRide.Configuration;

namespace CampusSafeRide.Services;

public class FirebaseAuthenticationService : IAuthenticationService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<FirebaseAuthenticationService> _logger;
    private readonly FirebaseConfiguration _config;
    private AuthResult? _currentUser;

    public event EventHandler<AuthenticationStateChangedEventArgs>? AuthenticationStateChanged;

    public FirebaseAuthenticationService(
        HttpClient httpClient,
        ILogger<FirebaseAuthenticationService> logger,
        IOptions<FirebaseConfiguration> config)
    {
        _httpClient = httpClient;
        _logger = logger;
        _config = config.Value;
        
        _logger.LogInformation("Firebase Authentication Service initialized");
    }

    public async Task<AuthResult?> SignInAsync(string email, string password)
    {
        try
        {
            _logger.LogInformation("Attempting to sign in user with email: {Email}", email);

            var request = new
            {
                email = email,
                password = password,
                returnSecureToken = true
            };

            var response = await _httpClient.PostAsJsonAsync(
                $"https://identitytoolkit.googleapis.com/v1/accounts:signInWithPassword?key={_config.ApiKey}",
                request);

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var authResponse = JsonSerializer.Deserialize<FirebaseAuthResponse>(content, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (authResponse != null)
                {
                    _currentUser = new AuthResult
                    {
                        UserId = authResponse.LocalId,
                        Email = authResponse.Email,
                        IdToken = authResponse.IdToken,
                        RefreshToken = authResponse.RefreshToken,
                        ExpiresAt = DateTime.UtcNow.AddSeconds(int.Parse(authResponse.ExpiresIn ?? "3600"))
                    };

                    // Store tokens securely
                    await SecureStorage.SetAsync("firebase_id_token", _currentUser.IdToken);
                    await SecureStorage.SetAsync("firebase_refresh_token", _currentUser.RefreshToken);
                    await SecureStorage.SetAsync("firebase_user_id", _currentUser.UserId);
                    await SecureStorage.SetAsync("firebase_email", _currentUser.Email);

                    NotifyAuthStateChanged(true);
                    _logger.LogInformation("Successfully signed in user: {UserId}", _currentUser.UserId);
                    return _currentUser;
                }
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                var errorResponse = JsonSerializer.Deserialize<FirebaseErrorResponse>(errorContent, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                var errorMessage = GetFriendlyErrorMessage(errorResponse?.Error?.Message ?? "UNKNOWN_ERROR");
                throw new AuthenticationException($"Sign in failed: {errorMessage}");
            }

            return null;
        }
        catch (AuthenticationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during sign in");
            throw new AuthenticationException("An unexpected error occurred during sign in", ex);
        }
    }

    public async Task<AuthResult?> SignUpAsync(string email, string password)
    {
        try
        {
            _logger.LogInformation("Attempting to create new user with email: {Email}", email);

            var request = new
            {
                email,
                password,
                returnSecureToken = true
            };

            var response = await _httpClient.PostAsJsonAsync(
                $"https://identitytoolkit.googleapis.com/v1/accounts:signUp?key={_config.ApiKey}",
                request);

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var authResponse = JsonSerializer.Deserialize<FirebaseAuthResponse>(content, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (authResponse != null)
                {
                    _currentUser = new AuthResult
                    {
                        UserId = authResponse.LocalId,
                        Email = authResponse.Email,
                        IdToken = authResponse.IdToken,
                        RefreshToken = authResponse.RefreshToken,
                        ExpiresAt = DateTime.UtcNow.AddSeconds(int.Parse(authResponse.ExpiresIn ?? "3600"))
                    };

                    // Store tokens securely
                    await SecureStorage.SetAsync("firebase_id_token", _currentUser.IdToken);
                    await SecureStorage.SetAsync("firebase_refresh_token", _currentUser.RefreshToken);
                    await SecureStorage.SetAsync("firebase_user_id", _currentUser.UserId);
                    await SecureStorage.SetAsync("firebase_email", _currentUser.Email);

                    NotifyAuthStateChanged(true);
                    _logger.LogInformation("Successfully created user: {UserId}", _currentUser.UserId);
                    return _currentUser;
                }
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                var errorResponse = JsonSerializer.Deserialize<FirebaseErrorResponse>(errorContent, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                var errorMessage = GetFriendlyErrorMessage(errorResponse?.Error?.Message ?? "UNKNOWN_ERROR");
                throw new AuthenticationException($"Sign up failed: {errorMessage}");
            }

            return null;
        }
        catch (AuthenticationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during sign up");
            throw new AuthenticationException("An unexpected error occurred during sign up", ex);
        }
    }

    public async Task SignOutAsync()
    {
        try
        {
            _logger.LogInformation("Signing out current user");

            _currentUser = null;

            // Clear stored tokens
            SecureStorage.Remove("firebase_id_token");
            SecureStorage.Remove("firebase_refresh_token");
            SecureStorage.Remove("firebase_user_id");
            SecureStorage.Remove("firebase_email");

            NotifyAuthStateChanged(false);
            _logger.LogInformation("Successfully signed out user");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during sign out");
            throw;
        }
    }

    public async Task<string?> GetCurrentUserIdAsync()
    {
        try
        {
            if (_currentUser?.UserId != null)
            {
                return _currentUser.UserId;
            }

            // Try to restore from stored token
            var storedUserId = await SecureStorage.GetAsync("firebase_user_id");
            var storedToken = await SecureStorage.GetAsync("firebase_id_token");
            
            if (!string.IsNullOrEmpty(storedUserId) && !string.IsNullOrEmpty(storedToken))
            {
                // Check if token needs refresh
                if (_currentUser == null || _currentUser.ExpiresAt <= DateTime.UtcNow)
                {
                    var refreshed = await RefreshTokenAsync();
                    return refreshed?.UserId;
                }
                
                return storedUserId;
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting current user ID");
            return null;
        }
    }

    public async Task<bool> IsUserSignedInAsync()
    {
        var userId = await GetCurrentUserIdAsync();
        return !string.IsNullOrEmpty(userId);
    }

    public async Task<AuthResult?> RefreshTokenAsync()
    {
        try
        {
            var refreshToken = await SecureStorage.GetAsync("firebase_refresh_token");
            if (string.IsNullOrEmpty(refreshToken))
            {
                return null;
            }

            _logger.LogInformation("Refreshing authentication token");

            var request = new
            {
                grant_type = "refresh_token",
                refresh_token = refreshToken
            };

            var response = await _httpClient.PostAsJsonAsync(
                $"https://securetoken.googleapis.com/v1/token?key={_config.ApiKey}",
                request);

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var refreshResponse = JsonSerializer.Deserialize<FirebaseRefreshResponse>(content, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (refreshResponse != null)
                {
                    _currentUser = new AuthResult
                    {
                        UserId = refreshResponse.UserId,
                        Email = await SecureStorage.GetAsync("firebase_email"),
                        IdToken = refreshResponse.IdToken,
                        RefreshToken = refreshResponse.RefreshToken,
                        ExpiresAt = DateTime.UtcNow.AddSeconds(int.Parse(refreshResponse.ExpiresIn ?? "3600"))
                    };

                    // Update stored tokens
                    await SecureStorage.SetAsync("firebase_id_token", _currentUser.IdToken);
                    await SecureStorage.SetAsync("firebase_refresh_token", _currentUser.RefreshToken);

                    _logger.LogInformation("Successfully refreshed authentication token");
                    return _currentUser;
                }
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error refreshing authentication token");
            return null;
        }
    }

    private void NotifyAuthStateChanged(bool isAuthenticated)
    {
        var args = new AuthenticationStateChangedEventArgs
        {
            IsAuthenticated = isAuthenticated,
            UserId = _currentUser?.UserId,
            Email = _currentUser?.Email
        };

        AuthenticationStateChanged?.Invoke(this, args);
        _logger.LogInformation("Authentication state changed. Authenticated: {IsAuthenticated}", args.IsAuthenticated);
    }

    private static string GetFriendlyErrorMessage(string errorCode)
    {
        return errorCode switch
        {
            "EMAIL_EXISTS" => "An account with this email already exists.",
            "INVALID_EMAIL" => "Please enter a valid email address.",
            "WEAK_PASSWORD" => "Password is too weak. Please choose a stronger password.",
            "INVALID_PASSWORD" => "Incorrect password. Please try again.",
            "EMAIL_NOT_FOUND" => "No account found with this email address.",
            "USER_DISABLED" => "This account has been disabled.",
            "TOO_MANY_ATTEMPTS_TRY_LATER" => "Too many failed attempts. Please try again later.",
            "NETWORK_REQUEST_FAILED" => "Network error. Please check your connection and try again.",
            _ => "Authentication failed. Please try again."
        };
    }
}

// Response models for Firebase REST API
internal class FirebaseAuthResponse
{
    public string? IdToken { get; set; }
    public string? RefreshToken { get; set; }
    public string? ExpiresIn { get; set; }
    public string? LocalId { get; set; }
    public string? Email { get; set; }
    public bool? Registered { get; set; }
}

internal class FirebaseRefreshResponse
{
    public string? IdToken { get; set; }
    public string? RefreshToken { get; set; }
    public string? ExpiresIn { get; set; }
    public string? UserId { get; set; }
}

internal class FirebaseErrorResponse
{
    public FirebaseError? Error { get; set; }
}

internal class FirebaseError
{
    public int Code { get; set; }
    public string? Message { get; set; }
    public object[]? Errors { get; set; }
}

public class AuthenticationException : Exception
{
    public AuthenticationException(string message) : base(message) { }
    public AuthenticationException(string message, Exception innerException) : base(message, innerException) { }
}