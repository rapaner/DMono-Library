using Library.ViewModels;

namespace Library.Views;

public partial class SelectAuthorPage : BasePage
{
    private readonly SelectAuthorViewModel _viewModel;

    public SelectAuthorPage(SelectAuthorViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        SafeExecute(async () => await _viewModel.LoadDataCommand.ExecuteAsync(null));
    }
}