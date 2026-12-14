namespace DS5DongleTray;

/// <summary>
/// Every user-facing string, one instance per language (see <c>Translations.*.cs</c>).
/// All members are <c>required</c>, so a language that misses a key fails to compile (CS9035).
/// Parameterised entries are delegates so each language can reorder its placeholders.
/// </summary>
internal sealed class LocalizedStrings
{
    // ---- common -----------------------------------------------------------
    public required string Unknown { get; init; }
    public required string UnknownLower { get; init; }
    public required string NotDetected { get; init; }
    public required Func<byte, string> UnknownValue { get; init; }
    public required string Close { get; init; }
    public required string Save { get; init; }
    public required string Cancel { get; init; }
    public required string OpenRelease { get; init; }
    public required string ErrorTitle { get; init; }

    // ---- battery / power state -------------------------------------------
    public required string PowerDisconnected { get; init; }
    public required string PowerDischarging { get; init; }
    public required string PowerCharging { get; init; }
    public required string PowerComplete { get; init; }
    public required string PowerAbnormalVoltage { get; init; }
    public required string PowerAbnormalTemperature { get; init; }
    public required string PowerChargingError { get; init; }
    public required string ControllerDisconnectedMenu { get; init; }
    public required string BatteryUnknownMenu { get; init; }
    public required string BatteryNotConnectedMenu { get; init; }
    public required string BatteryUnsupportedMenu { get; init; }
    public required Func<byte, string, string> BatteryMenu { get; init; }

    // ---- tray tooltip / menu ---------------------------------------------
    public required string TooltipStarting { get; init; }
    public required string TooltipNotConnected { get; init; }
    public required string TooltipBatteryUnsupported { get; init; }
    public required string TooltipBatteryUnknown { get; init; }
    public required string TooltipControllerDisconnected { get; init; }
    public required Func<byte, string, string> TooltipBattery { get; init; }
    public required string TooltipBatteryLevelUnknown { get; init; }
    public required string TooltipWakeStandby { get; init; }
    public required string AudioNotConnected { get; init; }
    public required string AudioUnknown { get; init; }
    public required Func<string, string, string> AudioShort { get; init; }
    public required Func<string, string> AudioMenu { get; init; }
    public required string AudioActive { get; init; }
    public required string AudioIdle { get; init; }
    public required Func<string, string> FirmwareMenu { get; init; }
    public required Func<string, string> RssiMenu { get; init; }
    public required string MenuRefreshNow { get; init; }
    public required string MenuSettings { get; init; }
    public required string MenuUpdateFirmware { get; init; }
    public required string MenuUpdateApp { get; init; }
    public required string MenuOpenConfigPage { get; init; }
    public required string MenuOpenRepository { get; init; }
    public required string MenuExit { get; init; }
    public required string FirmwareUpdateChecking { get; init; }
    public required string FirmwareUpdateAutoCheckOff { get; init; }
    public required string FirmwareUpdateCheckFailed { get; init; }
    public required string FirmwareUpdateUpToDate { get; init; }
    public required string FirmwareUpdateNotChecked { get; init; }
    public required string FirmwareUpdateUnknown { get; init; }
    public required Func<string, string> FirmwareUpdateAvailable { get; init; }
    public required string AppUpdateChecking { get; init; }
    public required string AppUpdateAutoCheckOff { get; init; }
    public required string AppUpdateCheckFailed { get; init; }
    public required string AppUpdateUpToDate { get; init; }
    public required string AppUpdateNotChecked { get; init; }
    public required string AppUpdateUnknown { get; init; }
    public required Func<string, string> AppUpdateAvailableMenu { get; init; }
    public required string SettingsFailedTitle { get; init; }
    public required string FirmwareUpdateFailedTitle { get; init; }
    public required string AppUpdateWindowFailedTitle { get; init; }

    // ---- config display ---------------------------------------------------
    public required string PollingRealTime { get; init; }
    public required string ControllerModeAuto { get; init; }

