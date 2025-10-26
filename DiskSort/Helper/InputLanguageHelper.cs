namespace DiskSortMachine.APP.Helper;

using System.Runtime.InteropServices;

public static class InputLanguageHelper
{
    [DllImport("user32.dll")]
    private static extern IntPtr GetKeyboardLayout(uint idThread);

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);
    
    
    public static void SwitchToEnglish()
    {
        var englishLayout = LoadKeyboardLayout("00000409", 1); // 英文（美国）输入法
        ActivateKeyboardLayout(englishLayout, 0);
    }
    
    
    [DllImport("user32.dll")]
    private static extern IntPtr LoadKeyboardLayout(string pwszKLID, uint Flags);

    
    [DllImport("user32.dll")]
    private static extern IntPtr ActivateKeyboardLayout(IntPtr hkl, uint Flags);
}
