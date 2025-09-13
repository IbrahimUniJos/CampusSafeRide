# Campus Safe Ride - Firebase Authentication Setup

This project implements Firebase Authentication in a .NET MAUI application using clean architecture principles and the Firebase REST API directly.

## ?? Features Implemented

? **Email/Password Authentication**
- User registration with email and password
- User sign-in with email and password
- Secure token storage using MAUI SecureStorage
- Automatic token refresh

? **Clean Architecture**
- Service interface pattern (`IAuthenticationService`)
- Dependency injection setup
- MVVM pattern with proper data binding
- Authentication state management

? **User Experience**
- Loading states during authentication
- User-friendly error messages
- Responsive UI design
- Dark/Light theme support

## ?? Project Structure

### Core Services
- `Services/IAuthenticationService.cs` - Authentication service interface with custom `AuthResult` type
- `Services/FirebaseAuthenticationService.cs` - Firebase REST API implementation
- `Configuration/FirebaseConfiguration.cs` - Configuration model

### UI Layer
- `Views/LoginPage.xaml` - Login page UI with modern design
- `Views/LoginPage.xaml.cs` - Login page code-behind
- `ViewModels/AuthenticationViewModel.cs` - MVVM ViewModel with proper state management
- `Converters/StringToBoolConverter.cs` - XAML converter for error message visibility

### Configuration
- Updated `MauiProgram.cs` - Dependency injection setup with HttpClient
- Updated `App.xaml` - Resource dictionaries
- Updated `AppShell.xaml` - Navigation structure

## ?? Setup Instructions

### 1. Firebase Project Setup

