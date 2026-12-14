using System.Buffers.Binary;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace DS5DongleTray;

/// <summary>
/// Config_body layouts that share CONFIG_VERSION 5 but differ in size and field meaning.
/// See docs/UPSTREAM_DIFF.md.
/// </summary>
internal enum DongleConfigLayout
{
    /// <summary>v0.7.x: 19-byte body, bool mic/speaker disable, polling 2 = real-time.</summary>
    Legacy072 = 0,

    /// <summary>v0.8.0+: 24-byte body (later firmware appends more), mic/speaker select, polling 2 = 1000 Hz, 3 = real-time.</summary>
    V080 = 1
}

internal sealed record DongleConfig
{
    private const int PayloadOffset = 1;
    private const int MinimumBodyLength = 19;

    // Offsets inside Config_body (firmware src/config.h, v0.8.0).
    private const int OffsetVersion = 0;
    private const int OffsetHapticsGain = 1;
    private const int OffsetSpeakerVolume = 5;
    private const int OffsetHeadsetVolume = 6;
    private const int OffsetSpeakerGain = 7;
    private const int OffsetInactiveTime = 8;
    private const int OffsetDisablePicoLed = 9;
    private const int OffsetPollingRateMode = 10;
    private const int OffsetAudioBufferLength = 11;
    private const int OffsetControllerMode = 12;
    private const int OffsetEnableUsbSerial = 13;
    private const int OffsetEnableKeyboard = 14; // v0.7.2: ps_shortcut_enabled. Never written by the tray.
    private const int OffsetMicSelect = 15;
    private const int OffsetSpeakerSelect = 16;
    private const int OffsetEnableWake = 17;
    private const int OffsetTriggerReduce = 18;
    private const int OffsetLockVolume = 19;
    private const int OffsetStatusGpioPin = 20;
    private const int OffsetStatusGpioMode = 21;
    private const int OffsetPacketMode = 22;
    private const int OffsetDisconnectOnDock = 23;

    /// <summary>Bytes kept from a 0xF7 read: the whole 64-byte feature report minus its report ID.</summary>
    public const int RawPayloadLength = 63;

    /// <summary>Bytes that fit after the 0xF6 report ID and the 0x01 function ID.</summary>
    public const int WritablePayloadLength = 62;

    public const byte SupportedConfigVersion = 5;
    public const byte MicSpeakerAuto = 0;
    public const byte MicSpeakerDisabled = 3;
    public const byte StatusGpioDisabled = 0xFF;

