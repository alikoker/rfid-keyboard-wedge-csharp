// SPDX-License-Identifier: Apache-2.0

using MakLib.Rfid.KeyboardWedge;
using System.Windows.Forms;

Run("Turkish Q mapping", TestTurkishQ);
Run("Turkish F mapping", TestTurkishF);
Run("Unknown key resets partial frame", TestReset);
Run("Terminator is ignored", TestTerminator);
Console.WriteLine("All tests passed.");
return 0;

static void TestTurkishQ()
{
    HexCardAssembler reader = new();
    int[] keys =
    {
        (int)Keys.D0,
        (int)Keys.D1,
        (int)Keys.A,
        (int)Keys.B,
        (int)Keys.C,
        (int)Keys.D,
        (int)Keys.E,
        (int)Keys.F
    };

    foreach (int key in keys)
    {
        reader.PushVirtualKey(key, KeyboardLayoutMode.TurkishQ);
    }

    Assert(reader.TryTakeCard(out uint card), "Card was not completed.");
    Assert(card == 0x01ABCDEFu, "Unexpected Q-layout card value.");
}

static void TestTurkishF()
{
    HexCardAssembler reader = new();
    int[] keys =
    {
        (int)Keys.D0,
        (int)Keys.D1,
        (int)Keys.U,   // A
        0xBF,          // B
        (int)Keys.V,   // C
        (int)Keys.E,   // D
        0xBA,          // E
        (int)Keys.A    // F
    };

    foreach (int key in keys)
    {
        reader.PushVirtualKey(key, KeyboardLayoutMode.TurkishF);
    }

    Assert(reader.TryTakeCard(out uint card), "Card was not completed.");
    Assert(card == 0x01ABCDEFu, "Unexpected F-layout card value.");
}

static void TestReset()
{
    HexCardAssembler reader = new();

    reader.PushVirtualKey((int)Keys.D1, KeyboardLayoutMode.TurkishQ);
    reader.PushVirtualKey((int)Keys.D2, KeyboardLayoutMode.TurkishQ);
    reader.PushVirtualKey((int)Keys.G, KeyboardLayoutMode.TurkishQ);

    foreach (int key in new[]
    {
        (int)Keys.D0, (int)Keys.D0, (int)Keys.D0, (int)Keys.D0,
        (int)Keys.D0, (int)Keys.D0, (int)Keys.D0, (int)Keys.D1
    })
    {
        reader.PushVirtualKey(key, KeyboardLayoutMode.TurkishQ);
    }

    Assert(reader.TryTakeCard(out uint card), "Card was not completed after reset.");
    Assert(card == 1u, "Reset did not discard the partial frame.");
}

static void TestTerminator()
{
    HexCardAssembler reader = new();

    foreach (int key in new[]
    {
        (int)Keys.D1, (int)Keys.D2, (int)Keys.D3, (int)Keys.D4,
        (int)Keys.D5, (int)Keys.D6, (int)Keys.D7, (int)Keys.D8
    })
    {
        reader.PushVirtualKey(key, KeyboardLayoutMode.TurkishQ);
    }

    reader.PushVirtualKey((int)Keys.Enter, KeyboardLayoutMode.TurkishQ);

    Assert(reader.TryTakeCard(out uint card), "Card was not completed.");
    Assert(card == 0x12345678u, "Terminator changed the completed card.");
}

static void Run(string name, Action test)
{
    try
    {
        test();
        Console.WriteLine($"PASS  {name}");
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"FAIL  {name}: {ex.Message}");
        Environment.Exit(1);
    }
}

static void Assert(bool condition, string message)
{
    if (!condition)
    {
        throw new InvalidOperationException(message);
    }
}
