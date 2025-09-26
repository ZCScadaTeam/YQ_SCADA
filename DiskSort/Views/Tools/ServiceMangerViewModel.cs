using System.Collections.ObjectModel;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSortMachine.APP.Tools;
using INET.Tools;
using ZC.IOC;
using ZC.TaskService;


// ReSharper disable once CheckNamespace
namespace DiskSortMachine.APP.Views;

public partial class ServiceInfo : ObservableObject
{
	[ObservableProperty] private TaskServiceDispatchStatus _dispatchStatus;
	[ObservableProperty] private string? _errorMessage;
	[ObservableProperty] private string _name;
	[ObservableProperty] private IBrush _rowColor = Brushes.Transparent;
	[ObservableProperty] private TaskServiceLifeTimeStatus _serviceLifeTimeStatus;
	public int UiVersion { get; set; }
}

public partial class ServiceMangerViewModel : ViewModelBase
{
	[ObservableProperty] private ObservableDictionary<string, ServiceInfo> _serviceInfos = new(t => t.Name);
	[ObservableProperty] private ObservableCollection<ServiceInfo> _serviceInfos2 = new();
	public required ITaskServiceManager ServiceManager { get; init; }
	[Inject(Name = "@SERV-M.UI")] public required AppLogger Logger { get; init; }

	public IDisposable? ReflushUiTask { get; set; }
	public DateTime UiReflushTime { get; set; }

	public bool IsDesignTimeInitialized { get; set; }

	public int UiVersion { get; set; }

	public void OnDesignTime()
	{
		ServiceInfos.Add(new ServiceInfo()
		{
			Name = "Test1",
			DispatchStatus = new TaskServiceDispatchStatus(),
			ServiceLifeTimeStatus = new TaskServiceLifeTimeStatus(),
			ErrorMessage = "Test",
			RowColor = new SolidColorBrush(Colors.Red),
		});
		ServiceInfos.Add(new ServiceInfo()
		{
			Name = "Test2",
			DispatchStatus = new TaskServiceDispatchStatus(),
			ServiceLifeTimeStatus = new TaskServiceLifeTimeStatus(),
			ErrorMessage = "Test2",
			RowColor = new SolidColorBrush(Colors.Blue),
		});
		ServiceInfos.Add(new ServiceInfo()
		{
			Name = "Test3",
			DispatchStatus = new TaskServiceDispatchStatus(),
			ServiceLifeTimeStatus = new TaskServiceLifeTimeStatus(),
			ErrorMessage = "Test3",
			RowColor = new SolidColorBrush(Colors.Blue),
		});
	}

	[RelayCommand]
	private void OnUiReflush()
	{
		if (Design.IsDesignMode && IsDesignTimeInitialized == false)
		{
			OnDesignTime();
			IsDesignTimeInitialized = true;
		}

		UiReflushTime = DateTime.Now;
		ReflushUiTask ??= DispatcherTimer.Run(ReflushServiceInfos, TimeSpan.FromMilliseconds(500));
	}

	private bool ReflushServiceInfos()
	{
		if (Design.IsDesignMode)
		{
			goto ReturnCheck;
		}

		unchecked
		{
			UiVersion++;
		}

		foreach (var service in ServiceManager.Services.Values)
		{
			ServiceInfos.TryGetValue(service.ServiceName, out var info);
			var itemInfo = info ?? new ServiceInfo();
			itemInfo.Name = service.ServiceName;
			itemInfo.DispatchStatus = service.ServiceStatus.DispatchStatus;
			itemInfo.ServiceLifeTimeStatus = service.ServiceStatus.ServiceLifeTimeStatus;
			itemInfo.ErrorMessage = service.ServiceError.Message + DateTime.Now;
			itemInfo.UiVersion = UiVersion;
			if (info == null)
				ServiceInfos[service.ServiceName] = itemInfo;
		}

		foreach (var kv in ServiceInfos)
		{
			if (kv.Value.UiVersion != UiVersion)
				ServiceInfos.Remove(kv.Key);
		}

		ReturnCheck: ;
		var isContinue = (DateTime.Now - UiReflushTime) < TimeSpan.FromMilliseconds(2000);
		if (isContinue == false)
			ReflushUiTask = null;
		return isContinue;
	}
}