using System.Text;

namespace DS5DongleTray;

internal sealed record DongleSnapshot
{
    public bool DeviceFound { get; init; }
    public string? DevicePath { get; init; }
    public string? FirmwareVersion { get; init; }
    public int? Rssi { get; init; }
    public DongleAudioState? Audio { get; init; }
    public BatteryStatus? Battery { get; init; }
    public DongleConfig? Config { get; init; }
    public bool BatteryUnsupported { get; init; }
    public bool ConfigUnsupported { get; init; }
    public string? Error { get; init; }

    public bool SupportsTrayFirmwareUpdate =>
        FirmwareVersion?.Contains("-custom", StringComparison.OrdinalIgnoreCase) == true;

    public string TooltipText
    {
        get
        {
            if (!DeviceFound)
            {
                return AppStrings.TooltipNotConnected;
            }

            if (BatteryUnsupported)
            {
                return AppStrings.TooltipBatteryUnsupported;
            }

            if (Battery is null)
            {
                return AppStrings.TooltipBatteryUnknown;
            }

            if (!Battery.IsConnected)
            {
                return AppStrings.TooltipControllerDisconnected;
            }

            var batteryText = Battery.HasKnownLevel
                ? AppStrings.TooltipBattery(Battery.Percent, Battery.StateName)
                : AppStrings.TooltipBatteryLevelUnknown;

            return Audio is null ? batteryText : $"{batteryText}\n{Audio.ShortText}";
        }
    }

    public string AudioMenuText => !DeviceFound
        ? AppStrings.AudioNotConnected
        : Audio?.MenuText ?? AppStrings.AudioUnknown;

    public string BatteryMenuText
    {
        get
        {
            if (!DeviceFound)
            {
                return AppStrings.BatteryNotConnectedMenu;
            }

            if (BatteryUnsupported)
            {
                return AppStrings.BatteryUnsupportedMenu;
            }

            return Battery?.DisplayText ?? AppStrings.BatteryUnknownMenu;
        }
    }

    public string ToConsoleText()
    {
        var sb = new StringBuilder();
        sb.AppendLine(DeviceFound ? "DS5Dongle: found" : "DS5Dongle: not connected");

        if (!string.IsNullOrWhiteSpace(DevicePath))
        {
            sb.AppendLine($"Device: {DevicePath}");
        }

        sb.AppendLine($"Firmware: {FirmwareVersion ?? "unsupported or unavailable"}");
        sb.AppendLine($"RSSI: {(Rssi.HasValue ? Rssi.Value.ToString() : "unsupported or unavailable")}");
        sb.AppendLine(AudioMenuText);
        sb.AppendLine(BatteryMenuText);
        sb.AppendLine(Config is null ? "Config: unsupported or unavailable" : $"Config: v{Config.ConfigVersion} ({Config.LayoutText}), haptics {Config.HapticsGain:0.##}x, polling {Config.PollingRateText}");

        if (!string.IsNullOrWhiteSpace(Error))
        {
            sb.AppendLine($"Last error: {Error}");
        }

        return sb.ToString();
    }
}

/// <summary>
/// Audio gating state from 0xF9 byte 1: bit7 = valid marker, bit0 = controller mic streaming,
/// bit1 = controller speaker driven. Firmware without the byte leaves it 0 (marker unset).
/// </summary>
internal sealed record DongleAudioState(bool MicActive, bool SpeakerActive)
{
    private const byte ValidMarker = 0x80;
    private const byte MicActiveBit = 0x01;
    private const byte SpeakerActiveBit = 0x02;

    public string ShortText => AppStrings.AudioShort(MicActive, SpeakerActive);

    public string MenuText => AppStrings.AudioMenu(ShortText);

    public static DongleAudioState? FromFlags(byte flags)
    {
        return (flags & ValidMarker) == 0
            ? null
            : new DongleAudioState((flags & MicActiveBit) != 0, (flags & SpeakerActiveBit) != 0);
    }

}