    // ---- settings window --------------------------------------------------
    public required string SettingsTitle { get; init; }
    public required string TabGeneral { get; init; }
    public required string TabFirmware { get; init; }
    public required string TabOverlay { get; init; }
    public required string GroupFeedback { get; init; }
    public required string GroupPerformance { get; init; }
    public required string GroupGpio { get; init; }
    public required string GroupPower { get; init; }
    public required string GroupCompatibility { get; init; }
    public required string GroupProfiles { get; init; }
    public required string HapticsGain { get; init; }
    public required string SpeakerGain { get; init; }
    public required string TriggerReduction { get; init; }
    public required string AudioBufferLength { get; init; }
    public required string LockVolume { get; init; }
    public required string PollingRateMode { get; init; }
    public required string SinglePacketMode { get; init; }
    public required string StatusGpioPin { get; init; }
    public required string StatusGpioMode { get; init; }
    public required string InactiveTime { get; init; }
    public required string DisconnectOnDock { get; init; }
    public required string DisablePicoLed { get; init; }
    public required string WakeOnPs { get; init; }
    public required string Microphone { get; init; }
    public required string SpeakerHeadset { get; init; }
    public required string ControllerMode { get; init; }
    public required string EnableUsbSerial { get; init; }
    public required string Hz250 { get; init; }
    public required string Hz500 { get; init; }
    public required string Hz1000 { get; init; }
    public required string RouteAuto { get; init; }
    public required string RouteBuiltIn { get; init; }
    public required string RouteHeadphone { get; init; }
    public required string RouteDisabled { get; init; }
    public required string GpioDisabled { get; init; }
    public required string GpioModeHigh { get; init; }
    public required string GpioModePulse { get; init; }
    public required string Preset { get; init; }
    public required string ProfileLoad { get; init; }
    public required string ProfileSaveCurrent { get; init; }
    public required string ProfileDelete { get; init; }
    public required string Refresh { get; init; }
    public required string Apply { get; init; }
    public required string ReconnectUsb { get; init; }
    public required string ResetDefaults { get; init; }
    public required string RequiresV080 { get; init; }
    public required string SelectGpioPinFirst { get; init; }
    public required Func<string, string> FirmwareLayout { get; init; }
    public required Func<string, string> FirmwareLayoutNotDetected { get; init; }
    public required string LoadingConfig { get; init; }
    public required string ConfigLoaded { get; init; }
    public required string ConfigUnavailable { get; init; }
    public required string ApplyingConfig { get; init; }
    public required string SavingConfig { get; init; }
    public required string AppliedToRam { get; init; }
    public required string SavedToFlash { get; init; }
    public required string ReadBackFailed { get; init; }
    public required Func<byte, string> GpioRejected { get; init; }
    public required string ValuesAdjusted { get; init; }
    public required string ReconnectRequiredNote { get; init; }
    public required string ReconnectingUsb { get; init; }
    public required string UsbReconnectRequested { get; init; }
    public required string Failed { get; init; }
    public required string DefaultsLoaded { get; init; }
    public required string ReconnectRequiredTitle { get; init; }
    public required string ReconnectRequiredPrompt { get; init; }
    public required string ProfilesTitle { get; init; }
    public required string SelectProfileFirst { get; init; }
    public required string BuiltInProfileReadOnly { get; init; }
    public required string BuiltInProfileUndeletable { get; init; }
    public required string DeleteProfileTitle { get; init; }
    public required Func<string, string> DeleteProfilePrompt { get; init; }
    public required Func<string, string> ProfileLoaded { get; init; }
    public required Func<string, string> ProfileSaved { get; init; }
    public required Func<string, string> ProfileDeleted { get; init; }
    public required string SaveProfileTitle { get; init; }
    public required string ProfileName { get; init; }
    public required string EnterProfileName { get; init; }

    // General tab
    public required string GroupWindowsStartup { get; init; }
    public required string StartWithWindows { get; init; }
    public required string AutoFirmwareUpdateCheck { get; init; }
    public required string AutoAppUpdateCheck { get; init; }
    public required Func<string, string> StartupEnabled { get; init; }
    public required string StartupDisabled { get; init; }
    public required string WindowsStartupTitle { get; init; }
    public required string GroupPlanned { get; init; }
    public required string PlannedAudioGuard { get; init; }

    // Overlay tab
    public required string GroupOverlayTriggers { get; init; }
    public required string OverlayOnLowBattery { get; init; }
    public required string OverlayOnPsButton { get; init; }
    public required string OverlayOnChargingChanged { get; init; }
    public required string OverlayOnTrayClick { get; init; }
    public required string GroupOverlayBehavior { get; init; }
    public required string LowBatteryThreshold { get; init; }
    public required string DisplayDuration { get; init; }
    public required string OverlayHint { get; init; }

    // ---- firmware tab help (balloon tooltips) -----------------------------
    public required string HelpHapticsGain { get; init; }
    public required string HelpSpeakerGain { get; init; }
    public required string HelpTriggerReduction { get; init; }
    public required string HelpAudioBufferLength { get; init; }
    public required string HelpLockVolume { get; init; }
    public required string HelpPollingRate { get; init; }
    public required string HelpSinglePacket { get; init; }
    public required string HelpStatusGpioPin { get; init; }
    public required string HelpStatusGpioMode { get; init; }
    public required string HelpInactiveTime { get; init; }
    public required string HelpDisconnectOnDock { get; init; }
    public required string HelpDisablePicoLed { get; init; }
    public required string HelpWakeOnPs { get; init; }
    public required string HelpAudioRoute { get; init; }
    public required string HelpControllerMode { get; init; }
    public required string HelpUsbSerial { get; init; }

    // ---- overlay ------------------------------------------------------------
    public required string OverlayReasonBattery { get; init; }
    public required string OverlayReasonChargingChanged { get; init; }
    public required string OverlayReasonLowBattery { get; init; }
    public required string OverlayReasonPsButton { get; init; }
    public required string OverlayNotConnected { get; init; }
    public required string OverlayBatteryUnknown { get; init; }

