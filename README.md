# RFID Keyboard-Wedge Reader for C#

A small Windows/.NET application layer for RFID readers that present card data as keyboard input.

The historical implementation behind this repository was developed by Muhammet Ali Köker for an automation/card-access workflow. The target reader emitted a 4-byte card value as eight hexadecimal characters through a keyboard-like HID path. The implementation also had to work under Turkish Q and Turkish F keyboard layouts.

This publication keeps that concrete engineering problem but separates the concerns more clearly:

```text
RFID reader
   |
   | keyboard/HID-style key events
   v
Windows input path
   |
   +-- KeyDown
   +-- IMessageFilter
   +-- WndProc
   +-- WH_KEYBOARD_LL
   v
virtual-key -> hex nibble mapping
   v
8 nibbles -> UInt32
   v
application/automation layer
```

## What this is — and is not

This library does **not** implement an RFID air-interface protocol, ISO/IEC 14443, MIFARE authentication, or a USB HID report parser.

It handles a reader that behaves like a keyboard wedge: after the reader has already read the card, it injects keyboard-style input representing the identifier.

The specific historical device path produced exactly eight hexadecimal characters, so this repository intentionally models an 8-nibble / 4-byte frame. RFID identifiers are not universally four bytes; other devices and card technologies can use different lengths and encodings.

## Why Turkish Q and Turkish F matter

Digits map naturally in both layouts. The hexadecimal letters `A` through `F` do not necessarily arrive through the same virtual keys when the keyboard layout changes.

The historical implementation therefore used two 256-entry lookup strings. This publication keeps the O(1) lookup idea but makes the mapping explicit and testable.

For Turkish Q:

```text
0..9 -> VK_0..VK_9
A..F -> VK_A..VK_F
```

For the observed Turkish F path:

```text
A -> VK_U
B -> VK_OEM_2
C -> VK_V
D -> VK_E
E -> VK_OEM_1
F -> VK_A
```

`KeyboardLayoutMode.Auto` checks the current WinForms input-language layout and selects Turkish F when the active layout identifies itself as Turkish F; otherwise it uses the Q mapping.

## Allocation profile

The hot path does not build a temporary string.

Each accepted hexadecimal key contributes one nibble:

```text
partial = (partial << 4) | nibble
```

After eight nibbles, the resulting `UInt32` is published as the pending card value. A hexadecimal string is allocated only if the consumer calls `TryTakeHex`.

The steady-state per-key work is therefore:

- one layout lookup;
- one 256-entry table lookup;
- one shift;
- one OR;
- a small amount of synchronization/state management.

There is no regex, LINQ, list growth, or per-key object allocation.

## Input boundaries

A card frame is accepted only when eight hexadecimal nibbles arrive within the configured inter-key timeout.

The default timeout is one second, matching the intent of the historical implementation.

Common keyboard-wedge suffix/modifier events such as `Enter`, `Tab`, `Shift`, `Ctrl`, and `Alt` are ignored. An unrelated printable key resets the partial frame.

The reader keeps at most one completed pending card, mirroring the low-overhead consumption model of the original implementation.

## Four WinForms integration strategies

### 1. Normal `KeyDown`

Use this when the relevant form/control already owns focus and ordinary WinForms keyboard events are sufficient.

```csharp
private readonly KeyDownCardReader _reader = new();

public Form1()
{
    InitializeComponent();
    KeyPreview = true;
    KeyDown += (_, e) => _reader.Handle(e);
}
```

This is the simplest integration, but focus and control-level input handling matter.

### 2. `IMessageFilter`

`IMessageFilter` observes messages in the application message pump before they are dispatched to a control.

```csharp
var reader = new MessageFilterCardReader();
Application.AddMessageFilter(reader);
```

The publication reader observes `WM_KEYDOWN` and returns `false`, so it does not consume the message.

### 3. `WndProc`

A form can observe the Windows message directly:

```csharp
private readonly WndProcCardReader _reader = new();

protected override void WndProc(ref Message m)
{
    _reader.Observe(ref m);
    base.WndProc(ref m);
}
```

This keeps capture local to the window and makes the message boundary explicit.

### 4. `WH_KEYBOARD_LL`

The low-level hook is useful when the automation requires a broader input boundary.

```csharp
using var reader = new LowLevelKeyboardHookCardReader();
reader.Start();
```

For privacy and predictability, the publication implementation captures only while the current process owns the foreground window by default. `captureGlobally: true` is an explicit opt-in.

