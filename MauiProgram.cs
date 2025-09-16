using CampusSafeRide.Configuration;
using CampusSafeRide.Extensions;
using CampusSafeRide.Services;
using CampusSafeRide.Services.Interfaces;
using CampusSafeRide.ViewModels;
using CampusSafeRide.Views;
using Google.Api;
using Google.Apis.Auth.OAuth2;
using Google.Cloud.Firestore;
using Microsoft.Extensions.Logging;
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




            //builder.Services.AddFirestoreDb(service =>
            //{
            //    var filestream = FileSystem.OpenAppPackageFileAsync("firebase-adminsdk.json").GetAwaiter().GetResult();
            //    var reader = new StreamReader(filestream);
            //    var jsonCredentials = reader.ReadToEnd();

            //    service.ProjectId = "campussaferideunijos";
            //    service.JsonCredentials = jsonCredentials;
            //});

            // Register FirestoreDb singleton using bundled service account credentials.
            builder.Services.AddSingleton(provider =>
            {
                using var stream = FileSystem.OpenAppPackageFileAsync("firebase-adminsdk.json").GetAwaiter().GetResult();
                var credential = GoogleCredential.FromStream(stream);
                return new FirestoreDbBuilder
                {
                    ProjectId = "campussaferide-c53ad",
                    Credential = credential
                }.Build();
            });

    




        // Register HttpClient
        builder.Services.AddHttpClient<AuthenticationService>();
            builder.Services.AddHttpClient<StudentService>();
            builder.Services.AddHttpClient<DriverService>();
            builder.Services.AddHttpClient<RideService>();
            builder.Services.AddHttpClient<IncidentReportService>();

            builder.Services.AddTransient<IRideFirestoreService, RideFirestoreService>();
            builder.Services.AddTransient<IIncidentReportFirestoreService, IncidentReportFirestoreService>();

            // Register core services
            builder.Services.AddTransient<IAuthenticationService, AuthenticationService>();
            builder.Services.AddTransient<IActivityService, ActivityService>();

            // Register QR code service
            builder.Services.AddTransient<IQRCodeService, QRCodeService>();

            // Register student services
            builder.Services.AddTransient<IStudentService, StudentService>();
            builder.Services.AddTransient<IRideService, RideService>();
            builder.Services.AddTransient<IIncidentReportService, IncidentReportService>();

            // Register driver services
            builder.Services.AddTransient<IDriverService, DriverService>();
            
            // Register ViewModels
            builder.Services.AddTransient<AuthenticationViewModel>();
            builder.Services.AddTransient<MainPageViewModel>();
            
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
