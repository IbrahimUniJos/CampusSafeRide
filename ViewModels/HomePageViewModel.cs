using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CampusSafeRide.Services;
using CampusSafeRide.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Graphics;

namespace CampusSafeRide.ViewModels;

public partial class HomePageViewModel : ObservableObject
{
    private readonly IUserRoleService _userRoleService;
    private readonly IAuthenticationService _authService;
    private readonly ILogger<HomePageViewModel> _logger;
    private readonly IServiceProvider _serviceProvider;

    [ObservableProperty]
    private UserRole? currentUserRole;

    [ObservableProperty]
    private bool isLoading = true;

    [ObservableProperty]
    private string errorMessage = string.Empty;

    [ObservableProperty]
    private bool isStudent = false;

    [ObservableProperty]
    private bool isDriver = false;

    [ObservableProperty]
    private bool isAdministrator = false;

    [ObservableProperty]
    private StudentHomePageViewModel? studentViewModel;

    [ObservableProperty]
    private DriverHomePageViewModel? driverViewModel;

    [ObservableProperty]
    private string pageTitle = "Campus Safe Ride";

    [ObservableProperty]
    private Color titleColor = Colors.Gray;

    public HomePageViewModel(
        IUserRoleService userRoleService,
        IAuthenticationService authService,
        IServiceProvider serviceProvider,
        ILogger<HomePageViewModel> logger)
    {
        _userRoleService = userRoleService;
        _authService = authService;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    [RelayCommand]
    private async Task LoadUserRole()
    {
        IsLoading = true;
        ErrorMessage = string.Empty;

        try
        {
            CurrentUserRole = await _userRoleService.GetCurrentUserRoleAsync();
            
            if (CurrentUserRole == null)
            {
                ErrorMessage = "Unable to determine user role";
                _logger.LogWarning("User role could not be determined");
                return;
            }

            // Set role flags
            IsStudent = CurrentUserRole == UserRole.Student;
            IsDriver = CurrentUserRole == UserRole.Driver;
            IsAdministrator = CurrentUserRole == UserRole.Administrator;

            // Create appropriate child ViewModels and set page title/colors
            switch (CurrentUserRole)
            {
                case UserRole.Student:
                    StudentViewModel = _serviceProvider.GetRequiredService<StudentHomePageViewModel>();
                    PageTitle = "Campus Safe Ride";
                    TitleColor = Color.FromArgb("#2E7D32"); // Green for students
                    break;
                    
                case UserRole.Driver:
                    DriverViewModel = _serviceProvider.GetRequiredService<DriverHomePageViewModel>();
                    PageTitle = "Campus Safe Ride - Driver";
                    TitleColor = Color.FromArgb("#1565C0"); // Blue for drivers
                    break;
                    
                case UserRole.Administrator:
                    PageTitle = "Campus Safe Ride - Admin";
                    TitleColor = Color.FromArgb("#7B1FA2"); // Purple for admin
                    break;
            }

            _logger.LogInformation("User role determined: {UserRole}", CurrentUserRole);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error determining user role");
            ErrorMessage = "An error occurred while loading your information";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task SignOut()
    {
        try
        {
            await _authService.SignOutAsync();
            await Shell.Current.GoToAsync("//login");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error signing out");
            ErrorMessage = "Error signing out";
        }
    }

    /// <summary>
    /// Called when the page appears - triggers loading of user role
    /// </summary>
    public async Task OnAppearingAsync()
    {
        if (IsLoading || CurrentUserRole == null)
        {
            await LoadUserRoleCommand.ExecuteAsync(null);
        }
    }
}