using System.Globalization;

namespace DS5DongleTray;

internal enum AppLanguage
{
    English,
    Korean,
    Russian,
    ChineseSimplified,
    ChineseTraditional,
    French,
    Spanish,
    Japanese
}

/// <summary>
/// UI strings in code rather than .resx, so a single-file publish never produces satellite
/// assembly folders. The language follows the Windows UI language (English for anything
/// unsupported); <c>--lang</c> overrides it. The text itself lives in
/// <c>Localization/Translations.*.cs</c>, one <see cref="LocalizedStrings"/> per language.
/// Log messages, JSON keys and protocol identifiers stay in English and are not routed here.
/// </summary>
internal static class AppStrings
{
    public static IReadOnlyList<AppLanguage> SupportedLanguages { get; } = Enum.GetValues<AppLanguage>();

    public static AppLanguage Language { get; private set; } = Detect(CultureInfo.CurrentUICulture);

    private static LocalizedStrings S => For(Language);

    public static LocalizedStrings For(AppLanguage language) => language switch
    {
        AppLanguage.Korean => Translations.Korean,
        AppLanguage.Russian => Translations.Russian,
        AppLanguage.ChineseSimplified => Translations.ChineseSimplified,
        AppLanguage.ChineseTraditional => Translations.ChineseTraditional,
        AppLanguage.French => Translations.French,
        AppLanguage.Spanish => Translations.Spanish,
        AppLanguage.Japanese => Translations.Japanese,
        _ => Translations.English
    };

