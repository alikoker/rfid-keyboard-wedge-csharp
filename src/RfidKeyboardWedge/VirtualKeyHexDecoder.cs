// SPDX-License-Identifier: Apache-2.0

using System.Windows.Forms;

namespace MakLib.Rfid.KeyboardWedge;

internal static class VirtualKeyHexDecoder
{
    private const byte Ignore = 0xFE;
    private const byte Reset = 0xFF;

    private static readonly byte[] TurkishQ = BuildTurkishQ();
    private static readonly byte[] TurkishF = BuildTurkishF();

    public static bool TryDecode(int virtualKey, KeyboardLayoutMode mode, out byte nibble, out bool reset)
    {
        if ((uint)virtualKey > byte.MaxValue)
        {
            nibble = 0;
            reset = true;
            return false;
        }

        byte value = (mode == KeyboardLayoutMode.TurkishF ? TurkishF : TurkishQ)[virtualKey];
        if (value <= 0x0F)
        {
            nibble = value;
            reset = false;
            return true;
        }

        nibble = 0;
        reset = value == Reset;
        return false;
    }

    private static byte[] BuildTurkishQ()
    {
        byte[] table = CreateDefaultTable();
        MapDigits(table);

        table[(int)Keys.A] = 0x0A;
        table[(int)Keys.B] = 0x0B;
        table[(int)Keys.C] = 0x0C;
        table[(int)Keys.D] = 0x0D;
        table[(int)Keys.E] = 0x0E;
        table[(int)Keys.F] = 0x0F;

        return table;
    }

    private static byte[] BuildTurkishF()
    {
        byte[] table = CreateDefaultTable();
        MapDigits(table);

        // Observed virtual-key mapping for the historical Turkish F keyboard-wedge path.
        table[(int)Keys.U] = 0x0A;       // A
        table[0xBF] = 0x0B;              // B - VK_OEM_2
        table[(int)Keys.V] = 0x0C;       // C
        table[(int)Keys.E] = 0x0D;       // D
        table[0xBA] = 0x0E;              // E - VK_OEM_1
        table[(int)Keys.A] = 0x0F;       // F

        return table;
    }

    private static byte[] CreateDefaultTable()
    {
        byte[] table = new byte[256];
        Array.Fill(table, Reset);

        // A keyboard-wedge reader can add a terminator or generate modifier transitions.
        // These do not belong to the 8-nibble card payload and should not invalidate it.
        table[(int)Keys.None] = Ignore;
        table[(int)Keys.Back] = Ignore;
        table[(int)Keys.Tab] = Ignore;
        table[(int)Keys.Enter] = Ignore;
        table[(int)Keys.ShiftKey] = Ignore;
        table[(int)Keys.ControlKey] = Ignore;
        table[(int)Keys.Menu] = Ignore;
        table[(int)Keys.Capital] = Ignore;
        table[(int)Keys.LShiftKey] = Ignore;
        table[(int)Keys.RShiftKey] = Ignore;
        table[(int)Keys.LControlKey] = Ignore;
        table[(int)Keys.RControlKey] = Ignore;
        table[(int)Keys.LMenu] = Ignore;
        table[(int)Keys.RMenu] = Ignore;

        return table;
    }

    private static void MapDigits(byte[] table)
    {
        for (int i = 0; i <= 9; i++)
        {
            table[(int)Keys.D0 + i] = (byte)i;
            table[(int)Keys.NumPad0 + i] = (byte)i;
        }
    }
}
