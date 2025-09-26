using Avalonia.Controls.Notifications;
using CommunityToolkit.Mvvm.Input;
using Ursa.Controls;

namespace DiskSortMachine.APP.Views;

public partial class HomePageViewModel : ViewModelBase
{
	[RelayCommand]
	public void ShowHellMessage()
	{
		MainWindow.ChangeNotificationPosition(NotificationPosition.TopCenter);
		MainWindow.ShowNotification(
			"Hello Avalonia!", (NotificationType)Random.Shared.Next(0, 3),
			TimeSpan.FromSeconds(5), classes: ["Light"]);
		MessageBox.ShowAsync("Hello Avalonia!");
		MainWindow.ShowToast("Hello Avalonia!");
	}
}