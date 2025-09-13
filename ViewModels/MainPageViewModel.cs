using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CampusSafeRide.Services;
using Microsoft.Extensions.Logging;

namespace CampusSafeRide.ViewModels;

public partial class MainPageViewModel : ObservableObject
{
    private readonly IAuthenticationService _authService;
    private readonly ILogger<MainPageViewModel> _logger;

    [ObservableProperty]
    private string welcomeMessage = "Welcome to Campus Safe Ride!";

    [ObservableProperty]
    private string userEmail = "Not signed in";

    [ObservableProperty]
    private bool isSignedIn = false;

    public MainPageViewModel(IAuthenticationService authService, ILogger<MainPageViewModel> logger)
    {
        _authService = authService;
        _logger = logger;
        
        // Subscribe to authentication state changes
        _authService.AuthenticationStateChanged += OnAuthenticationStateChanged;
        
        // Load user info
        _ = Task.Run(async () => await LoadUserInfoAsync());
    }

    [RelayCommand]
    private async Task SignOut()
    {
        try
        {
            await _authService.SignOutAsync();
            _logger.LogInformation("User signed out from main page");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error signing out from main page");
        }
    }

    [RelayCommand]
    private async Task RefreshUserInfo()
    {
        await LoadUserInfoAsync();
    }

    private async Task LoadUserInfoAsync()
    {
        try
        {
            IsSignedIn = await _authService.IsUserSignedInAsync();
            
            if (IsSignedIn)
            {
                // You can extend this to get more user info from your service
                var userId = await _authService.GetCurrentUserIdAsync();
                UserEmail = $"User ID: {userId}";
                WelcomeMessage = "Welcome back to Campus Safe Ride!";
            }
            else
            {
                UserEmail = "Not signed in";
                WelcomeMessage = "Please sign in to continue";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading user info");
            UserEmail = "Error loading user info";
        }
    }

    private void OnAuthenticationStateChanged(object? sender, AuthenticationStateChangedEventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            IsSignedIn = e.IsAuthenticated;
            
            if (e.IsAuthenticated)
            {
                UserEmail = e.Email ?? "Unknown email";
                WelcomeMessage = $"Welcome back, {e.Email?.Split('@')[0]}!";
            }
            else
            {
                UserEmail = "Not signed in";
                WelcomeMessage = "Please sign in to continue";
                
                // Navigate to login when signed out
                await Shell.Current.GoToAsync("//login");
            }
        });
    }
}