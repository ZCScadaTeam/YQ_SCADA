using Avalonia.Controls;
using Avalonia.Interactivity;

namespace DiskSortMachine.APP.Views;

public partial class AboutUsPage : UserControl
{
	public AboutUsPage()
	{
		InitializeComponent();
	}

	protected override void OnLoaded(RoutedEventArgs e)
	{
		base.OnLoaded(e);
		if (DataContext is AboutUsPageViewModel vm)
		{
			var launcher = TopLevel.GetTopLevel(this)?.Launcher;
			vm.Launcher = launcher;
		}
	}
}