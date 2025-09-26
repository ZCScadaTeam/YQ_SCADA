using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Irihi.Avalonia.Shared.Contracts;

// ReSharper disable CheckNamespace
namespace DiskSortMachine.APP.Views;

public partial class SplashWindowViewModel : ViewModelBase, IDialogContext
{
	[ObservableProperty] private double _progress;
	private Random _r = new();

	public SplashWindowViewModel()
	{
		DispatcherTimer.Run(OnUpdate, TimeSpan.FromMilliseconds(30), DispatcherPriority.Default);
	}

	public void Close()
	{
		RequestClose?.Invoke(this, false);
	}

	public event EventHandler<object?>? RequestClose;

	private bool OnUpdate()
	{
		Progress += 10 * _r.NextDouble();
		if (Progress <= 100)
		{
			return true;
		}
		else
		{
			while (App.Core.ServiceStatus.IsRunning == false)
				Thread.Sleep(100);
			RequestClose?.Invoke(this, true);
			return false;
		}
	}
}