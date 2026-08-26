// SPDX-License-Identifier: Apache-2.0

using MakLib.Rfid.KeyboardWedge;
using System.Windows.Forms;

ApplicationConfiguration.Initialize();

string mode = args.Length == 0 ? "filter" : args[0].ToLowerInvariant();
Application.Run(new DemoForm(mode));

internal sealed class DemoForm : Form
{
    private readonly Label _status = new()
    {
        AutoSize = true,
        Left = 20,
        Top = 20,
        Text = "Present an RFID card..."
    };

    private readonly System.Windows.Forms.Timer _pollTimer = new()
    {
        Interval = 50
    };

    private readonly string _mode;
    private readonly MessageFilterCardReader? _filterReader;
    private readonly WndProcCardReader? _wndProcReader;
    private readonly KeyDownCardReader? _keyDownReader;
    private readonly LowLevelKeyboardHookCardReader? _hookReader;

    public DemoForm(string mode)
    {
        _mode = mode;
        Text = "RFID Keyboard-Wedge Demo";
        Width = 520;
        Height = 140;
        Controls.Add(_status);
        KeyPreview = true;

        switch (_mode)
        {
            case "filter":
                _filterReader = new MessageFilterCardReader();
                Application.AddMessageFilter(_filterReader);
                break;

            case "wndproc":
                _wndProcReader = new WndProcCardReader();
                break;

            case "keydown":
                _keyDownReader = new KeyDownCardReader();
                KeyDown += (_, e) => _keyDownReader.Handle(e);
                break;

            case "hook":
                _hookReader = new LowLevelKeyboardHookCardReader();
                _hookReader.Start();
                break;

            default:
                throw new ArgumentException(
                    "Mode must be one of: filter, wndproc, keydown, hook.");
        }

        _pollTimer.Tick += (_, _) => Poll();
        _pollTimer.Start();
    }

    protected override void WndProc(ref Message m)
    {
        _wndProcReader?.Observe(ref m);
        base.WndProc(ref m);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _pollTimer.Dispose();

            if (_filterReader is not null)
            {
                Application.RemoveMessageFilter(_filterReader);
            }

            _hookReader?.Dispose();
        }

        base.Dispose(disposing);
    }

    private void Poll()
    {
        HexCardAssembler? assembler =
            _filterReader?.Assembler ??
            _wndProcReader?.Assembler ??
            _keyDownReader?.Assembler ??
            _hookReader?.Assembler;

        if (assembler is not null && assembler.TryTakeHex(out string? card))
        {
            _status.Text = $"Mode: {_mode} | Card: {card}";
        }
    }
}
