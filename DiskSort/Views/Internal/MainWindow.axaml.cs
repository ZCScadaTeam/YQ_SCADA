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