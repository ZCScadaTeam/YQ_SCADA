using Avalonia.Controls.Notifications;
using Ursa.Controls;
using ZC.IOC;
using INotification = Avalonia.Controls.Notifications.INotification;
using WindowNotificationManager = Ursa.Controls.WindowNotificationManager;

// ReSharper disable CheckNamespace

namespace DiskSortMachine.APP.Views;

public partial class MainWindow : UrsaWindow
{
	public MainWindow()
	{
		InitializeComponent();
		var topLevel = GetTopLevel(this);
		var notificationManager = WindowNotificationManager.TryGetNotificationManager(topLevel, out var manager)
			? manager
			: new WindowNotificationManager(topLevel);
		App.Core.IOC.AddSingleton(notificationManager, registrationMode: RegistrationMode.SkipOnExists);
		var toastManager = WindowToastManager.TryGetToastManager(topLevel, out var toastManager1)
			? toastManager1
			: new WindowToastManager(topLevel);
		App.Core.IOC.AddSingleton(toastManager, registrationMode: RegistrationMode.SkipOnExists);
		
		// 订阅窗口加载完成事件
		this.Opened += OnMainWindowOpened;
	}
	
	/// <summary>
	/// 主窗口打开完成后启动设备服务
	/// </summary>
	private async void OnMainWindowOpened(object? sender, EventArgs e)
	{
		var logger = App.Core.GetLogger("MainWindow");
		try
		{
			logger.Info($"MainWindow.Opened事件触发，线程ID: {Thread.CurrentThread.ManagedThreadId}");
			
			// 延迟一小段时间，确保UI完全渲染
			logger.Debug("延迟500ms等待UI渲染...");
			await Task.Delay(500);
			logger.Debug("延迟完成，准备启动服务");
			
			// 在UI线程上启动服务（因为服务内部会访问Dispatcher.UIThread）
			if (App.Core is AppCore appCore)
			{
				logger.Debug("调用AppCore.StartDeviceServices()");
				appCore.StartDeviceServices();
				logger.Info("服务启动调用完成");
			}
			else
			{
				logger.Error("App.Core不是AppCore类型");
			}
		}
		catch (Exception ex)
		{
			logger.Error(ex, "OnMainWindowOpened失败");
		}
	}

	protected override async Task<bool> CanClose()
	{
		var result = await MessageBox.ShowAsync(
			"Are you sure you want to exit?\n您确定要退出吗？", "Exit",
			button: MessageBoxButton.YesNo);
		return result == MessageBoxResult.Yes;
	}
	
	#region Notification
	public static WindowNotificationManager? NotificationManager =>
		field ??= App.Core.IOC.GetOrNull<WindowNotificationManager>();
	
	public static void ChangeNotificationPosition(object obj)
	{
		if (obj is string s && NotificationManager is not null)
		{
			Enum.TryParse<NotificationPosition>(s, out var notificationPosition);
			NotificationManager.Position = notificationPosition;
		}
	}

	public static void ChangeNotificationPosition(NotificationPosition position)
	{
		if (NotificationManager != null) NotificationManager.Position = position;
	}

	public static void ShowNotification(INotification content)
	{
		NotificationManager?.Show(content);
	}

	public static void ShowNotification(object content)
	{
		NotificationManager?.Show(content);
	}

	public static void ShowNotification(
		object content,
		NotificationType type,
		TimeSpan? expiration = null,
		bool showIcon = true,
		bool showClose = true,
		Action? onClick = null,
		Action? onClose = null,
		string[]? classes = null)
	{
		NotificationManager?.Show(content, type, expiration, showIcon, showClose, onClick, onClose, classes);
	}
	#endregion

	#region Toast
	public static WindowToastManager? ToastManager =>
		field ??= App.Core.IOC.GetOrNull<WindowToastManager>();

	public static void ShowToast(IToast content)
	{
		ToastManager?.Show(content);
	}

	public static void ShowToast(object content)
	{
		ToastManager?.Show(content);
	}

	protected override void OnClosed(EventArgs e)
	{
		base.OnClosed(e);
		Environment.Exit(0);
	}

	public static void ShowToast(
		object content,
		NotificationType type,
		TimeSpan? expiration = null,
		bool showIcon = true,
		bool showClose = true,
		Action? onClick = null,
		Action? onClose = null,
		string[]? classes = null)
	{
		ToastManager?.Show(content, type, expiration, showIcon, showClose, onClick, onClose, classes);
	}

	#endregion
}