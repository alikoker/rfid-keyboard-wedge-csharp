// SPDX-License-Identifier: Apache-2.0

using System.Globalization;

namespace MakLib.Rfid.KeyboardWedge;

/// <summary>
/// Reconstructs one 4-byte RFID card value from eight hexadecimal keyboard-wedge nibbles.
/// The hot path stores the partial frame directly in a UInt32 and allocates no per-key objects.
/// </summary>
public sealed class HexCardAssembler
{
    private const int RequiredNibbles = 8;

    private readonly object _sync = new();
    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _interKeyTimeout;

    private uint _partial;
    private int _nibbleCount;
    private long _lastTimestamp;
    private uint _pendingCard;
    private bool _hasPendingCard;

    public HexCardAssembler(TimeSpan? interKeyTimeout = null, TimeProvider? timeProvider = null)
    {
        _interKeyTimeout = interKeyTimeout ?? TimeSpan.FromSeconds(1);
        if (_interKeyTimeout <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(interKeyTimeout));
        }

        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public bool PushVirtualKey(int virtualKey, KeyboardLayoutMode layoutMode = KeyboardLayoutMode.Auto)
    {
        KeyboardLayoutMode resolved = KeyboardLayoutResolver.Resolve(layoutMode);
        long now = _timeProvider.GetTimestamp();

        lock (_sync)
        {
            if (_nibbleCount > 0 &&
                _timeProvider.GetElapsedTime(_lastTimestamp, now) > _interKeyTimeout)
            {
                ResetPartial();
            }

            if (!VirtualKeyHexDecoder.TryDecode(virtualKey, resolved, out byte nibble, out bool reset))
            {
                if (reset)
                {
                    ResetPartial();
                }

                return false;
            }

            _lastTimestamp = now;
            _partial = (_partial << 4) | nibble;
            _nibbleCount++;

            if (_nibbleCount != RequiredNibbles)
            {
                return false;
            }

            _pendingCard = _partial;
            _hasPendingCard = true;
            ResetPartial();
            return true;
        }
    }

    public bool TryTakeCard(out uint card)
    {
        lock (_sync)
        {
            if (!_hasPendingCard)
            {
                card = 0;
                return false;
            }

            card = _pendingCard;
            _pendingCard = 0;
            _hasPendingCard = false;
            return true;
        }
    }

    public bool TryTakeHex(out string? card)
    {
        if (!TryTakeCard(out uint value))
        {
            card = null;
            return false;
        }

        card = value.ToString("X8", CultureInfo.InvariantCulture);
        return true;
    }

    public void Reset()
    {
        lock (_sync)
        {
            ResetPartial();
            _pendingCard = 0;
            _hasPendingCard = false;
        }
    }

    private void ResetPartial()
    {
        _partial = 0;
        _nibbleCount = 0;
        _lastTimestamp = 0;
    }
}