    private static readonly Regex FirmwareVersionPattern = new(@"^v?(\d+)\.(\d+)\.(\d+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public byte ConfigVersion { get; init; } = SupportedConfigVersion;

    /// <summary>Layout of the device this config was read from. Stored in profiles so polling values can be translated.</summary>
    public DongleConfigLayout Layout { get; init; } = DongleConfigLayout.V080;

    public float HapticsGain { get; init; } = 1.0f;

    // Retained only so settings.json files written by v0.4.x still deserialize.
    // Official config v5 uses byte volume fields controlled by the OS.
    public float SpeakerVolume { get; init; }

    public byte InactiveTimeMinutes { get; init; } = 30;
    public bool DisableInactiveDisconnect { get; init; }
    public bool DisablePicoLed { get; init; }

    /// <summary>Raw firmware value. Meaning depends on <see cref="Layout"/>; see <see cref="PollingRateText"/>.</summary>
    public byte PollingRateMode { get; init; } = 1;

    public byte AudioBufferLength { get; init; } = 48;
    public byte ControllerMode { get; init; } = 2;
    public byte SpeakerGain { get; init; } = 2;
    public bool EnableUsbSerial { get; init; }

    /// <summary>0: auto, 1: built-in, 2: headphone, 3: disabled. Legacy firmware only knows auto/disabled.</summary>
    public byte MicSelect { get; init; } = MicSpeakerAuto;

    /// <summary>0: auto, 1: built-in, 2: headphone, 3: disabled. Legacy firmware only knows auto/disabled.</summary>
    public byte SpeakerSelect { get; init; } = MicSpeakerAuto;

    public bool EnableWake { get; init; }
    public byte TriggerReduction { get; init; }

    // v0.8.0+ fields. Ignored when writing to Legacy072 firmware.
    public bool LockVolume { get; init; }
    public byte StatusGpioPin { get; init; } = StatusGpioDisabled;
    public byte StatusGpioMode { get; init; }
    public byte PacketMode { get; init; }
    public bool DisconnectOnDock { get; init; }

    // Profiles written by earlier tray versions (v0.7.2 layout). Read-only migration inputs.
    [JsonPropertyName("DisableMicrophone")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? LegacyDisableMicrophone { get; init; }

    [JsonPropertyName("DisableSpeaker")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? LegacyDisableSpeaker { get; init; }

    [JsonPropertyName("PsShortcutEnabled")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? LegacyPsShortcutEnabled { get; init; }

    /// <summary>
    /// The complete 0xF7 body as read from the device. <see cref="ToPayload"/> starts from these bytes
    /// so fields the tray does not know (offset 14, post-v0.8.0 fields, presence markers) survive.
    /// </summary>
    [JsonIgnore]
    public byte[] RawPayload { get; init; } = CreateDefaultPayload();

    [JsonIgnore]
    public bool IsSupported => ConfigVersion == SupportedConfigVersion;

    [JsonIgnore]
    public bool IsLegacyProfile =>
        LegacyDisableMicrophone.HasValue || LegacyDisableSpeaker.HasValue || LegacyPsShortcutEnabled.HasValue;

    public static DongleConfig WebConfigDefault => new();

    public static DongleConfig FromFeaturePayload(byte[] report, string? firmwareVersion)
    {
        if (report.Length < PayloadOffset + MinimumBodyLength)
        {
            throw new InvalidDataException("Config report is too short.");
        }

        var raw = new byte[RawPayloadLength];
        Buffer.BlockCopy(report, PayloadOffset, raw, 0, Math.Min(raw.Length, report.Length - PayloadOffset));

        var configVersion = raw[OffsetVersion];
        if (configVersion != SupportedConfigVersion)
        {
            return new DongleConfig { ConfigVersion = configVersion, RawPayload = raw };
        }

        var layout = DetectLayout(firmwareVersion, raw);
        var inactiveTime = raw[OffsetInactiveTime];
        var config = new DongleConfig
        {
            ConfigVersion = configVersion,
            Layout = layout,
            HapticsGain = ReadSingle(raw, OffsetHapticsGain),
            SpeakerGain = raw[OffsetSpeakerGain],
            InactiveTimeMinutes = inactiveTime,
            DisableInactiveDisconnect = inactiveTime == 0,
            DisablePicoLed = raw[OffsetDisablePicoLed] != 0,
            PollingRateMode = raw[OffsetPollingRateMode],
            AudioBufferLength = raw[OffsetAudioBufferLength],
            ControllerMode = raw[OffsetControllerMode],
            EnableUsbSerial = raw[OffsetEnableUsbSerial] != 0,
            EnableWake = raw[OffsetEnableWake] != 0,
            TriggerReduction = raw[OffsetTriggerReduce],
            RawPayload = raw
        };

        if (layout == DongleConfigLayout.Legacy072)
        {
            return config with
            {
                MicSelect = raw[OffsetMicSelect] != 0 ? MicSpeakerDisabled : MicSpeakerAuto,
                SpeakerSelect = raw[OffsetSpeakerSelect] != 0 ? MicSpeakerDisabled : MicSpeakerAuto
            };
        }

        return config with
        {
            MicSelect = raw[OffsetMicSelect],
            SpeakerSelect = raw[OffsetSpeakerSelect],
            LockVolume = raw[OffsetLockVolume] != 0,
            StatusGpioPin = raw[OffsetStatusGpioPin],
            StatusGpioMode = raw[OffsetStatusGpioMode],
            PacketMode = raw[OffsetPacketMode],
            DisconnectOnDock = raw[OffsetDisconnectOnDock] != 0
        };
    }

    /// <summary>
    /// Version tag first (vX.Y.Z), then the status_gpio_pin byte: v0.8.0 never reports 0 there
    /// (GPIO 0 is the UART TX pin and is rejected), while a v0.7.2 reply ends at byte 18.
    /// </summary>
    internal static DongleConfigLayout DetectLayout(string? firmwareVersion, ReadOnlySpan<byte> raw)
    {
        var match = FirmwareVersionPattern.Match(firmwareVersion?.Trim() ?? "");
        if (match.Success
            && int.TryParse(match.Groups[1].Value, out var major)
            && int.TryParse(match.Groups[2].Value, out var minor))
        {
            return major > 0 || minor >= 8 ? DongleConfigLayout.V080 : DongleConfigLayout.Legacy072;
        }

        return raw.Length > OffsetStatusGpioPin && raw[OffsetStatusGpioPin] != 0
            ? DongleConfigLayout.V080
            : DongleConfigLayout.Legacy072;
    }

    public byte[] ToPayload()
    {
        if (!IsSupported)
        {
            throw new InvalidOperationException($"Unsupported firmware config version: {ConfigVersion}.");
        }

        var source = RawPayload.Length >= MinimumBodyLength ? RawPayload : CreateDefaultPayload();
        var payload = new byte[WritablePayloadLength];
        Buffer.BlockCopy(source, 0, payload, 0, Math.Min(source.Length, payload.Length));

        payload[OffsetVersion] = SupportedConfigVersion;
        WriteSingle(payload, OffsetHapticsGain, HapticsGain);
        payload[OffsetSpeakerGain] = SpeakerGain;
        payload[OffsetInactiveTime] = InactiveTimeMinutes;
        payload[OffsetDisablePicoLed] = ToByte(DisablePicoLed);
        payload[OffsetPollingRateMode] = Math.Min(PollingRateMode, MaxPollingRateMode(Layout));
        payload[OffsetAudioBufferLength] = AudioBufferLength;
        payload[OffsetControllerMode] = ControllerMode;
        payload[OffsetEnableUsbSerial] = ToByte(EnableUsbSerial);
        // OffsetEnableKeyboard is intentionally left as read from the device.
        payload[OffsetEnableWake] = ToByte(EnableWake);
        payload[OffsetTriggerReduce] = TriggerReduction;

        if (Layout == DongleConfigLayout.Legacy072)
        {
            payload[OffsetMicSelect] = ToByte(MicSelect == MicSpeakerDisabled);
            payload[OffsetSpeakerSelect] = ToByte(SpeakerSelect == MicSpeakerDisabled);
            return payload;
        }

        payload[OffsetMicSelect] = MicSelect;
        payload[OffsetSpeakerSelect] = SpeakerSelect;
        // Later firmware widens lock_volume to 0/1/2 (2 = UAC system volume). Keep such a value
        // while the setting is still on; only an explicit off or a fresh on is written.
        var rawLockVolume = source.Length > OffsetLockVolume ? source[OffsetLockVolume] : (byte)0;
        payload[OffsetLockVolume] = LockVolume && rawLockVolume >= 2 ? rawLockVolume : ToByte(LockVolume);
        payload[OffsetStatusGpioPin] = StatusGpioPin;
        payload[OffsetStatusGpioMode] = StatusGpioMode;
        payload[OffsetPacketMode] = PacketMode;
        payload[OffsetDisconnectOnDock] = ToByte(DisconnectOnDock);
        return payload;
    }

    /// <summary>Copies the user-editable settings of a profile onto this device config, keeping its raw bytes and layout.</summary>
    public DongleConfig WithEditableSettingsFrom(DongleConfig profile)
    {
        var profileIsV5 = profile.ConfigVersion == SupportedConfigVersion;
        var profileLayout = profile.IsLegacyProfile ? DongleConfigLayout.Legacy072 : profile.Layout;
        var profileMic = profile.IsLegacyProfile
            ? (profile.LegacyDisableMicrophone == true ? MicSpeakerDisabled : MicSpeakerAuto)
            : profile.MicSelect;
        var profileSpeaker = profile.IsLegacyProfile
            ? (profile.LegacyDisableSpeaker == true ? MicSpeakerDisabled : MicSpeakerAuto)
            : profile.SpeakerSelect;
        var polling = ConvertPollingRateMode(profile.PollingRateMode, profileLayout, Layout);

        var merged = this with
        {
            HapticsGain = profile.HapticsGain is >= 1.0f and <= 2.0f ? profile.HapticsGain : HapticsGain,
            InactiveTimeMinutes = profile.DisableInactiveDisconnect
                ? (byte)0
                : profile.InactiveTimeMinutes <= 60
                    ? profile.InactiveTimeMinutes
                    : InactiveTimeMinutes,
            DisableInactiveDisconnect = profile.DisableInactiveDisconnect || profile.InactiveTimeMinutes == 0,
            DisablePicoLed = profile.DisablePicoLed,
            PollingRateMode = polling <= MaxPollingRateMode(Layout) ? polling : PollingRateMode,
            AudioBufferLength = profile.AudioBufferLength is >= 16 and <= 128
                ? profile.AudioBufferLength
                : AudioBufferLength,
            ControllerMode = profile.ControllerMode <= 2 ? profile.ControllerMode : ControllerMode,
            SpeakerGain = profileIsV5 && profile.SpeakerGain <= 7 ? profile.SpeakerGain : SpeakerGain,
            EnableUsbSerial = profileIsV5 ? profile.EnableUsbSerial : EnableUsbSerial,
            MicSelect = profileIsV5 && profileMic <= MicSpeakerDisabled ? profileMic : MicSelect,
            SpeakerSelect = profileIsV5 && profileSpeaker <= MicSpeakerDisabled ? profileSpeaker : SpeakerSelect,
            EnableWake = profileIsV5 ? profile.EnableWake : EnableWake,
            TriggerReduction = profileIsV5 && profile.TriggerReduction <= 10 ? profile.TriggerReduction : TriggerReduction
        };

        // v0.8.0-only settings travel only between v0.8.0 configs. Status GPIO is board wiring,
        // not a preference, so profiles never carry it.
        if (profileIsV5 && profileLayout == DongleConfigLayout.V080 && Layout == DongleConfigLayout.V080)
        {
            merged = merged with
            {
                LockVolume = profile.LockVolume,
                PacketMode = profile.PacketMode <= 1 ? profile.PacketMode : PacketMode,
                DisconnectOnDock = profile.DisconnectOnDock
            };
        }

        return merged;
    }

    /// <summary>Restores editable settings to firmware defaults while keeping this device's raw bytes and layout.</summary>
    public DongleConfig ResetEditableSettings()
    {
        return WithEditableSettingsFrom(WebConfigDefault);
    }

    /// <summary>
    /// True when a field the firmware only reads while building USB descriptors changed
    /// (v0.8.0 src/usb_descriptors.cpp): bInterval, PID/report descriptor, serial string,
    /// keyboard/consumer interfaces, remote wakeup.
    /// </summary>
    public bool RequiresUsbReconnect(DongleConfig? previous)
    {
        if (previous is null)
        {
            return false;
        }

        return PollingInterval(PollingRateMode) != PollingInterval(previous.PollingRateMode)
            || ControllerMode != previous.ControllerMode
            || EnableUsbSerial != previous.EnableUsbSerial
            || EnableWake != previous.EnableWake
            || RawByte(OffsetEnableKeyboard) != previous.RawByte(OffsetEnableKeyboard);
    }

    public static byte MaxPollingRateMode(DongleConfigLayout layout)
    {
        return layout == DongleConfigLayout.Legacy072 ? (byte)2 : (byte)3;
    }

    internal static byte ConvertPollingRateMode(byte value, DongleConfigLayout from, DongleConfigLayout to)
    {
        if (from == to)
        {
            return value;
        }

        if (from == DongleConfigLayout.Legacy072)
        {
            // Legacy 2 was "real-time".
            return value == 2 ? (byte)3 : value;
        }

        // v0.8.0 1000 Hz and real-time both map to the legacy top mode.
        return value >= 2 ? (byte)2 : value;
    }

    public string PollingRateText => PollingRateMode switch
    {
        0 => "250 Hz",
        1 => "500 Hz",
        2 => Layout == DongleConfigLayout.Legacy072 ? AppStrings.PollingRealTime : "1000 Hz",
        3 when Layout == DongleConfigLayout.V080 => AppStrings.PollingRealTime,
        _ => AppStrings.Unknown
    };

    [JsonIgnore]
    public string LayoutText => Layout == DongleConfigLayout.Legacy072 ? "v0.7.2 (19B)" : "v0.8.0 (24B)";

    public string ControllerModeText => ControllerMode switch
    {
        0 => "DualSense",
        1 => "DualSense Edge",
        2 => AppStrings.ControllerModeAuto,
        _ => AppStrings.Unknown
    };

    private byte RawByte(int offset)
    {
        return RawPayload.Length > offset ? RawPayload[offset] : (byte)0;
    }

    private static int PollingInterval(byte mode)
    {
        return mode switch
        {
            0 => 4,
            1 => 2,
            _ => 1
        };
    }

    private static byte[] CreateDefaultPayload()
    {
        // v0.8.0 config_valid() reset values.
        var payload = new byte[RawPayloadLength];
        payload[OffsetVersion] = SupportedConfigVersion;
        WriteSingle(payload, OffsetHapticsGain, 1.0f);
        payload[OffsetSpeakerVolume] = 100;
        payload[OffsetHeadsetVolume] = 100;
        payload[OffsetSpeakerGain] = 2;
        payload[OffsetInactiveTime] = 30;
        payload[OffsetPollingRateMode] = 1;
        payload[OffsetAudioBufferLength] = 48;
        payload[OffsetControllerMode] = 2;
        payload[OffsetStatusGpioPin] = StatusGpioDisabled;
        return payload;
    }

    private static byte ToByte(bool value)
    {
        return value ? (byte)1 : (byte)0;
    }

    private static float ReadSingle(byte[] data, int offset)
    {
        return BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(offset, 4)));
    }

    private static void WriteSingle(byte[] data, int offset, float value)
    {
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(offset, 4), BitConverter.SingleToInt32Bits(value));
    }
}
