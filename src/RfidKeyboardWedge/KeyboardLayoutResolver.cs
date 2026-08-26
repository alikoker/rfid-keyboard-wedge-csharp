// SPDX-License-Identifier: Apache-2.0

using System.Windows.Forms;

namespace MakLib.Rfid.KeyboardWedge;

public static class KeyboardLayoutResolver
{
    public static KeyboardLayoutMode Resolve(KeyboardLayoutMode requested)
    {
        if (requested != KeyboardLayoutMode.Auto)
        {
            return requested;
        }

        string? layoutName = InputLanguage.CurrentInputLanguage?.LayoutName;
        if (string.IsNullOrWhiteSpace(layoutName))
        {
            return KeyboardLayoutMode.TurkishQ;
        }

        return layoutName.Equals("Turkish F", StringComparison.OrdinalIgnoreCase) ||
               layoutName.Contains(" F", StringComparison.OrdinalIgnoreCase)
            ? KeyboardLayoutMode.TurkishF
            : KeyboardLayoutMode.TurkishQ;
    }
}
