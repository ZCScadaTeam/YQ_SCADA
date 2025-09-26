using Avalonia.Input;

namespace DiskSortMachine.APP.Tools;

public interface IDropTarget
{
	void DragOver(object? sender, DragEventArgs e);
	void Drop(object? sender, DragEventArgs e);
}