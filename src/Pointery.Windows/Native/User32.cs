using System.Runtime.InteropServices;

namespace Pointery.Windows.Native;

/// <summary>Raw User32 bits only. No business logic.</summary>
internal static class User32
{
    public const uint SpiSetCursors = 0x0057;
    public const uint SpifUpdateIniFile = 0x01;
    public const uint SpifSendChange = 0x02;

    // OCR_* ids for SetSystemCursor
    public const uint OcrNormal = 32512;
    public const uint OcrIBeam = 32513;
    public const uint OcrWait = 32514;
    public const uint OcrCross = 32515;
    public const uint OcrUp = 32516;
    public const uint OcrSizeNwse = 32642;
    public const uint OcrSizeNesw = 32643;
    public const uint OcrSizeWe = 32644;
    public const uint OcrSizeNs = 32645;
    public const uint OcrSizeAll = 32646;
    public const uint OcrNo = 32648;
    public const uint OcrHand = 32649;
    public const uint OcrAppStarting = 32650;
    public const uint OcrHelp = 32651;

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool SystemParametersInfo(
        uint uiAction,
        uint uiParam,
        IntPtr pvParam,
        uint fWinIni);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern IntPtr LoadCursorFromFile(string lpFileName);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool SetSystemCursor(IntPtr hcur, uint id);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern IntPtr CopyIcon(IntPtr hIcon);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool DestroyCursor(IntPtr hCursor);
}
