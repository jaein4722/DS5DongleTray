using System.Buffers.Binary;
using System.Text.Json.Serialization;

namespace DS5DongleTray;

internal sealed record DongleConfig
{
    private const int PayloadOffset = 1;
    private const int OfficialV5PayloadLength = 19;

    public const byte SupportedConfigVersion = 5;

    public byte ConfigVersion { get; init; } = SupportedConfigVersion;
    public float HapticsGain { get; init; } = 1.0f;

    // Retained only so settings.json files written by v0.4.x still deserialize.
    // Official config v5 uses byte volume fields controlled by the OS.
    public float SpeakerVolume { get; init; }

    public byte InactiveTimeMinutes { get; init; } = 30;
    public bool DisableInactiveDisconnect { get; init; }
    public bool DisablePicoLed { get; init; }
    public byte PollingRateMode { get; init; }
    public byte AudioBufferLength { get; init; } = 64;
    public byte ControllerMode { get; init; } = 2;
    public byte SpeakerGain { get; init; } = 2;
    public bool EnableUsbSerial { get; init; }
    public bool PsShortcutEnabled { get; init; }
    public bool DisableMicrophone { get; init; }
    public bool DisableSpeaker { get; init; }
    public bool EnableWake { get; init; }
    public byte TriggerReduction { get; init; }

    [JsonIgnore]
    public byte[] RawPayload { get; init; } = CreateDefaultPayload();

    public bool IsSupported => ConfigVersion == SupportedConfigVersion;

    public static DongleConfig WebConfigDefault => new();

    public static DongleConfig FromFeaturePayload(byte[] report)
    {
        if (report.Length < PayloadOffset + 19)
        {
            throw new InvalidDataException("Config report is too short.");
        }

        var configVersion = report[PayloadOffset];
        if (configVersion != SupportedConfigVersion)
        {
            return new DongleConfig { ConfigVersion = configVersion };
        }

        var raw = new byte[OfficialV5PayloadLength];
        Buffer.BlockCopy(report, PayloadOffset, raw, 0, Math.Min(raw.Length, report.Length - PayloadOffset));
        var inactiveTime = raw[8];

        return new DongleConfig
        {
            ConfigVersion = configVersion,
            HapticsGain = ReadSingle(raw, 1),
            InactiveTimeMinutes = inactiveTime,
            DisableInactiveDisconnect = inactiveTime == 0,
            DisablePicoLed = raw[9] != 0,
            PollingRateMode = raw[10],
            AudioBufferLength = raw[11],
            ControllerMode = raw[12],
            SpeakerGain = raw[7],
            EnableUsbSerial = raw[13] != 0,
            PsShortcutEnabled = raw[14] != 0,
            DisableMicrophone = raw[15] != 0,
            DisableSpeaker = raw[16] != 0,
            EnableWake = raw[17] != 0,
            TriggerReduction = raw[18],
            RawPayload = raw
        };
    }

    public byte[] ToPayload()
    {
        if (!IsSupported)
        {
            throw new InvalidOperationException($"Unsupported firmware config version: {ConfigVersion}.");
        }

        var payload = RawPayload.Length >= OfficialV5PayloadLength
            ? RawPayload[..OfficialV5PayloadLength]
            : CreateDefaultPayload();

        payload[0] = SupportedConfigVersion;
        WriteSingle(payload, 1, HapticsGain);
        payload[7] = SpeakerGain;
        payload[8] = InactiveTimeMinutes;
        payload[9] = DisablePicoLed ? (byte)1 : (byte)0;
        payload[10] = PollingRateMode;
        payload[11] = AudioBufferLength;
        payload[12] = ControllerMode;
        payload[13] = EnableUsbSerial ? (byte)1 : (byte)0;
        payload[14] = PsShortcutEnabled ? (byte)1 : (byte)0;
        payload[15] = DisableMicrophone ? (byte)1 : (byte)0;
        payload[16] = DisableSpeaker ? (byte)1 : (byte)0;
        payload[17] = EnableWake ? (byte)1 : (byte)0;
        payload[18] = TriggerReduction;
        return payload;
    }

    public DongleConfig WithEditableSettingsFrom(DongleConfig profile)
    {
        return this with
        {
            HapticsGain = profile.HapticsGain,
            InactiveTimeMinutes = profile.DisableInactiveDisconnect
                ? (byte)0
                : profile.InactiveTimeMinutes <= 60
                    ? profile.InactiveTimeMinutes
                    : InactiveTimeMinutes,
            DisableInactiveDisconnect = profile.DisableInactiveDisconnect || profile.InactiveTimeMinutes == 0,
            DisablePicoLed = profile.DisablePicoLed,
            PollingRateMode = profile.PollingRateMode <= 2 ? profile.PollingRateMode : PollingRateMode,
            AudioBufferLength = profile.AudioBufferLength is >= 16 and <= 128
                ? profile.AudioBufferLength
                : AudioBufferLength,
            ControllerMode = profile.ControllerMode <= 2 ? profile.ControllerMode : ControllerMode,
            SpeakerGain = profile.ConfigVersion == SupportedConfigVersion && profile.SpeakerGain <= 7
                ? profile.SpeakerGain
                : SpeakerGain,
            EnableUsbSerial = profile.ConfigVersion == SupportedConfigVersion
                ? profile.EnableUsbSerial
                : EnableUsbSerial,
            PsShortcutEnabled = profile.ConfigVersion == SupportedConfigVersion
                ? profile.PsShortcutEnabled
                : PsShortcutEnabled,
            DisableMicrophone = profile.ConfigVersion == SupportedConfigVersion
                ? profile.DisableMicrophone
                : DisableMicrophone,
            DisableSpeaker = profile.ConfigVersion == SupportedConfigVersion
                ? profile.DisableSpeaker
                : DisableSpeaker,
            EnableWake = profile.ConfigVersion == SupportedConfigVersion
                ? profile.EnableWake
                : EnableWake,
            TriggerReduction = profile.ConfigVersion == SupportedConfigVersion && profile.TriggerReduction <= 10
                ? profile.TriggerReduction
                : TriggerReduction
        };
    }

    public string PollingRateText => PollingRateMode switch
    {
        0 => "250 Hz",
        1 => "500 Hz",
        2 => "Real-time",
        _ => "Unknown"
    };

    public string ControllerModeText => ControllerMode switch
    {
        0 => "DualSense",
        1 => "DualSense Edge",
        2 => "Auto",
        _ => "Unknown"
    };

    private static byte[] CreateDefaultPayload()
    {
        var payload = new byte[OfficialV5PayloadLength];
        payload[0] = SupportedConfigVersion;
        WriteSingle(payload, 1, 1.0f);
        payload[5] = 100;
        payload[6] = 100;
        payload[7] = 2;
        payload[8] = 30;
        payload[11] = 64;
        payload[12] = 2;
        return payload;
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