    // ---- firmware update window ---------------------------------------------
    public required string FirmwareUpdateTitle { get; init; }
    public required string LatestReleaseChecking { get; init; }
    public required string CurrentFirmwareChecking { get; init; }
    public required string FirmwareAssetChecking { get; init; }
    public required string Browse { get; init; }
    public required string UpdateLatest { get; init; }
    public required string DownloadLatest { get; init; }
    public required string InstallLocalUf2 { get; init; }
    public required string EnterBootloader { get; init; }
    public required Func<string, string, string> LatestReleaseWithRepo { get; init; }
    public required Func<string, string> CurrentFirmware { get; init; }
    public required string CurrentFirmwareUnknown { get; init; }
    public required Func<string, string> FirmwareAsset { get; init; }
    public required string OfficialUpdateAvailable { get; init; }
    public required string OfficialUpToDate { get; init; }
    public required string OfficialNotDetected { get; init; }
    public required string FirmwareUpToDate { get; init; }
    public required string FirmwareNotDetectedConnect { get; init; }
    public required string CustomUpdateAvailable { get; init; }
    public required Func<string, string> CouldNotCheckReleases { get; init; }
    public required string ConfirmCustomUpdate { get; init; }
    public required string ConfirmOfficialDownload { get; init; }
    public required string FirmwareUpdateDialogTitle { get; init; }
    public required Func<string, string> UpdatedWith { get; init; }
    public required Func<string, string> DownloadedFlashManually { get; init; }
    public required Func<string, string> UpdateFailed { get; init; }
    public required string FirmwareUpdateFailedDialogTitle { get; init; }
    public required string SelectUf2Title { get; init; }
    public required string Uf2Filter { get; init; }
    public required string OpeningFilePicker { get; init; }
    public required string ReadyToInstallUf2 { get; init; }
    public required string FileSelectionCanceled { get; init; }
    public required Func<string, string> FilePickerFailed { get; init; }
    public required string FilePickerFailedTitle { get; init; }
    public required string SelectUf2First { get; init; }
    public required string LocalFirmwareTitle { get; init; }
    public required Func<string, string> ConfirmInstallLocal { get; init; }
    public required string InstallSelectedFirmwareTitle { get; init; }
    public required Func<string, string, string> InstalledTo { get; init; }
    public required Func<string, string> ManualUpdateFailed { get; init; }
    public required string ManualUpdateFailedTitle { get; init; }
    public required string ConfirmEnterBootloader { get; init; }
    public required string EnterBootloaderTitle { get; init; }
    public required Func<string, string> BootloaderFailed { get; init; }
    public required string BootloaderFailedTitle { get; init; }

    // FirmwareUpdater / DongleHidClient messages that reach the UI
    public required string NoStandardFirmwareAsset { get; init; }
    public required string CheckingLatestRelease { get; init; }
    public required Func<string, string> Downloading { get; init; }
    public required Func<string, string> DownloadedTo { get; init; }
    public required string FirmwarePathEmpty { get; init; }
    public required string FirmwareFileNotFound { get; init; }
    public required string SelectUf2File { get; init; }
    public required string RequestingBootloader { get; init; }
    public required string WaitingForUf2Drive { get; init; }
    public required string Uf2DriveNotDetected { get; init; }
    public required string Uf2DriveDetected { get; init; }
    public required Func<string, string> CopyingFirmwareTo { get; init; }
    public required string FirmwareCopiedWaiting { get; init; }
    public required string DongleNotFound { get; init; }
    public required Func<string, string> BootloaderRequiresCustom { get; init; }

    // ---- app update window --------------------------------------------------
    public required string AppUpdateTitle { get; init; }
    public required Func<string, string> CurrentApp { get; init; }
    public required Func<string, string> LatestRelease { get; init; }
    public required string AssetChecking { get; init; }
    public required Func<string, string> Asset { get; init; }
    public required string UpdateApp { get; init; }
    public required string Download { get; init; }
    public required string AppUpdateAvailableRestart { get; init; }
    public required Func<string, string> AppUpdateAvailableNoSelfUpdate { get; init; }
    public required string AppUpToDate { get; init; }
    public required Func<string, string> CouldNotCheckAppReleases { get; init; }
    public required string AppUpdateDialogTitle { get; init; }
    public required string ConfirmAppUpdate { get; init; }
    public required string UpdateAppTitle { get; init; }
    public required string StartingUpdater { get; init; }
    public required Func<string, string> AppUpdateFailed { get; init; }
    public required string AppUpdateFailedTitle { get; init; }
    public required Func<string, string> DownloadFailed { get; init; }
    public required string AppDownloadFailedTitle { get; init; }

    // AppUpdater messages that reach the UI
    public required string NoWindowsExeAsset { get; init; }
    public required string VerifyingSha256 { get; init; }
    public required string NotStandaloneExe { get; init; }
    public required Func<string, string> UnexpectedExecutableName { get; init; }
    public required string ExeDirectoryUnknown { get; init; }
    public required Func<string, string> ExeDirectoryNotWritable { get; init; }
    public required string ExePathUnknown { get; init; }
    public required string ChecksumInvalid { get; init; }
    public required string ChecksumMismatch { get; init; }
    public required string StartupKeyUnavailable { get; init; }
}
