using Microsoft.Extensions.Logging;
using CampusSafeRide.Services;
using CampusSafeRide.Services.Interfaces;
using CampusSafeRide.ViewModels;
using CampusSafeRide.Views;
using CampusSafeRide.Configuration;
using CampusSafeRide.Extensions;
using ZXing.Net.Maui.Controls;


namespace CampusSafeRide
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseBarcodeReader() // Add ZXing.Net.Maui support
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            // Configure Firebase settings
            builder.Services.Configure<FirebaseConfiguration>(config =>
            {
                config.ApiKey = "AIzaSyCZV7KF8QhXEBxKFz3Jo7PfYHrraRM-pT8"; // Replace with your actual Firebase API key
                config.ProjectId = "campussaferideunijos";
                config.AuthDomain = "campussaferideunijos.firebaseapp.com";
                config.StorageBucket = "campussaferideunijos.appspot.com";
                config.MessagingSenderId = "123456789012";
                config.AppId = "1:123456789012:web:abcdefghijklmnop";
            });

            // Configure Firestore settings
            var firestoreSettings = new FirestoreSettings
            {
                ProjectId = "campussaferideunijos", // Use the same project ID as Firebase
                UseEmulator = false, // Set to false for production
                CredentialsFileName = "google-services.json", // Embedded credentials file
                Collections = new CollectionNames
                {
                    Students = "students",
                    Drivers = "drivers", 
                    Rides = "rides",
                    IncidentReports = "incident_reports",
                    UserActivities = "user_activities"
                }
            };

            // Add Firestore services
            builder.Services.AddFirestoreServices(firestoreSettings);

            // Register HttpClient
            builder.Services.AddHttpClient<FirebaseAuthenticationService>();
            builder.Services.AddHttpClient<StudentService>();
            builder.Services.AddHttpClient<DriverService>();
            builder.Services.AddHttpClient<RideService>();
            builder.Services.AddHttpClient<IncidentReportService>();

            // Register core services
            builder.Services.AddSingleton<IAuthenticationService, FirebaseAuthenticationService>();
            builder.Services.AddSingleton<IActivityService, ActivityService>();

            // Register QR code service
            builder.Services.AddScoped<IQRCodeService, QRCodeService>();

            // Register student services
            builder.Services.AddSingleton<IStudentService, StudentService>();
            builder.Services.AddSingleton<IStudentAuthService, StudentAuthService>();
            builder.Services.AddSingleton<IRideService, RideService>();
            builder.Services.AddSingleton<IIncidentReportService, IncidentReportService>();

            // Register driver services
            builder.Services.AddSingleton<IDriverService, DriverService>();
            
            // Register ViewModels
            builder.Services.AddSingleton<AuthenticationViewModel>();
            builder.Services.AddSingleton<MainPageViewModel>();
            
            // Registration ViewModels (Transient for fresh state)
            builder.Services.AddTransient<StudentRegistrationViewModel>();
            builder.Services.AddTransient<DriverRegistrationViewModel>();
            
            // Student functionality ViewModels
            builder.Services.AddTransient<RideViewModel>();
            builder.Services.AddTransient<IncidentReportViewModel>();
            
            // QR Code ViewModels
            builder.Services.AddTransient<QRCodeScannerViewModel>();
            builder.Services.AddTransient<QRCodeGeneratorViewModel>();
            
            // Register Pages
            builder.Services.AddTransient<LoginPage>();
            builder.Services.AddTransient<SignUpPage>();
            builder.Services.AddTransient<StudentRegistrationPage>();
            builder.Services.AddTransient<DriverRegistrationPage>();
            builder.Services.AddTransient<MainPage>();
            builder.Services.AddTransient<QRCodeScannerPage>();
            builder.Services.AddTransient<QRCodeGeneratorPage>();

#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
