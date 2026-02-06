using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using AppZC.MgnDu.Core.Models.Plc;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core.Plugins;
using Avalonia.Markup.Xaml;
using DiskSortMachine.APP.Services;
using DiskSortMachine.APP.Services.MianService.Base;
using DiskSortMachine.APP.Views;
using ZC.IOC;

namespace DiskSortMachine.APP;
public partial class App :Avalonia. Application
{
	public static string[] StartArguments { get; set; } = [];

	[field:AllowNull,MaybeNull]
	public static Window MainWindow =>field??= Core.IOC.Get<MainWindow>();

	public static AppCore Core { get; set; } = null!;

	public App()
	{
		
	}

	public override void Initialize()
	{
		//this.EnableHotReload();//启用热重载
		AvaloniaXamlLoader.Load(this);
	}
	
	public override void OnFrameworkInitializationCompleted()
	{
		if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
		{
			// Avoid duplicate validations from both Avalonia and the CommunityToolkit. 
			// More info: https://docs.avaloniaui.net/docs/guides/development-guides/data-validation#manage-validationplugins
			DisableAvaloniaDataAnnotationValidation();
			desktop.MainWindow = Core.IOC.Get<SplashWindow>();
		}

		base.OnFrameworkInitializationCompleted();
		
		// 标记LocalizationService为已初始化（UI线程现在可用）
		try
		{
			var localizationService = Core.IOC.Get<DiskSortMachine.APP.Services.Localization.LocalizationService>();
			localizationService.MarkAsInitialized();
		}
		catch (Exception ex)
		{
			Debug.WriteLine($"Failed to mark LocalizationService as initialized: {ex.Message}");
		}
		
		if (Design.IsDesignMode==false)
		{
			Core.ServiceManager!
				.AddService(Core.IOC.Get<AppService>())
				//.AddService(Core.IOC.Get<BasePlcIOService>())
				;

			/*Core.ServiceManager!
				.AddService(Core.IOC.Get<MainPlcService>())
				.AddService(Core.IOC.Get<SortDeviceService>());*/
		}
	}

	private void DisableAvaloniaDataAnnotationValidation()
	{
		// Get an array of plugins to remove
		var dataValidationPluginsToRemove =
			BindingPlugins.DataValidators.OfType<DataAnnotationsValidationPlugin>().ToArray();

		// remove each entry found
		foreach (var plugin in dataValidationPluginsToRemove)
		{
			BindingPlugins.DataValidators.Remove(plugin);
		}
	}

	public static Thread Create(string[] args)
	{
		StartArguments = args;
		var avaloniaUiThread = new Thread(AvaloniaMain);
		avaloniaUiThread.SetApartmentState(ApartmentState.STA);
		avaloniaUiThread.Name = "AvaloniaUI";
		avaloniaUiThread.IsBackground = false;
		avaloniaUiThread.Start();
		return avaloniaUiThread;
	}

	public static void AvaloniaMain()
	{
		Debug.Assert(Core != null, "AppCore 未加载！");
		Program.BuildAvaloniaApp()
			.StartWithClassicDesktopLifetime(StartArguments);
			//手动退出程序
			Environment.Exit(0);
	}
}