The hook never stores arbitrary keystrokes, only feeds recognized card-frame keys into the 8-nibble state machine, and always calls `CallNextHookEx`.

## Raw Input as a separate architectural option

Windows Raw Input is often a better choice when the application must distinguish the RFID reader from a human keyboard. `WM_INPUT` exposes a device handle, and `GetRawInputDeviceInfo` can identify the source device.

Raw Input is intentionally discussed but not registered by this library. Microsoft documents that only one window per raw-input device class can be registered within a process, so hiding `RegisterRawInputDevices` inside a reusable library can interfere with the host application's own input architecture.

For device-specific capture, register Raw Input in the application boundary rather than inside this small parsing component.

## Publication changes from the historical source

The original source already contained:

- an eight-character frame;
- Q/F keyboard lookup tables;
- a one-second timeout;
- message-filter input;
- `WndProc` input;
- a `WH_KEYBOARD_LL` path;
- a consume-on-read current-card model.

The publication version changes implementation details without changing the intended card-data contract:

- eight hex characters are accumulated directly into a `UInt32`;
- the Q/F lookup is explicit and testable;
- unrelated `WM_ERASEBKGND` suppression was removed;
- the hook reads the documented 32-bit `vkCode` field rather than only its first byte;
- hook callbacks are kept alive by an instance field;
- `CallNextHookEx` is always used;
- low-level capture is foreground-process-only by default;
- the reader is disposable and unhooks deterministically;
- ordinary `KeyDown` is included as the simplest WinForms path.

## Security boundary

A keyboard-wedge card identifier should normally be treated as an **identifier**, not as a cryptographic authenticator.

A reader that types a UID can be emulated by software or another keyboard-capable device. Many RFID identifiers can also be copied or replayed depending on the card technology.

Authorization decisions should therefore be made by the automation system's own trusted logic, with appropriate database/application controls, rather than by assuming that possession of an eight-character UID is sufficient proof of identity.

## Historical context

Muhammet Ali Köker's public engineering archive records 2014 work at Afyon Kocatepe University IT Department involving card-access/RFID systems, serial communication, database and GUI software, including a specific "RFID Kart Okuyucudan Veri Alma" project.

Context:
https://alikoker.com.tr/aku-bidb-staj

The public project archive also lists an RFID card-access system and later UID-related utilities:
https://alikoker.com.tr/projelerim

## References

- Microsoft — `IMessageFilter`:  
  https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.imessagefilter
- Microsoft — `Control.WndProc`:  
  https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.control.wndproc
- Microsoft — `SetWindowsHookEx` / `WH_KEYBOARD_LL`:  
  https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowshookexw
- Microsoft — `LowLevelKeyboardProc`:  
  https://learn.microsoft.com/en-us/windows/win32/winmsg/lowlevelkeyboardproc
- Microsoft — Raw Input overview:  
  https://learn.microsoft.com/en-us/windows/win32/inputdev/about-raw-input
- Microsoft — `WM_INPUT`:  
  https://learn.microsoft.com/en-us/windows/win32/inputdev/wm-input

## Related articles

- English canonical article: https://alikoker.com.tr/en/reading-rfid-keyboard-wedge-hid-dotnet
- Turkish article: https://alikoker.com.tr/rfid-klavye-hid-kart-okuyucu-dotnet

The repository archive intentionally does not embed a `docs` copy of the articles. The website remains the canonical article location.

## License

Apache License 2.0.

## Author

Muhammet Ali Köker  
https://alikoker.com.tr/

<!-- alikoker-research-metadata:start -->
## Research Software Record

[![DOI](https://zenodo.org/badge/DOI/10.5281/zenodo.22117311.svg)](https://doi.org/10.5281/zenodo.22117311)

- Archived software release (Zenodo DOI): [10.5281/zenodo.22117311](https://doi.org/10.5281/zenodo.22117311)
- Source repository: [https://github.com/alikoker/rfid-keyboard-wedge-csharp](https://github.com/alikoker/rfid-keyboard-wedge-csharp)
- Technical article (English): [https://alikoker.com.tr/en/reading-rfid-keyboard-wedge-hid-dotnet](https://alikoker.com.tr/en/reading-rfid-keyboard-wedge-hid-dotnet)
- Teknik makale (Türkçe): [https://alikoker.com.tr/rfid-klavye-hid-kart-okuyucu-dotnet](https://alikoker.com.tr/rfid-klavye-hid-kart-okuyucu-dotnet)
- ORCID: [0000-0003-3183-8378](https://orcid.org/0000-0003-3183-8378)
<!-- alikoker-research-metadata:end -->
