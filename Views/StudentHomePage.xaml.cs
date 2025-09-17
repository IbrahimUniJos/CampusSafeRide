using CampusSafeRide.ViewModels;

namespace CampusSafeRide.Views;

public partial class StudentHomePage : ContentPage
{
    public StudentHomePage(StudentHomePageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        
        if (BindingContext is StudentHomePageViewModel viewModel)
        {
            await viewModel.LoadStudentDataCommand.ExecuteAsync(null);
        }
    }
}