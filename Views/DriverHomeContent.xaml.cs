using CampusSafeRide.ViewModels;

namespace CampusSafeRide.Views;

public partial class DriverHomeContent : ContentView
{
    public DriverHomeContent()
    {
        InitializeComponent();
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        
        // Auto-load data when binding context is set
        if (BindingContext is DriverHomePageViewModel viewModel)
        {
            _ = Task.Run(async () => await viewModel.LoadDriverDataCommand.ExecuteAsync(null));
        }
    }
}