using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CampusSafeRide.Services;
using CampusSafeRide.Exceptions;
using Microsoft.Extensions.Logging;

namespace CampusSafeRide.ViewModels;

public partial class AuthenticationViewModel : ObservableObject
{
    private readonly IAuthenticationService _authService;
    private readonly IStudentService _studentService;
    private readonly IDriverService _driverService;
    private readonly IUserRoleService _userRoleService;
    private readonly IActivityService _activityService;
    private readonly ILogger<AuthenticationViewModel> _logger;

    [ObservableProperty]
    private string email = string.Empty;

    [ObservableProperty]
    private string matriculationNumber = string.Empty;

    [ObservableProperty]
    private string password = string.Empty;

    [ObservableProperty]
    private bool isLoading = false;

    [ObservableProperty]
    private string errorMessage = string.Empty;

    [ObservableProperty]
    private bool isSignedIn = false;

    [ObservableProperty]
    private bool useMatriculationLogin = true; // Default to matriculation number login for students

    [ObservableProperty]
    private string loginMethod = "Student Login";

    public AuthenticationViewModel(
        IAuthenticationService authService, 
        IStudentService studentService,
        IDriverService driverService,
        IUserRoleService userRoleService,
        IActivityService activityService,
        ILogger<AuthenticationViewModel> logger)
    {
        _authService = authService;
        _studentService = studentService;
        _driverService = driverService;
        _userRoleService = userRoleService;
        _activityService = activityService;
        _logger = logger;
        
        // Subscribe to authentication state changes
        _authService.AuthenticationStateChanged += OnAuthenticationStateChanged;
        
        // Check initial authentication state
        _ = Task.Run(async () => await CheckAuthenticationStateAsync());
    }

