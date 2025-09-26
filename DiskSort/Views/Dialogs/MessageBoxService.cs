using Avalonia.Controls;

namespace DiskSortMachine.APP.Views.Dialogs;

public class MessageBoxService
{
    public static async Task<bool> ShowConfirmAsync(Window mainwindow, string title, string message)
    {
        var vm =new ConfirmDialogViewModel(title, message);
        var dialog = new ConfirmDialog()
        {
            DataContext = vm
        };
        var tcs = new TaskCompletionSource<bool>();
        vm.CloseAction =result=>{tcs.TrySetResult(true);dialog.Close();};
        await dialog.ShowDialog(mainwindow);
        return await tcs.Task;
    }
    
}