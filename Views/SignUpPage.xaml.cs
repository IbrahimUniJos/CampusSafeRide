using CampusSafeRide.ViewModels;

namespace CampusSafeRide.Views;

public partial class SignUpPage : ContentPage
{
    public SignUpPage(AuthenticationViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    private async void OnStudentRegistrationClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//student-registration");
    }

    private async void OnDriverRegistrationClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//driver-registration");
    }

    private async void OnSignInTapped(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//login");
    }

    private async void OnContactSupportClicked(object sender, EventArgs e)
    {
        await DisplayAlert("Contact Support", 
            "For administrator access, please contact:\n\nIT Support: support@unijos.edu.ng\nPhone: +234-xxx-xxx-xxxx\n\nUniversity Transport Unit: transport@unijos.edu.ng", 
            "OK");
    }
}