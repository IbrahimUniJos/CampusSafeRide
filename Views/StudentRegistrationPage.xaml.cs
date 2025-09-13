using CampusSafeRide.ViewModels;

namespace CampusSafeRide.Views;

public partial class StudentRegistrationPage : ContentPage
{
    public StudentRegistrationPage(StudentRegistrationViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}