using CampusSafeRide.ViewModels;

namespace CampusSafeRide.Views;

public partial class LoginPage : ContentPage
{
    public LoginPage(AuthenticationViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    private async void OnCreateAccountTapped(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//signup");
    }

    private async void OnForgotPasswordTapped(object sender, EventArgs e)
    {
        // TODO: Implement forgot password functionality
        await DisplayAlert("Forgot Password", "Forgot password functionality will be implemented soon.", "OK");
    }
}