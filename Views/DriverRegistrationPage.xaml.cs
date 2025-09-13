using CampusSafeRide.ViewModels;

namespace CampusSafeRide.Views;

public partial class DriverRegistrationPage : ContentPage
{
    public DriverRegistrationPage(DriverRegistrationViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}