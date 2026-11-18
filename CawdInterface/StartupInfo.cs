namespace CSharpV.Cawd.Interface;

using System;
using System.Runtime.InteropServices;

/// <summary>
/// The STARTUPINFOW structure of the Windows API.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal struct StartupInfo
{
    /// <summary>
    /// The size of the structure, in bytes.
    /// </summary>
    public int Size;

    /// <summary>
    /// Reserved.
    /// </summary>
    public IntPtr Reserved;

    /// <summary>
    /// The name of the desktop.
    /// </summary>
    public IntPtr Desktop;

    /// <summary>
    /// The title of the console window.
    /// </summary>
    public IntPtr Title;

    /// <summary>
    /// The x offset of the window.
    /// </summary>
    public int X;

    /// <summary>
    /// The y offset of the window.
    /// </summary>
    public int Y;

    /// <summary>
    /// The width of the window.
    /// </summary>
    public int XSize;

    /// <summary>
    /// The height of the window.
    /// </summary>
    public int YSize;

    /// <summary>
    /// The screen buffer width of the console window, in characters.
    /// </summary>
    public int XCountChars;

    /// <summary>
    /// The screen buffer height of the console window, in characters.
    /// </summary>
    public int YCountChars;

    /// <summary>
    /// The initial text and background colors of the console window.
    /// </summary>
    public int FillAttribute;

    /// <summary>
    /// The flags that indicate which members are used.
    /// </summary>
    public int Flags;

    /// <summary>
    /// The show state of the window.
    /// </summary>
    public short ShowWindow;

    /// <summary>
    /// Reserved.
    /// </summary>
    public short Reserved2Size;

    /// <summary>
    /// Reserved.
    /// </summary>
    public IntPtr Reserved2;

    /// <summary>
    /// The standard input handle.
    /// </summary>
    public IntPtr StandardInput;

    /// <summary>
    /// The standard output handle.
    /// </summary>
    public IntPtr StandardOutput;

    /// <summary>
    /// The standard error handle.
    /// </summary>
    public IntPtr StandardError;
}
