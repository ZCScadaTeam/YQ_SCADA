// ReSharper disable CheckNamespace


using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using DiskSortMachine.APP.Views.AA_Main;
using DiskSortMachine.APP.Views.MainCurveView;
using ZC.IOC;

namespace DiskSortMachine.APP.Views;

public partial class MainWindowViewModel : ViewModelBase
{
	[ObservableProperty] private Control? _view;

	[Inject]
	public void Initialize(SortMainView view)
	{
		View = view;
	}
}