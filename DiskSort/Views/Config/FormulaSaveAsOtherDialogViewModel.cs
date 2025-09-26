using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Irihi.Avalonia.Shared.Contracts;

namespace DiskSortMachine.APP.Views.Config;

public partial class FormulaSaveAsOtherDialogViewModel : ViewModelBase, IDialogContext
{
	[ObservableProperty] private string _name;

	[RelayCommand]
	public void Ok()
	{
		Close();
	}
	[RelayCommand]
	public void Cancel()
	{
		Name="";
		Close();
	}

	public void Close()
	{
		Name = Name.Replace(" ", "");
		RequestClose?.Invoke(this, null);
	}

	public event EventHandler<object?>? RequestClose;
}