    [RelayCommand(CanExecute = nameof(CanExecuteAuthCommand))]
    private async Task SignIn()
    {
        IsLoading = true;
        ErrorMessage = string.Empty;

        try
        {
            AuthResult? result = null;

            if (UseMatriculationLogin)
            {
                // Student login with matriculation number - REQ-STU-002
                if (string.IsNullOrWhiteSpace(MatriculationNumber) || string.IsNullOrWhiteSpace(Password))
                {
                    ErrorMessage = "Please enter both matriculation number and password.";
                    return;
                }

                await _activityService.LogActivityAsync("StudentLoginAttempt", 
                    $"Student login attempt with matriculation number: {MatriculationNumber}");

                result = await _studentService.AuthenticateStudentAsync(MatriculationNumber, Password);
                if (result != null)
                {
                    _logger.LogInformation("Student signed in successfully with matriculation number: {MatricNumber}", MatriculationNumber);
                    await _activityService.LogActivityAsync("StudentLoginSuccess", 
                        $"Student login successful: {MatriculationNumber}", result.UserId);
                }
                else
                {
                    await _activityService.LogActivityAsync("StudentLoginFailed", 
                        $"Student login failed for matriculation number: {MatriculationNumber}");
                }
            }
            else
            {
                // Email/password login for drivers and admins
                if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
                {
                    ErrorMessage = "Please enter both email and password.";
                    return;
                }

                // First, try driver authentication
                var emailParts = Email.Split('@');
                if (emailParts.Length == 2)
                {
                    var localPart = emailParts[0];
                    // Check if email looks like a driver ID pattern
                    if (localPart.ToUpper().Contains("DRV") || localPart.ToUpper().StartsWith("UNIJOS-DRV"))
                    {
                        await _activityService.LogActivityAsync("DriverLoginAttempt", 
                            $"Driver login attempt: {Email}");

                        result = await _driverService.AuthenticateDriverAsync(localPart, Password);
                        if (result != null)
                        {
                            _logger.LogInformation("Driver signed in successfully: {Email}", Email);
                            await _activityService.LogActivityAsync("DriverLoginSuccess", 
                                $"Driver login successful: {Email}", result.UserId);
                        }
                        else
                        {
                            await _activityService.LogActivityAsync("DriverLoginFailed", 
                                $"Driver login failed: {Email}");
                        }
                    }
                }

                // If driver auth failed or not a driver email, try regular email auth
                if (result == null)
                {
                    await _activityService.LogActivityAsync("EmailLoginAttempt", 
                        $"Email login attempt: {Email}");

                    result = await _authService.SignInAsync(Email, Password);
                    if (result != null)
                    {
                        _logger.LogInformation("User signed in successfully with email: {Email}", Email);
                        await _activityService.LogActivityAsync("EmailLoginSuccess", 
                            $"Email login successful: {Email}", result.UserId);
                    }
                    else
                    {
                        await _activityService.LogActivityAsync("EmailLoginFailed", 
                            $"Email login failed: {Email}");
                    }
                }
            }

            if (result != null)
            {
                // Navigate to the role-specific homepage
                await Shell.Current.GoToAsync("//main");
            }
            else
            {
                ErrorMessage = UseMatriculationLogin 
                    ? "Invalid matriculation number or password. Please check your credentials and try again."
                    : "Invalid email or password. Please check your credentials and try again.";
            }
        }
        catch (AuthenticationException ex)
        {
            ErrorMessage = ex.Message;
            _logger.LogError(ex, "Authentication failed");
        }
        catch (Exception ex)
        {
            ErrorMessage = "An unexpected error occurred. Please try again.";
            _logger.LogError(ex, "Unexpected error during sign in");
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanExecuteAuthCommand))]
    private async Task SignUp()
    {
        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "Please enter both email and password.";
            return;
        }

        if (Password.Length < 6)
        {
            ErrorMessage = "Password must be at least 6 characters long.";
            return;
        }

        IsLoading = true;
        ErrorMessage = string.Empty;

        try
        {
            var result = await _authService.SignUpAsync(Email, Password);
            if (result != null)
            {
                _logger.LogInformation("User signed up successfully");
                await Shell.Current.GoToAsync("//main");
            }
        }
        catch (AuthenticationException ex)
        {
            ErrorMessage = ex.Message;
            _logger.LogError(ex, "Sign up failed");
        }
        catch (Exception ex)
        {
            ErrorMessage = "An unexpected error occurred. Please try again.";
            _logger.LogError(ex, "Unexpected error during sign up");
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanSignOut))]
    private async Task SignOut()
    {
        IsLoading = true;
        ErrorMessage = string.Empty;

        try
        {
            await _authService.SignOutAsync();
            await _activityService.LogActivityAsync("UserSignOut", "User signed out successfully");
            _logger.LogInformation("User signed out successfully");
            await Shell.Current.GoToAsync("//login");
        }
        catch (Exception ex)
        {
            ErrorMessage = "An error occurred while signing out.";
            _logger.LogError(ex, "Sign out failed");
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void ToggleLoginMethod(object? parameter = null)
    {
        if (parameter is string value && bool.TryParse(value, out bool useMatriculation))
        {
            UseMatriculationLogin = useMatriculation;
        }
        else if (parameter is bool boolValue)
        {
            UseMatriculationLogin = boolValue;
        }
        else
        {
            // Default behavior - toggle
            UseMatriculationLogin = !UseMatriculationLogin;
        }
        
        LoginMethod = UseMatriculationLogin ? "Student Login" : "Staff/Driver Login";
        ErrorMessage = string.Empty;

        // Clear fields when switching
        Email = string.Empty;
        MatriculationNumber = string.Empty;
        Password = string.Empty;

        _logger.LogInformation("Login method toggled to: {Method}", LoginMethod);
    }

    [RelayCommand]
    private async Task ForgotPassword()
    {
        try
        {
            if (UseMatriculationLogin)
            {
                if (string.IsNullOrWhiteSpace(MatriculationNumber))
                {
                    ErrorMessage = "Please enter your matriculation number.";
                    return;
                }

                IsLoading = true;
                var success = await _studentService.RequestPasswordResetAsync(MatriculationNumber);
                
                if (success)
                {
                    await Shell.Current.DisplayAlert("Password Reset", 
                        "Password reset instructions have been sent to your registered email address.", "OK");
                    await _activityService.LogActivityAsync("PasswordResetRequested", 
                        $"Password reset requested for matriculation number: {MatriculationNumber}");
                }
                else
                {
                    ErrorMessage = "Unable to process password reset. Please check your matriculation number.";
                }
            }
            else
            {
                if (string.IsNullOrWhiteSpace(Email))
                {
                    ErrorMessage = "Please enter your email address.";
                    return;
                }

                // TODO: Implement email-based password reset for staff/drivers
                await Shell.Current.DisplayAlert("Password Reset", 
                    "Password reset functionality for staff/drivers will be implemented soon. Please contact IT support.", "OK");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during password reset");
            ErrorMessage = "An error occurred while processing password reset.";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private bool CanExecuteAuthCommand()
    {
        if (UseMatriculationLogin)
        {
            return !IsLoading && !string.IsNullOrWhiteSpace(MatriculationNumber) && !string.IsNullOrWhiteSpace(Password);
        }
        else
        {
            return !IsLoading && !string.IsNullOrWhiteSpace(Email) && !string.IsNullOrWhiteSpace(Password);
        }
    }

    private bool CanSignOut()
    {
        return IsSignedIn && !IsLoading;
    }

    private async Task CheckAuthenticationStateAsync()
    {
        try
        {
            IsSignedIn = await _authService.IsUserSignedInAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking authentication state");
        }
    }

    private void OnAuthenticationStateChanged(object? sender, AuthenticationStateChangedEventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            IsSignedIn = e.IsAuthenticated;
        });
    }

    partial void OnMatriculationNumberChanged(string value)
    {
        SignInCommand.NotifyCanExecuteChanged();
        SignUpCommand.NotifyCanExecuteChanged();
    }

    partial void OnEmailChanged(string value)
    {
        SignInCommand.NotifyCanExecuteChanged();
        SignUpCommand.NotifyCanExecuteChanged();
    }

    partial void OnPasswordChanged(string value)
    {
        SignInCommand.NotifyCanExecuteChanged();
        SignUpCommand.NotifyCanExecuteChanged();
    }

    partial void OnIsLoadingChanged(bool value)
    {
        SignInCommand.NotifyCanExecuteChanged();
        SignUpCommand.NotifyCanExecuteChanged();
        SignOutCommand.NotifyCanExecuteChanged();
    }

    partial void OnIsSignedInChanged(bool value)
    {
        SignOutCommand.NotifyCanExecuteChanged();
    }
}