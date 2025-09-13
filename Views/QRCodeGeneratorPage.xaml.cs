using CampusSafeRide.ViewModels;

namespace CampusSafeRide.Views;

public partial class QRCodeGeneratorPage : ContentPage
{
    private QRCodeGeneratorViewModel _viewModel;

    public QRCodeGeneratorPage(QRCodeGeneratorViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        
        // Clean up timer when page is closed
        _viewModel?.Dispose();
    }
}