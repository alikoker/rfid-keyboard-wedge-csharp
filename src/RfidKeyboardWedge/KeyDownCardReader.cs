// SPDX-License-Identifier: Apache-2.0

using System.Windows.Forms;

namespace MakLib.Rfid.KeyboardWedge;

/// <summary>
/// Minimal adapter for ordinary WinForms KeyDown handling.
/// </summary>
public sealed class KeyDownCardReader
{
    public HexCardAssembler Assembler { get; }
    public KeyboardLayoutMode LayoutMode { get; set; }

    public KeyDownCardReader(
        KeyboardLayoutMode layoutMode = KeyboardLayoutMode.Auto,
        TimeSpan? interKeyTimeout = null)
    {
        LayoutMode = layoutMode;
        Assembler = new HexCardAssembler(interKeyTimeout);
    }

    public bool Handle(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        return Assembler.PushVirtualKey((int)e.KeyCode, LayoutMode);
    }
}
