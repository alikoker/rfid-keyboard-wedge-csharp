// SPDX-License-Identifier: Apache-2.0

using System.Windows.Forms;

namespace MakLib.Rfid.KeyboardWedge;

/// <summary>
/// Adapter for a Form/Control WndProc override.
/// </summary>
public sealed class WndProcCardReader
{
    public const int WM_KEYDOWN = 0x0100;

    public HexCardAssembler Assembler { get; }
    public KeyboardLayoutMode LayoutMode { get; set; }

    public WndProcCardReader(
        KeyboardLayoutMode layoutMode = KeyboardLayoutMode.Auto,
        TimeSpan? interKeyTimeout = null)
    {
        LayoutMode = layoutMode;
        Assembler = new HexCardAssembler(interKeyTimeout);
    }

    public bool Observe(ref Message m)
    {
        if (m.Msg != WM_KEYDOWN)
        {
            return false;
        }

        return Assembler.PushVirtualKey(unchecked((int)(long)m.WParam), LayoutMode);
    }
}
