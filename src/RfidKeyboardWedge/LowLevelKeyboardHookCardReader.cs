// SPDX-License-Identifier: Apache-2.0

using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace MakLib.Rfid.KeyboardWedge;

/// <summary>
/// Constrained WH_KEYBOARD_LL adapter for keyboard-wedge card readers.
/// Unrelated keys are never persisted and every event continues through CallNextHookEx.
/// </summary>
public sealed class LowLevelKeyboardHookCardReader : IDisposable
{
    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_SYSKEYDOWN = 0x0104;

    private readonly HookProcedure _callback;
    private readonly bool _captureGlobally;
    private IntPtr _hook;

    public HexCardAssembler Assembler { get; }
    public KeyboardLayoutMode LayoutMode { get; set; }

    public LowLevelKeyboardHookCardReader(
        KeyboardLayoutMode layoutMode = KeyboardLayoutMode.Auto,
        TimeSpan? interKeyTimeout = null,
        bool captureGlobally = false)
    {
        LayoutMode = layoutMode;
        Assembler = new HexCardAssembler(interKeyTimeout);
        _captureGlobally = captureGlobally;
        _callback = HookCallback;
    }

    public void Start()
    {
        if (_hook != IntPtr.Zero)
        {
            return;
        }

        using Process process = Process.GetCurrentProcess();
        using ProcessModule? module = process.MainModule;
        IntPtr moduleHandle = module is null ? IntPtr.Zero : GetModuleHandle(module.ModuleName);

        _hook = SetWindowsHookEx(WH_KEYBOARD_LL, _callback, moduleHandle, 0);
        if (_hook == IntPtr.Zero)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }

    public void Stop()
    {
        if (_hook == IntPtr.Zero)
        {
            return;
        }

        IntPtr hook = _hook;
        _hook = IntPtr.Zero;

        if (!UnhookWindowsHookEx(hook))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }

    public void Dispose()
    {
        if (_hook != IntPtr.Zero)
        {
            // Dispose should not hide an already-running application shutdown behind
            // a secondary unhook exception.
            try
            {
                Stop();
            }
            catch
            {
            }
        }

        GC.SuppressFinalize(this);
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 &&
            (wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN) &&
            (_captureGlobally || IsCurrentProcessForeground()))
        {
            int virtualKey = Marshal.ReadInt32(lParam);
            Assembler.PushVirtualKey(virtualKey, LayoutMode);
        }

        return CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    private static bool IsCurrentProcessForeground()
    {
        IntPtr foreground = GetForegroundWindow();
        if (foreground == IntPtr.Zero)
        {
            return false;
        }

        _ = GetWindowThreadProcessId(foreground, out uint processId);
        return processId == (uint)Environment.ProcessId;
    }

    private delegate IntPtr HookProcedure(int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(
        int idHook,
        HookProcedure lpfn,
        IntPtr hMod,
        uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(
        IntPtr hhk,
        int nCode,
        IntPtr wParam,
        IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(
        IntPtr hWnd,
        out uint lpdwProcessId);
}