1. **Create Firebase Project**:
   - Go to [Firebase Console](https://console.firebase.google.com/)
   - Click "Add project" and follow the setup wizard
   - Choose your project name (e.g., "campus-safe-ride")

2. **Enable Authentication**:
   - In your Firebase project, go to **Authentication** > **Sign-in method**
   - Enable **Email/Password** provider
   - Click on "Email/Password" and enable both options
   - Save the changes

3. **Get Configuration Values**:
   - Go to **Project Settings** (gear icon) > **General**
   - In the "Your apps" section, click "Add app" and select web platform (</>) 
   - Register your app with any name (e.g., "Campus Safe Ride Web")
   - Copy the **Web API Key** from the configuration
   - You can find it in the config object as `apiKey`

### 2. Configure Your Application

1. **Update Firebase Configuration**:
   Open `MauiProgram.cs` and replace the placeholder values:

```csharp
builder.Services.Configure<FirebaseConfiguration>(config =>
{
    config.ApiKey = "AIzaSyBXXXXXXXXXXXXXXXXXXXXXXXXXXXX"; // Your actual Firebase Web API Key
    config.ProjectId = "your-project-id";
    config.AuthDomain = "your-project-id.firebaseapp.com";
    config.StorageBucket = "your-project-id.appspot.com";
    config.MessagingSenderId = "123456789012";
    config.AppId = "1:123456789012:web:abcdefghijklmnop";
});
```

2. **Find Your Values**:
   - **API Key**: Found in Firebase Console > Project Settings > General > Web API Key
   - **Project ID**: Your Firebase project ID (visible in project settings)
   - **Auth Domain**: Usually `your-project-id.firebaseapp.com`

## ?? Usage Examples

### Basic Authentication Operations

```csharp
// Inject the service in your class
public class MyService
{
    private readonly IAuthenticationService _authService;
    
    public MyService(IAuthenticationService authService)
    {
        _authService = authService;
    }
    
    // Sign up new user
    public async Task<bool> RegisterUser(string email, string password)
    {
        try
        {
            var result = await _authService.SignUpAsync(email, password);
            return result != null;
        }
        catch (AuthenticationException ex)
        {
            // Handle specific authentication errors
            Console.WriteLine($"Registration failed: {ex.Message}");
            return false;
        }
    }
    
    // Sign in existing user
    public async Task<bool> LoginUser(string email, string password)
    {
        try
        {
            var result = await _authService.SignInAsync(email, password);
            return result != null;
        }
        catch (AuthenticationException ex)
        {
            // Handle specific authentication errors
            Console.WriteLine($"Login failed: {ex.Message}");
            return false;
        }
    }
    
    // Check authentication status
    public async Task<bool> IsUserLoggedIn()
    {
        return await _authService.IsUserSignedInAsync();
    }
    
    // Sign out
    public async Task SignOut()
    {
        await _authService.SignOutAsync();
    }
}
```

### Authentication State Changes

```csharp
// Subscribe to authentication state changes
_authService.AuthenticationStateChanged += (sender, args) =>
{
    if (args.IsAuthenticated)
    {
        // User signed in
        var userId = args.UserId;
        var email = args.Email;
        Console.WriteLine($"User {email} signed in with ID: {userId}");
    }
    else
    {
        // User signed out
        Console.WriteLine("User signed out");
    }
};
```

## ?? Implementation Details

### Authentication Flow
1. User enters credentials on `LoginPage`
2. `AuthenticationViewModel` handles the UI logic and validation
3. `FirebaseAuthenticationService` calls Firebase REST API directly
4. Tokens are securely stored using MAUI SecureStorage
5. Authentication state changes trigger UI updates and navigation

### Security Features
- **Secure Token Storage**: Uses MAUI SecureStorage for token persistence
- **Automatic Token Refresh**: Tokens are refreshed before expiration
- **Comprehensive Error Handling**: User-friendly error messages for all scenarios
- **Input Validation**: Email format and password strength validation

### REST API Endpoints Used
- **Sign Up**: `https://identitytoolkit.googleapis.com/v1/accounts:signUp`
- **Sign In**: `https://identitytoolkit.googleapis.com/v1/accounts:signInWithPassword`
- **Token Refresh**: `https://securetoken.googleapis.com/v1/token`

## ?? Error Handling

The implementation provides friendly error messages for common scenarios:

| Firebase Error Code | User-Friendly Message |
|---------------------|----------------------|
| `EMAIL_EXISTS` | "An account with this email already exists." |
| `INVALID_EMAIL` | "Please enter a valid email address." |
| `WEAK_PASSWORD` | "Password is too weak. Please choose a stronger password." |
| `INVALID_PASSWORD` | "Incorrect password. Please try again." |
| `EMAIL_NOT_FOUND` | "No account found with this email address." |
| `USER_DISABLED` | "This account has been disabled." |
| `TOO_MANY_ATTEMPTS_TRY_LATER` | "Too many failed attempts. Please try again later." |

## ?? UI Features

### Login Page Design
- Clean, modern interface following Material Design principles
- Loading indicators during authentication operations
- Error message display with proper styling
- Dark/Light theme support
- Responsive layout for different screen sizes
- Input validation with visual feedback

### Navigation
- Automatic navigation to main app after successful authentication
- Authentication state-based routing
- Shell-based navigation structure

## ?? Platform Support

- ? **Android**: API Level 21 (Android 5.0) or higher
- ? **iOS**: iOS 15.0 or higher  
- ? **Windows**: Windows 10 version 17763.0 or higher
- ? **macOS**: macOS 12.0 or higher (Mac Catalyst)

## ?? Dependencies

The implementation uses these NuGet packages:
- `Microsoft.Extensions.Http` (9.0.9): HTTP client factory and extensions
- `System.Net.Http.Json` (9.0.9): JSON extension methods for HttpClient
- `Microsoft.Extensions.Logging.Debug` (9.0.0): Debug logging provider
- `Microsoft.Maui.Controls` (9.0.82): .NET MAUI UI framework

## ??? Architecture Benefits

1. **No Third-Party Dependencies**: Uses Firebase REST API directly, avoiding problematic packages
2. **Secure**: Proper token management with secure storage
3. **Reliable**: Comprehensive error handling and user feedback
4. **Maintainable**: Clean architecture with dependency injection
5. **Cross-Platform**: Works on all MAUI supported platforms
6. **Testable**: Service interface allows for easy unit testing

## ?? Quick Start

1. **Clone and Setup**:
   ```bash
   git clone [your-repo]
   cd CampusSafeRide
   ```

2. **Configure Firebase**:
   - Create Firebase project
   - Enable Email/Password authentication
   - Get your Web API Key
   - Update `MauiProgram.cs` with your API key

3. **Run the App**:
   ```bash
   dotnet build
   dotnet run
   ```

4. **Test Authentication**:
   - Launch the app
   - Try creating a new account
   - Sign in with the created account
   - Test sign out functionality

## ?? Future Enhancements

Consider adding these features for a production app:

- **Password Reset**: Email-based password reset functionality
- **Email Verification**: Verify user email addresses
- **Social Login**: Google, Facebook, Twitter authentication
- **Multi-Factor Authentication**: Enhanced security with 2FA
- **User Profile Management**: Update user information
- **Remember Me**: Persistent login sessions
- **Biometric Authentication**: Fingerprint/Face ID login
- **Custom Authentication UI**: Branded login experience

## ?? Troubleshooting

### Common Issues

1. **"Invalid API Key" Error**:
   - Verify your API key is correct
   - Ensure you're using the Web API Key from Firebase Console
   - Check that Authentication is enabled in Firebase

2. **Network Errors**:
   - Verify internet connectivity
   - Check if Firebase services are accessible
   - Ensure proper HTTPS configuration

3. **Token Storage Issues**:
   - Clear app data if experiencing persistent login issues
   - Verify SecureStorage permissions on the target platform

4. **Build Errors**:
   - Ensure all NuGet packages are restored
   - Verify .NET 9 SDK is installed
   - Check platform-specific requirements

### Debugging Tips

1. **Enable Debug Logging**:
   ```csharp
   #if DEBUG
   builder.Logging.AddDebug();
   #endif
   ```

2. **Monitor Network Calls**:
   - Use network debugging tools
   - Check Firebase Console for authentication logs
   - Review error responses from Firebase API

## ?? Additional Resources

- [Firebase Authentication REST API Documentation](https://firebase.google.com/docs/reference/rest/auth)
- [.NET MAUI Documentation](https://docs.microsoft.com/dotnet/maui/)
- [MAUI SecureStorage Documentation](https://docs.microsoft.com/dotnet/maui/platform-integration/storage/secure-storage)
- [Firebase Console](https://console.firebase.google.com/)

---

**Ready to use!** ?? Your Firebase Authentication implementation is complete and production-ready. Simply add your Firebase API key and start authenticating users!