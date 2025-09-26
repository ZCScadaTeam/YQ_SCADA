using Avalonia.Controls;
using Avalonia.Controls.Templates;
using CommunityToolkit.Mvvm.ComponentModel;
using DiskSortMachine.APP.Views;
using Dock.Model.Core;

namespace DiskSortMachine.APP.Tools;

public class ViewLocator : IDataTemplate
{
	public Control? Build(object? param)
	{
		if (param is ViewModelBase viewModel)
		{
			var bindViewKey = viewModel.GetBindViewKey();
			if (bindViewKey != null)
			{
				var bindView = (Control?)App.Core.IOC.GetOrNullByKey(bindViewKey.AsMemory());
				return bindView;
			}
		}

		var fullName = param?.GetType().FullName;
		string? viewPath = null;
		if (fullName?.Contains("Page") ?? false)
		{
			viewPath = fullName.Replace("ViewModel", "");
		}
		else
		{
			viewPath = param?.GetType().FullName?.Replace("ViewModel", "View");
		}

		if (viewPath is null)
		{
			return new TextBlock { Text = "Invalid Data Type" };
		}

		var view = App.Core.IOC.GetOrNullByKey(viewPath.AsMemory());
		if(view is Control control)
			return control;
		var type = Type.GetType(viewPath);
		if (type is { })
		{
			var instance = Activator.CreateInstance(type);
			if (instance is { })
			{
				return (Control)instance;
			}
			else
			{
				return new TextBlock { Text = "Create Instance Failed: " + type.FullName };
			}
		}
		else
		{
			return new TextBlock { Text = "Not Found: " + viewPath };
		}
	}

	public bool Match(object? data)
	{
		return data is ObservableObject || data is IDockable;
	}
}