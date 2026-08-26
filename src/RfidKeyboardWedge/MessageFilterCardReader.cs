// SPDX-License-Identifier: Apache-2.0

using System.Windows.Forms;

namespace MakLib.Rfid.KeyboardWedge;

/// <summary>
/// Observes WM_KEYDOWN before WinForms dispatches it to a control.
/// It never consumes the message.
/// </summary>
public sealed class MessageFilterCardReader : IMessageFilter
{
    public const int WM_KEYDOWN = 0x0100;

    public HexCardAssembler Assembler { get; }
    public KeyboardLayoutMode LayoutMode { get; set; }

    public MessageFilterCardReader(
        KeyboardLayoutMode layoutMode = KeyboardLayoutMode.Auto,
        TimeSpan? interKeyTimeout = null)
    {
        LayoutMode = layoutMode;
        Assembler = new HexCardAssembler(interKeyTimeout);
    }

    public bool PreFilterMessage(ref Message m)
    {
        if (m.Msg == WM_KEYDOWN)
        {
            Assembler.PushVirtualKey(unchecked((int)(long)m.WParam), LayoutMode);
        }

        return false;
    }
}
