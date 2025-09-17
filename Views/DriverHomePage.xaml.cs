using CampusSafeRide.ViewModels;

namespace CampusSafeRide.Views;

public partial class DriverHomePage : ContentPage
{
    public DriverHomePage(DriverHomePageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        
        if (BindingContext is DriverHomePageViewModel viewModel)
        {
            await viewModel.LoadDriverDataCommand.ExecuteAsync(null);
        }
    }
}