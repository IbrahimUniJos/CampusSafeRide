using CampusSafeRide.ViewModels;
using ZXing.Net.Maui;

namespace CampusSafeRide.Views;

public partial class QRCodeScannerPage : ContentPage
{
    private QRCodeScannerViewModel _viewModel;

    public QRCodeScannerPage(QRCodeScannerViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
        
        // Set the camera view reference in the view model
        _viewModel.CameraView = CameraView;
    }

    private async void OnBarcodesDetected(object sender, BarcodeDetectionEventArgs e)
    {
        // Call the method directly instead of using the command
        await _viewModel.ProcessBarcodeDetectionAsync(e);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        
        // Request camera permission
        var status = await Permissions.RequestAsync<Permissions.Camera>();
        if (status != PermissionStatus.Granted)
        {
            await DisplayAlert("Permission Required", 
                "Camera permission is required to scan QR codes.", 
                "OK");
            await Shell.Current.GoToAsync("..");
        }
    }
}