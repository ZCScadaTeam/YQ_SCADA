using Avalonia;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.Input;

namespace DiskSortMachine.APP.Tools;

public class UiEvents : AvaloniaObject
{
	public static readonly AttachedProperty<IRelayCommand?> LayoutUpdatedActionProperty =
		AvaloniaProperty.RegisterAttached<UiEvents, Control, IRelayCommand?>("LayoutUpdatedAction");

	static UiEvents()
	{
		LayoutUpdatedActionProperty.Changed.Subscribe(e =>
		{
			if (e.Sender is Control control)
			{
				control.LayoutUpdated += (s, _) => { e.NewValue.Value?.Execute(null); };
			}
		});
	}

	public static void SetLayoutUpdatedAction(AvaloniaObject element, IRelayCommand? value)
	{
		element.SetValue(LayoutUpdatedActionProperty, value);
	}

	public static IRelayCommand? GetLayoutUpdatedAction(AvaloniaObject element)
	{
		return element.GetValue(LayoutUpdatedActionProperty);
	}
}