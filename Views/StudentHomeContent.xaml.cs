using CampusSafeRide.ViewModels;

namespace CampusSafeRide.Views;

public partial class StudentHomeContent : ContentView
{
    public StudentHomeContent()
    {
        InitializeComponent();
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        
        // Auto-load data when binding context is set
        if (BindingContext is StudentHomePageViewModel viewModel)
        {
            _ = Task.Run(async () => await viewModel.LoadStudentDataCommand.ExecuteAsync(null));
        }
    }
}