    /// <summary>Applies <c>--lang &lt;code&gt;</c> or <c>--lang=&lt;code&gt;</c> when present; unknown codes are ignored.</summary>
    public static void Initialize(string[] args)
    {
        for (var i = 0; i < args.Length; i++)
        {
            string? value = null;
            if (string.Equals(args[i], "--lang", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                value = args[i + 1];
            }
            else if (args[i].StartsWith("--lang=", StringComparison.OrdinalIgnoreCase))
            {
                value = args[i]["--lang=".Length..];
            }

            if (value is not null && TryParseLanguageCode(value, out var language))
            {
                Language = language;
            }
        }
    }

    /// <summary>
    /// Parses a <c>--lang</c> value, case-insensitively: en, ko, ru, fr, es, ja,
    /// zh-hans (zh-cn, zh-sg, zh), zh-hant (zh-tw, zh-hk, zh-mo). '_' is accepted for '-'.
    /// </summary>
    public static bool TryParseLanguageCode(string code, out AppLanguage language)
    {
        AppLanguage? parsed = code.Trim().Replace('_', '-').ToLowerInvariant() switch
        {
            "en" => AppLanguage.English,
            "ko" => AppLanguage.Korean,
            "ru" => AppLanguage.Russian,
            "fr" => AppLanguage.French,
            "es" => AppLanguage.Spanish,
            "ja" => AppLanguage.Japanese,
            "zh-hans" or "zh-cn" or "zh-sg" or "zh" => AppLanguage.ChineseSimplified,
            "zh-hant" or "zh-tw" or "zh-hk" or "zh-mo" => AppLanguage.ChineseTraditional,
            _ => null
        };
        language = parsed ?? AppLanguage.English;
        return parsed.HasValue;
    }

    internal static AppLanguage Detect(CultureInfo culture)
    {
        switch (culture.TwoLetterISOLanguageName.ToLowerInvariant())
        {
            case "ko": return AppLanguage.Korean;
            case "ru": return AppLanguage.Russian;
            case "fr": return AppLanguage.French;
            case "es": return AppLanguage.Spanish;
            case "ja": return AppLanguage.Japanese;
            case "zh": return IsTraditionalChinese(culture) ? AppLanguage.ChineseTraditional : AppLanguage.ChineseSimplified;
            default: return AppLanguage.English;
        }
    }

    /// <summary>zh-TW, zh-HK, zh-MO, zh-Hant(-*) and the legacy zh-CHT are Traditional; every other zh culture is Simplified.</summary>
    private static bool IsTraditionalChinese(CultureInfo culture)
    {
        string[] markers = ["Hant", "TW", "HK", "MO", "CHT"];
        return new[] { culture.Name, culture.Parent.Name, culture.IetfLanguageTag }
            .SelectMany(name => name.Split('-', StringSplitOptions.RemoveEmptyEntries))
            .Any(part => markers.Contains(part, StringComparer.OrdinalIgnoreCase));
    }

    // Static text that is the same in every language.
    public static string GpioPinName(byte pin) => $"GPIO {pin}";

    // ---- common -----------------------------------------------------------
    public static string Unknown => S.Unknown;
    public static string UnknownLower => S.UnknownLower;
    public static string NotDetected => S.NotDetected;
    public static string UnknownValue(byte value) => S.UnknownValue(value);
    public static string Close => S.Close;
    public static string Save => S.Save;
    public static string Cancel => S.Cancel;
    public static string OpenRelease => S.OpenRelease;
    public static string ErrorTitle => S.ErrorTitle;

    // ---- battery / power state -------------------------------------------
    public static string PowerDisconnected => S.PowerDisconnected;
    public static string PowerDischarging => S.PowerDischarging;
    public static string PowerCharging => S.PowerCharging;
    public static string PowerComplete => S.PowerComplete;
    public static string PowerAbnormalVoltage => S.PowerAbnormalVoltage;
    public static string PowerAbnormalTemperature => S.PowerAbnormalTemperature;
    public static string PowerChargingError => S.PowerChargingError;
    public static string ControllerDisconnectedMenu => S.ControllerDisconnectedMenu;
    public static string BatteryUnknownMenu => S.BatteryUnknownMenu;
    public static string BatteryNotConnectedMenu => S.BatteryNotConnectedMenu;
    public static string BatteryUnsupportedMenu => S.BatteryUnsupportedMenu;
    public static string BatteryMenu(byte percent, string state) => S.BatteryMenu(percent, state);

    // ---- tray tooltip / menu ---------------------------------------------
    public static string TooltipStarting => S.TooltipStarting;
    public static string TooltipNotConnected => S.TooltipNotConnected;
    public static string TooltipBatteryUnsupported => S.TooltipBatteryUnsupported;
    public static string TooltipBatteryUnknown => S.TooltipBatteryUnknown;
    public static string TooltipControllerDisconnected => S.TooltipControllerDisconnected;
    public static string TooltipBattery(byte percent, string state) => S.TooltipBattery(percent, state);
    public static string TooltipBatteryLevelUnknown => S.TooltipBatteryLevelUnknown;
    public static string TooltipWakeStandby => S.TooltipWakeStandby;
    public static string AudioNotConnected => S.AudioNotConnected;
    public static string AudioUnknown => S.AudioUnknown;
    public static string AudioShort(bool micActive, bool speakerActive) =>
        S.AudioShort(micActive ? S.AudioActive : S.AudioIdle, speakerActive ? S.AudioActive : S.AudioIdle);
    public static string AudioMenu(string shortText) => S.AudioMenu(shortText);
    public static string AudioActive => S.AudioActive;
    public static string AudioIdle => S.AudioIdle;
    public static string FirmwareMenu(string? version) => S.FirmwareMenu(version ?? S.UnknownLower);
    public static string RssiMenu(int? rssi) => S.RssiMenu(rssi?.ToString() ?? S.UnknownLower);
    public static string MenuRefreshNow => S.MenuRefreshNow;
    public static string MenuSettings => S.MenuSettings;
    public static string MenuUpdateFirmware => S.MenuUpdateFirmware;
    public static string MenuUpdateApp => S.MenuUpdateApp;
    public static string MenuOpenConfigPage => S.MenuOpenConfigPage;
    public static string MenuOpenRepository => S.MenuOpenRepository;
    public static string MenuExit => S.MenuExit;
    public static string FirmwareUpdateChecking => S.FirmwareUpdateChecking;
    public static string FirmwareUpdateAutoCheckOff => S.FirmwareUpdateAutoCheckOff;
    public static string FirmwareUpdateCheckFailed => S.FirmwareUpdateCheckFailed;
    public static string FirmwareUpdateUpToDate => S.FirmwareUpdateUpToDate;
    public static string FirmwareUpdateNotChecked => S.FirmwareUpdateNotChecked;
    public static string FirmwareUpdateUnknown => S.FirmwareUpdateUnknown;
    public static string FirmwareUpdateAvailable(string tag) => S.FirmwareUpdateAvailable(tag);
    public static string AppUpdateChecking => S.AppUpdateChecking;
    public static string AppUpdateAutoCheckOff => S.AppUpdateAutoCheckOff;
    public static string AppUpdateCheckFailed => S.AppUpdateCheckFailed;
    public static string AppUpdateUpToDate => S.AppUpdateUpToDate;
    public static string AppUpdateNotChecked => S.AppUpdateNotChecked;
    public static string AppUpdateUnknown => S.AppUpdateUnknown;
    public static string AppUpdateAvailableMenu(string tag) => S.AppUpdateAvailableMenu(tag);
    public static string SettingsFailedTitle => S.SettingsFailedTitle;
    public static string FirmwareUpdateFailedTitle => S.FirmwareUpdateFailedTitle;
    public static string AppUpdateWindowFailedTitle => S.AppUpdateWindowFailedTitle;

    // ---- config display ---------------------------------------------------
    public static string PollingRealTime => S.PollingRealTime;
    public static string ControllerModeAuto => S.ControllerModeAuto;

    // ---- settings window --------------------------------------------------
    public static string SettingsTitle => S.SettingsTitle;
    public static string TabGeneral => S.TabGeneral;
    public static string TabFirmware => S.TabFirmware;
    public static string TabOverlay => S.TabOverlay;
    public static string GroupFeedback => S.GroupFeedback;
    public static string GroupPerformance => S.GroupPerformance;
    public static string GroupGpio => S.GroupGpio;
    public static string GroupPower => S.GroupPower;
    public static string GroupCompatibility => S.GroupCompatibility;
    public static string GroupProfiles => S.GroupProfiles;
    public static string HapticsGain => S.HapticsGain;
    public static string SpeakerGain => S.SpeakerGain;
    public static string TriggerReduction => S.TriggerReduction;
    public static string AudioBufferLength => S.AudioBufferLength;
    public static string LockVolume => S.LockVolume;
    public static string PollingRateMode => S.PollingRateMode;
    public static string SinglePacketMode => S.SinglePacketMode;
    public static string StatusGpioPin => S.StatusGpioPin;
    public static string StatusGpioMode => S.StatusGpioMode;
    public static string InactiveTime => S.InactiveTime;
    public static string DisconnectOnDock => S.DisconnectOnDock;
    public static string DisablePicoLed => S.DisablePicoLed;
    public static string WakeOnPs => S.WakeOnPs;
    public static string Microphone => S.Microphone;
    public static string SpeakerHeadset => S.SpeakerHeadset;
    public static string ControllerMode => S.ControllerMode;
    public static string EnableUsbSerial => S.EnableUsbSerial;
    public static string Hz250 => S.Hz250;
    public static string Hz500 => S.Hz500;
    public static string Hz1000 => S.Hz1000;
    public static string RouteAuto => S.RouteAuto;
    public static string RouteBuiltIn => S.RouteBuiltIn;
    public static string RouteHeadphone => S.RouteHeadphone;
    public static string RouteDisabled => S.RouteDisabled;
    public static string GpioDisabled => S.GpioDisabled;
    public static string GpioModeHigh => S.GpioModeHigh;
    public static string GpioModePulse => S.GpioModePulse;
    public static string Preset => S.Preset;
    public static string ProfileLoad => S.ProfileLoad;
    public static string ProfileSaveCurrent => S.ProfileSaveCurrent;
    public static string ProfileDelete => S.ProfileDelete;
    public static string Refresh => S.Refresh;
    public static string Apply => S.Apply;
    public static string ReconnectUsb => S.ReconnectUsb;
    public static string ResetDefaults => S.ResetDefaults;
    public static string RequiresV080 => S.RequiresV080;
    public static string SelectGpioPinFirst => S.SelectGpioPinFirst;
    public static string FirmwareLayout(string layout) => S.FirmwareLayout(layout);
    public static string FirmwareLayoutNotDetected(string layout) => S.FirmwareLayoutNotDetected(layout);
    public static string LoadingConfig => S.LoadingConfig;
    public static string ConfigLoaded => S.ConfigLoaded;
    public static string ConfigUnavailable => S.ConfigUnavailable;
    public static string ApplyingConfig => S.ApplyingConfig;
    public static string SavingConfig => S.SavingConfig;
    public static string AppliedToRam => S.AppliedToRam;
    public static string SavedToFlash => S.SavedToFlash;
    public static string ReadBackFailed => S.ReadBackFailed;
    public static string GpioRejected(byte pin) => S.GpioRejected(pin);
    public static string ValuesAdjusted => S.ValuesAdjusted;
    public static string ReconnectRequiredNote => S.ReconnectRequiredNote;
    public static string ReconnectingUsb => S.ReconnectingUsb;
    public static string UsbReconnectRequested => S.UsbReconnectRequested;
    public static string Failed => S.Failed;
    public static string DefaultsLoaded => S.DefaultsLoaded;
    public static string ReconnectRequiredTitle => S.ReconnectRequiredTitle;
    public static string ReconnectRequiredPrompt => S.ReconnectRequiredPrompt;
    public static string ProfilesTitle => S.ProfilesTitle;
    public static string SelectProfileFirst => S.SelectProfileFirst;
    public static string BuiltInProfileReadOnly => S.BuiltInProfileReadOnly;
    public static string BuiltInProfileUndeletable => S.BuiltInProfileUndeletable;
    public static string DeleteProfileTitle => S.DeleteProfileTitle;
    public static string DeleteProfilePrompt(string name) => S.DeleteProfilePrompt(name);
    public static string ProfileLoaded(string name) => S.ProfileLoaded(name);
    public static string ProfileSaved(string name) => S.ProfileSaved(name);
    public static string ProfileDeleted(string name) => S.ProfileDeleted(name);
    public static string SaveProfileTitle => S.SaveProfileTitle;
    public static string ProfileName => S.ProfileName;
    public static string EnterProfileName => S.EnterProfileName;

    // General tab
    public static string GroupWindowsStartup => S.GroupWindowsStartup;
    public static string StartWithWindows => S.StartWithWindows;
    public static string AutoFirmwareUpdateCheck => S.AutoFirmwareUpdateCheck;
    public static string AutoAppUpdateCheck => S.AutoAppUpdateCheck;
    public static string StartupEnabled(string command) => S.StartupEnabled(command);
    public static string StartupDisabled => S.StartupDisabled;
    public static string WindowsStartupTitle => S.WindowsStartupTitle;
    public static string GroupPlanned => S.GroupPlanned;
    public static string PlannedAudioGuard => S.PlannedAudioGuard;

    // Overlay tab
    public static string GroupOverlayTriggers => S.GroupOverlayTriggers;
    public static string OverlayOnLowBattery => S.OverlayOnLowBattery;
    public static string OverlayOnPsButton => S.OverlayOnPsButton;
    public static string OverlayOnChargingChanged => S.OverlayOnChargingChanged;
    public static string OverlayOnTrayClick => S.OverlayOnTrayClick;
    public static string GroupOverlayBehavior => S.GroupOverlayBehavior;
    public static string LowBatteryThreshold => S.LowBatteryThreshold;
    public static string DisplayDuration => S.DisplayDuration;
    public static string OverlayHint => S.OverlayHint;

    // ---- firmware tab help (balloon tooltips) -----------------------------
    public static string HelpHapticsGain => S.HelpHapticsGain;
    public static string HelpSpeakerGain => S.HelpSpeakerGain;
    public static string HelpTriggerReduction => S.HelpTriggerReduction;
    public static string HelpAudioBufferLength => S.HelpAudioBufferLength;
    public static string HelpLockVolume => S.HelpLockVolume;
    public static string HelpPollingRate => S.HelpPollingRate;
    public static string HelpSinglePacket => S.HelpSinglePacket;
    public static string HelpStatusGpioPin => S.HelpStatusGpioPin;
    public static string HelpStatusGpioMode => S.HelpStatusGpioMode;
    public static string HelpInactiveTime => S.HelpInactiveTime;
    public static string HelpDisconnectOnDock => S.HelpDisconnectOnDock;
    public static string HelpDisablePicoLed => S.HelpDisablePicoLed;
    public static string HelpWakeOnPs => S.HelpWakeOnPs;
    public static string HelpAudioRoute => S.HelpAudioRoute;
    public static string HelpControllerMode => S.HelpControllerMode;
    public static string HelpUsbSerial => S.HelpUsbSerial;

    // ---- overlay ------------------------------------------------------------
    public static string OverlayReasonBattery => S.OverlayReasonBattery;
    public static string OverlayReasonChargingChanged => S.OverlayReasonChargingChanged;
    public static string OverlayReasonLowBattery => S.OverlayReasonLowBattery;
    public static string OverlayReasonPsButton => S.OverlayReasonPsButton;
    public static string OverlayNotConnected => S.OverlayNotConnected;
    public static string OverlayBatteryUnknown => S.OverlayBatteryUnknown;

    // ---- firmware update window ---------------------------------------------
    public static string FirmwareUpdateTitle => S.FirmwareUpdateTitle;
    public static string LatestReleaseChecking => S.LatestReleaseChecking;
    public static string CurrentFirmwareChecking => S.CurrentFirmwareChecking;
    public static string FirmwareAssetChecking => S.FirmwareAssetChecking;
    public static string Browse => S.Browse;
    public static string UpdateLatest => S.UpdateLatest;
    public static string DownloadLatest => S.DownloadLatest;
    public static string InstallLocalUf2 => S.InstallLocalUf2;
    public static string EnterBootloader => S.EnterBootloader;
    public static string LatestReleaseWithRepo(string tag, string repository) => S.LatestReleaseWithRepo(tag, repository);
    public static string CurrentFirmware(string? version) => S.CurrentFirmware(version ?? S.NotDetected);
    public static string CurrentFirmwareUnknown => S.CurrentFirmwareUnknown;
    public static string FirmwareAsset(string name) => S.FirmwareAsset(name);
    public static string OfficialUpdateAvailable => S.OfficialUpdateAvailable;
    public static string OfficialUpToDate => S.OfficialUpToDate;
    public static string OfficialNotDetected => S.OfficialNotDetected;
    public static string FirmwareUpToDate => S.FirmwareUpToDate;
    public static string FirmwareNotDetectedConnect => S.FirmwareNotDetectedConnect;
    public static string CustomUpdateAvailable => S.CustomUpdateAvailable;
    public static string CouldNotCheckReleases(string message) => S.CouldNotCheckReleases(message);
    public static string ConfirmCustomUpdate => S.ConfirmCustomUpdate;
    public static string ConfirmOfficialDownload => S.ConfirmOfficialDownload;
    public static string FirmwareUpdateDialogTitle => S.FirmwareUpdateDialogTitle;
    public static string UpdatedWith(string asset) => S.UpdatedWith(asset);
    public static string DownloadedFlashManually(string asset) => S.DownloadedFlashManually(asset);
    public static string UpdateFailed(string message) => S.UpdateFailed(message);
    public static string FirmwareUpdateFailedDialogTitle => S.FirmwareUpdateFailedDialogTitle;
    public static string SelectUf2Title => S.SelectUf2Title;
    public static string Uf2Filter => S.Uf2Filter;
    public static string OpeningFilePicker => S.OpeningFilePicker;
    public static string ReadyToInstallUf2 => S.ReadyToInstallUf2;
    public static string FileSelectionCanceled => S.FileSelectionCanceled;
    public static string FilePickerFailed(string message) => S.FilePickerFailed(message);
    public static string FilePickerFailedTitle => S.FilePickerFailedTitle;
    public static string SelectUf2First => S.SelectUf2First;
    public static string LocalFirmwareTitle => S.LocalFirmwareTitle;
    public static string ConfirmInstallLocal(string path) => S.ConfirmInstallLocal(path);
    public static string InstallSelectedFirmwareTitle => S.InstallSelectedFirmwareTitle;
    public static string InstalledTo(string file, string destination) => S.InstalledTo(file, destination);
    public static string ManualUpdateFailed(string message) => S.ManualUpdateFailed(message);
    public static string ManualUpdateFailedTitle => S.ManualUpdateFailedTitle;
    public static string ConfirmEnterBootloader => S.ConfirmEnterBootloader;
    public static string EnterBootloaderTitle => S.EnterBootloaderTitle;
    public static string BootloaderFailed(string message) => S.BootloaderFailed(message);
    public static string BootloaderFailedTitle => S.BootloaderFailedTitle;

    // FirmwareUpdater / DongleHidClient messages that reach the UI
    public static string NoStandardFirmwareAsset => S.NoStandardFirmwareAsset;
    public static string CheckingLatestRelease => S.CheckingLatestRelease;
    public static string Downloading(string name) => S.Downloading(name);
    public static string DownloadedTo(string path) => S.DownloadedTo(path);
    public static string FirmwarePathEmpty => S.FirmwarePathEmpty;
    public static string FirmwareFileNotFound => S.FirmwareFileNotFound;
    public static string SelectUf2File => S.SelectUf2File;
    public static string RequestingBootloader => S.RequestingBootloader;
    public static string WaitingForUf2Drive => S.WaitingForUf2Drive;
    public static string Uf2DriveNotDetected => S.Uf2DriveNotDetected;
    public static string Uf2DriveDetected => S.Uf2DriveDetected;
    public static string CopyingFirmwareTo(string drive) => S.CopyingFirmwareTo(drive);
    public static string FirmwareCopiedWaiting => S.FirmwareCopiedWaiting;
    public static string DongleNotFound => S.DongleNotFound;
    public static string BootloaderRequiresCustom(string? version) => S.BootloaderRequiresCustom(version ?? S.UnknownLower);

    // ---- app update window --------------------------------------------------
    public static string AppUpdateTitle => S.AppUpdateTitle;
    public static string CurrentApp(string version) => S.CurrentApp(version);
    public static string LatestRelease(string tag) => S.LatestRelease(tag);
    public static string AssetChecking => S.AssetChecking;
    public static string Asset(string name) => S.Asset(name);
    public static string UpdateApp => S.UpdateApp;
    public static string Download => S.Download;
    public static string AppUpdateAvailableRestart => S.AppUpdateAvailableRestart;
    public static string AppUpdateAvailableNoSelfUpdate(string reason) => S.AppUpdateAvailableNoSelfUpdate(reason);
    public static string AppUpToDate => S.AppUpToDate;
    public static string CouldNotCheckAppReleases(string message) => S.CouldNotCheckAppReleases(message);
    public static string AppUpdateDialogTitle => S.AppUpdateDialogTitle;
    public static string ConfirmAppUpdate => S.ConfirmAppUpdate;
    public static string UpdateAppTitle => S.UpdateAppTitle;
    public static string StartingUpdater => S.StartingUpdater;
    public static string AppUpdateFailed(string message) => S.AppUpdateFailed(message);
    public static string AppUpdateFailedTitle => S.AppUpdateFailedTitle;
    public static string DownloadFailed(string message) => S.DownloadFailed(message);
    public static string AppDownloadFailedTitle => S.AppDownloadFailedTitle;

    // AppUpdater messages that reach the UI
    public static string NoWindowsExeAsset => S.NoWindowsExeAsset;
    public static string VerifyingSha256 => S.VerifyingSha256;
    public static string NotStandaloneExe => S.NotStandaloneExe;
    public static string UnexpectedExecutableName(string name) => S.UnexpectedExecutableName(name);
    public static string ExeDirectoryUnknown => S.ExeDirectoryUnknown;
    public static string ExeDirectoryNotWritable(string message) => S.ExeDirectoryNotWritable(message);
    public static string ExePathUnknown => S.ExePathUnknown;
    public static string ChecksumInvalid => S.ChecksumInvalid;
    public static string ChecksumMismatch => S.ChecksumMismatch;
    public static string StartupKeyUnavailable => S.StartupKeyUnavailable;
}
