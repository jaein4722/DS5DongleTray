using System.Drawing;
using System.Windows.Forms;

namespace DS5DongleTray;

internal sealed class SettingsForm : Form
{
    private const string BuiltInDefaultProfileName = "Default";

    // Layout metrics. Column widths grow with the localized text (see the constructor); these are the minimums.
    private const int PageMargin = 16;
    private const int ColumnGap = 16;
    private const int MinColumnWidth = 296;
    private const int RowLeft = 14;
    private const int RowRight = 14;
    private const int RowGap = 6;
    private const int MinLabelColumn = 120;
    private const int MinChoiceColumn = 134;
    private const int ProfileInputWidth = 178;
    private static readonly IReadOnlyDictionary<string, DongleConfig> BuiltInProfiles =
        new Dictionary<string, DongleConfig>(StringComparer.OrdinalIgnoreCase)
        {
            [BuiltInDefaultProfileName] = DongleConfig.WebConfigDefault
        };

    private readonly DongleHidClient client;
    private readonly AppSettings appSettings;
    private readonly SliderInput hapticsGainInput;
    private readonly SliderInput speakerGainInput;
    private readonly SliderInput triggerReductionInput;
    private readonly SliderInput inactiveTimeInput;
    private readonly SliderInput audioBufferInput;
    private readonly CheckBox overlayLowBatteryInput;
    private readonly CheckBox overlayPsButtonInput;
    private readonly CheckBox overlayChargingChangedInput;
    private readonly CheckBox overlayTrayLeftClickInput;
    private readonly NumericUpDown overlayLowBatteryThresholdInput;
    private readonly NumericUpDown overlayDisplaySecondsInput;
    private readonly CheckBox startWithWindowsInput;
    private readonly CheckBox automaticUpdateCheckInput;
    private readonly CheckBox automaticAppUpdateCheckInput;
    private readonly Label startupStatusLabel;
    private readonly ComboBox profileInput;

    // Properties rather than static fields so the text follows the language chosen at startup.
    private static ChoiceItem[] PollingChoicesV080 =>
        [new(0, AppStrings.Hz250), new(1, AppStrings.Hz500), new(2, AppStrings.Hz1000), new(3, AppStrings.PollingRealTime)];
    private static ChoiceItem[] PollingChoicesLegacy =>
        [new(0, AppStrings.Hz250), new(1, AppStrings.Hz500), new(2, AppStrings.PollingRealTime)];
    private static ChoiceItem[] AudioRouteChoicesV080 =>
        [new(0, AppStrings.RouteAuto), new(1, AppStrings.RouteBuiltIn), new(2, AppStrings.RouteHeadphone), new(DongleConfig.MicSpeakerDisabled, AppStrings.RouteDisabled)];
    private static ChoiceItem[] AudioRouteChoicesLegacy =>
        [new(0, AppStrings.RouteAuto), new(DongleConfig.MicSpeakerDisabled, AppStrings.RouteDisabled)];
    private static ChoiceItem[] StatusGpioModeChoices =>
        [new(0, AppStrings.GpioModeHigh), new(1, AppStrings.GpioModePulse)];
    private static ChoiceItem[] StatusGpioPinChoices =>
        [new(DongleConfig.StatusGpioDisabled, AppStrings.GpioDisabled), .. Enumerable.Range(0, 30).Select(pin => new ChoiceItem((byte)pin, AppStrings.GpioPinName((byte)pin)))];

    private readonly CheckBox disablePicoLedInput;
    private readonly ComboBox micSelectInput;
    private readonly ComboBox speakerSelectInput;
    private readonly CheckBox enableWakeInput;
    private readonly CheckBox enableUsbSerialInput;
    private readonly ComboBox pollingRateInput;
    private readonly ComboBox controllerModeInput;
    private readonly CheckBox lockVolumeInput;
    private readonly CheckBox singlePacketInput;
    private readonly CheckBox disconnectOnDockInput;
    private readonly ComboBox statusGpioPinInput;
    private readonly ComboBox statusGpioModeInput;
    private readonly Control[] v080Controls;
    private readonly Dictionary<Control, HelpItem> helpItems = new();
    private readonly Dictionary<Control, string> currentHelpText = new();
    private Control? disabledHoverControl;
    private Control? disabledHoverOwner;
    private readonly Label layoutLabel;

    // Standard rectangular tooltip (rounded on Windows 11), shown on item titles only.
    private readonly ToolTip toolTip = new()
    {
        IsBalloon = false,
        AutoPopDelay = 15000,
        InitialDelay = 250,
        ReshowDelay = 100,
        ShowAlways = true
    };
    private readonly Label statusLabel;
    private DongleConfig? currentConfig;
    private DongleConfig? lastSavedConfig;
    private DongleConfigLayout? configuredLayout;
    private bool layoutDetected;
    private bool loading;
    private bool loadingOverlaySettings;

    public SettingsForm(DongleHidClient client, AppSettings appSettings)
    {
        this.client = client;
        this.appSettings = appSettings;

        Text = AppStrings.SettingsTitle;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterScreen;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = true;

        hapticsGainInput = new SliderInput(AppStrings.HapticsGain, 1.00m, 2.00m, 0.05m, 2);
        speakerGainInput = new SliderInput(AppStrings.SpeakerGain, 0m, 7m, 1m, 0);
        triggerReductionInput = new SliderInput(AppStrings.TriggerReduction, 0m, 10m, 1m, 0);
        audioBufferInput = new SliderInput(AppStrings.AudioBufferLength, 16m, 127m, 1m, 0);
        inactiveTimeInput = new SliderInput(AppStrings.InactiveTime, 0m, 60m, 1m, 0);
        disablePicoLedInput = new CheckBox { Text = AppStrings.DisablePicoLed, AutoSize = true };
        micSelectInput = NewComboBox([]);
        speakerSelectInput = NewComboBox([]);
        enableWakeInput = new CheckBox { Text = AppStrings.WakeOnPs, AutoSize = true };
        enableUsbSerialInput = new CheckBox { Text = AppStrings.EnableUsbSerial, AutoSize = true };
        pollingRateInput = NewComboBox([]);
        controllerModeInput = NewComboBox(["DualSense", "DualSense Edge", AppStrings.ControllerModeAuto]);
        lockVolumeInput = new CheckBox { Text = AppStrings.LockVolume, AutoSize = true };
        singlePacketInput = new CheckBox { Text = AppStrings.SinglePacketMode, AutoSize = true };
        disconnectOnDockInput = new CheckBox { Text = AppStrings.DisconnectOnDock, AutoSize = true };
        statusGpioPinInput = NewComboBox([]);
        statusGpioModeInput = NewComboBox([]);
        SetChoices(statusGpioPinInput, StatusGpioPinChoices);
        SetChoices(statusGpioModeInput, StatusGpioModeChoices);
        statusGpioPinInput.SelectedIndexChanged += (_, _) => UpdateStatusGpioModeEnabled();

        // On Legacy072 these are disabled and their help gains the "Requires firmware v0.8.0+" notice.
        v080Controls = [lockVolumeInput, singlePacketInput, disconnectOnDockInput, statusGpioPinInput, statusGpioModeInput];
        layoutLabel = new Label
        {
            AutoSize = false,
            Location = new Point(16, 676),
            Height = 20,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = SystemColors.GrayText
        };

        overlayLowBatteryInput = new CheckBox { Text = AppStrings.OverlayOnLowBattery, AutoSize = true };
        overlayPsButtonInput = new CheckBox { Text = AppStrings.OverlayOnPsButton, AutoSize = true };
        overlayChargingChangedInput = new CheckBox { Text = AppStrings.OverlayOnChargingChanged, AutoSize = true };
        overlayTrayLeftClickInput = new CheckBox { Text = AppStrings.OverlayOnTrayClick, AutoSize = true };
        overlayLowBatteryThresholdInput = NewNumericInput(10, 50, 10);
        overlayDisplaySecondsInput = NewNumericInput(1, 10, 1);
        startWithWindowsInput = new CheckBox { Text = AppStrings.StartWithWindows, AutoSize = true };
        automaticUpdateCheckInput = new CheckBox { Text = AppStrings.AutoFirmwareUpdateCheck, AutoSize = true };
        automaticAppUpdateCheckInput = new CheckBox { Text = AppStrings.AutoAppUpdateCheck, AutoSize = true };
        startupStatusLabel = new Label
        {
            AutoSize = false,
            Location = new Point(20, 118),
            Height = 64,
            TextAlign = ContentAlignment.MiddleLeft
        };
        profileInput = NewComboBox([]);
        profileInput.DropDownStyle = ComboBoxStyle.DropDown;

        // Title labels of the label + choice rows, and the buttons, exist before layout so their text can be measured.
        var pollingLabel = NewLabel(AppStrings.PollingRateMode);
        var gpioPinLabel = NewLabel(AppStrings.StatusGpioPin);
        var gpioModeLabel = NewLabel(AppStrings.StatusGpioMode);
        var micLabel = NewLabel(AppStrings.Microphone);
        var speakerLabel = NewLabel(AppStrings.SpeakerHeadset);
        var controllerLabel = NewLabel(AppStrings.ControllerMode);
        var profileLabel = NewLabel(AppStrings.Preset);
        var loadProfileButton = new Button { Text = AppStrings.ProfileLoad, Height = 28 };
        var saveProfileButton = new Button { Text = AppStrings.ProfileSaveCurrent, Height = 28 };
        var deleteProfileButton = new Button { Text = AppStrings.ProfileDelete, Height = 28 };
        var refreshButton = new Button { Text = AppStrings.Refresh, Height = 30 };
        var applyButton = new Button { Text = AppStrings.Apply, Height = 30 };
        var saveButton = new Button { Text = AppStrings.Save, Height = 30 };
        var reconnectButton = new Button { Text = AppStrings.ReconnectUsb, Height = 30 };
        var resetButton = new Button { Text = AppStrings.ResetDefaults, Height = 30 };
        var closeButton = new Button { Text = AppStrings.Close, Height = 30 };
        Button[] profileButtons = [loadProfileButton, saveProfileButton, deleteProfileButton];
        Button[] actionButtons = [refreshButton, applyButton, saveButton, reconnectButton, resetButton];

        // Both Firmware columns share one width: the original 296 px, or wider when a localized label, choice,
        // checkbox, slider title or button row needs it (ru/fr/es). The General and Overlay tabs follow the same width.
        Label[] rowLabels = [pollingLabel, gpioPinLabel, gpioModeLabel, micLabel, speakerLabel, controllerLabel];
        var labelColumn = Math.Max(MinLabelColumn, rowLabels.Max(label => LayoutHelper.TextWidth(label.Text, label.Font)) + 4);
        var choiceTexts = PollingChoicesV080.Concat(AudioRouteChoicesV080).Concat(StatusGpioModeChoices).Concat(StatusGpioPinChoices)
            .Select(choice => choice.Text)
            .Concat(controllerModeInput.Items.Cast<object>().Select(item => item.ToString() ?? ""));
        var choiceColumn = Math.Max(MinChoiceColumn, LayoutHelper.ComboWidth(Font, choiceTexts));
        CheckBox[] firmwareCheckBoxes = [lockVolumeInput, singlePacketInput, disconnectOnDockInput, disablePicoLedInput, enableWakeInput, enableUsbSerialInput];
        SliderInput[] sliders = [hapticsGainInput, speakerGainInput, triggerReductionInput, audioBufferInput, inactiveTimeInput];
        var columnWidth = new[]
        {
            MinColumnWidth,
            RowLeft + labelColumn + RowGap + choiceColumn + RowRight,
            RowLeft + firmwareCheckBoxes.Max(LayoutHelper.CheckBoxWidth) + RowRight,
            RowLeft + sliders.Max(slider => slider.TitleTextWidth) + RowRight
        }.Max();
        var contentWidth = new[]
        {
            columnWidth * 2 + ColumnGap,
            RowLeft + LayoutHelper.TextWidth(profileLabel.Text, profileLabel.Font) + 8 + ProfileInputWidth + 10
                + LayoutHelper.FlowWidth(8, 76, profileButtons) + RowRight,
            LayoutHelper.FlowWidth(6, 84, actionButtons),
            GeneralAndOverlayRequiredWidth()
        }.Max();
        columnWidth = (contentWidth - ColumnGap + 1) / 2;
        contentWidth = columnWidth * 2 + ColumnGap;
        var rightColumnX = PageMargin + columnWidth + ColumnGap;

        ClientSize = new Size(contentWidth + 56, 790);
        var tabs = new TabControl { Location = new Point(12, 12), Size = new Size(contentWidth + 32, 730) };
        var generalPage = new TabPage(AppStrings.TabGeneral);
        var firmwarePage = new TabPage(AppStrings.TabFirmware);
        var overlayPage = new TabPage(AppStrings.TabOverlay);
        tabs.TabPages.AddRange([generalPage, firmwarePage, overlayPage]);

        // Firmware tab follows the official v0.8 web config page.
        // Left column: Feedback output, Performance, GPIO integration.
        foreach (var slider in sliders)
        {
            slider.SetWidth(columnWidth - RowLeft - RowRight);
        }

        var feedbackGroup = NewGroup(AppStrings.GroupFeedback, new Point(PageMargin, 16), new Size(columnWidth, 276));
        hapticsGainInput.Location = new Point(RowLeft, 28);
        speakerGainInput.Location = new Point(RowLeft, 82);
        triggerReductionInput.Location = new Point(RowLeft, 136);
        audioBufferInput.Location = new Point(RowLeft, 190);
        lockVolumeInput.Location = new Point(RowLeft, 244);
        feedbackGroup.Controls.AddRange([hapticsGainInput, speakerGainInput, triggerReductionInput, audioBufferInput, lockVolumeInput]);

        var performanceGroup = NewGroup(AppStrings.GroupPerformance, new Point(PageMargin, 302), new Size(columnWidth, 92));
        PlaceRow(pollingLabel, pollingRateInput, 24, labelColumn, columnWidth);
        singlePacketInput.Location = new Point(RowLeft, 60);
        performanceGroup.Controls.AddRange([pollingLabel, pollingRateInput, singlePacketInput]);

        var gpioGroup = NewGroup(AppStrings.GroupGpio, new Point(PageMargin, 404), new Size(columnWidth, 96));
        PlaceRow(gpioPinLabel, statusGpioPinInput, 24, labelColumn, columnWidth);
        PlaceRow(gpioModeLabel, statusGpioModeInput, 58, labelColumn, columnWidth);
        gpioGroup.Controls.AddRange([gpioPinLabel, statusGpioPinInput, gpioModeLabel, statusGpioModeInput]);

        // Right column: Power & indicators, Compatibility. Their bottoms line up with Performance and GPIO integration.
        var powerGroup = NewGroup(AppStrings.GroupPower, new Point(rightColumnX, 16), new Size(columnWidth, 378));
        inactiveTimeInput.Location = new Point(RowLeft, 28);
        disconnectOnDockInput.Location = new Point(RowLeft, 96);
        disablePicoLedInput.Location = new Point(RowLeft, 140);
        enableWakeInput.Location = new Point(RowLeft, 184);
        PlaceRow(micLabel, micSelectInput, 230, labelColumn, columnWidth);
        PlaceRow(speakerLabel, speakerSelectInput, 278, labelColumn, columnWidth);
        powerGroup.Controls.AddRange([
            inactiveTimeInput,
            disconnectOnDockInput,
            disablePicoLedInput,
            enableWakeInput,
            micLabel,
            micSelectInput,
            speakerLabel,
            speakerSelectInput
        ]);

        var compatibilityGroup = NewGroup(AppStrings.GroupCompatibility, new Point(rightColumnX, 404), new Size(columnWidth, 96));
        PlaceRow(controllerLabel, controllerModeInput, 24, labelColumn, columnWidth);
        enableUsbSerialInput.Location = new Point(RowLeft, 60);
        compatibilityGroup.Controls.AddRange([controllerLabel, controllerModeInput, enableUsbSerialInput]);

        // Help is attached to each item's title only: the title Label, or the CheckBox whose text is the title.
        // Value inputs (TrackBar, NumericUpDown, ComboBox) carry no tooltip. Labels never get disabled, so the
        // help stays reachable while an input such as Status GPIO mode is disabled.
        RegisterHelp(hapticsGainInput, AppStrings.HelpHapticsGain, hapticsGainInput.TitleLabel);
        RegisterHelp(speakerGainInput, AppStrings.HelpSpeakerGain, speakerGainInput.TitleLabel);
        RegisterHelp(triggerReductionInput, AppStrings.HelpTriggerReduction, triggerReductionInput.TitleLabel);
        RegisterHelp(audioBufferInput, AppStrings.HelpAudioBufferLength, audioBufferInput.TitleLabel);
        RegisterHelp(lockVolumeInput, AppStrings.HelpLockVolume, lockVolumeInput);
        RegisterHelp(pollingRateInput, AppStrings.HelpPollingRate, pollingLabel);
        RegisterHelp(singlePacketInput, AppStrings.HelpSinglePacket, singlePacketInput);
        RegisterHelp(statusGpioPinInput, AppStrings.HelpStatusGpioPin, gpioPinLabel);
        RegisterHelp(statusGpioModeInput, AppStrings.HelpStatusGpioMode, gpioModeLabel);
        RegisterHelp(inactiveTimeInput, AppStrings.HelpInactiveTime, inactiveTimeInput.TitleLabel);
        RegisterHelp(disconnectOnDockInput, AppStrings.HelpDisconnectOnDock, disconnectOnDockInput);
        RegisterHelp(disablePicoLedInput, AppStrings.HelpDisablePicoLed, disablePicoLedInput);
        RegisterHelp(enableWakeInput, AppStrings.HelpWakeOnPs, enableWakeInput);
        RegisterHelp(micSelectInput, AppStrings.HelpAudioRoute, micLabel);
        RegisterHelp(speakerSelectInput, AppStrings.HelpAudioRoute, speakerLabel);
        RegisterHelp(controllerModeInput, AppStrings.HelpControllerMode, controllerLabel);
        RegisterHelp(enableUsbSerialInput, AppStrings.HelpUsbSerial, enableUsbSerialInput);

        // The three v0.8.0-only checkboxes are their own titles and get disabled on Legacy072.
        AttachDisabledCheckBoxHelp(feedbackGroup, lockVolumeInput);
        AttachDisabledCheckBoxHelp(performanceGroup, singlePacketInput);
        AttachDisabledCheckBoxHelp(powerGroup, disconnectOnDockInput);

        var profilesGroup = NewGroup(AppStrings.GroupProfiles, new Point(PageMargin, 510), new Size(contentWidth, 72));
        profileLabel.SetBounds(RowLeft, 30, LayoutHelper.TextWidth(profileLabel.Text, profileLabel.Font) + 4, 22);
        profileInput.Location = new Point(profileLabel.Right + 4, 28);
        profileInput.Width = ProfileInputWidth;
        LayoutHelper.FlowButtons(profileInput.Right + 10, 26, 8, 76, profileButtons);
        profilesGroup.Controls.AddRange([profileLabel, profileInput, .. profileButtons]);

        LayoutHelper.FlowButtons(PageMargin, 594, 6, 84, actionButtons);
        closeButton.Width = LayoutHelper.ButtonWidth(closeButton, 76);
        closeButton.Location = new Point(ClientSize.Width - 16 - closeButton.Width, 750);

        statusLabel = new Label
        {
            AutoSize = false,
            Location = new Point(PageMargin, 628),
            Size = new Size(contentWidth, 46),
            TextAlign = ContentAlignment.MiddleLeft
        };
        layoutLabel.Width = contentWidth;

        BuildGeneralTab(generalPage, contentWidth - 16);
        BuildOverlayTab(overlayPage, contentWidth - 16);

        refreshButton.Click += async (_, _) => await LoadConfigAsync();
        applyButton.Click += async (_, _) => await ApplyConfigAsync();
        saveButton.Click += async (_, _) => await SaveConfigAsync();
        reconnectButton.Click += async (_, _) => await ReconnectUsbAsync();
        resetButton.Click += (_, _) => ResetToDefaults();
        loadProfileButton.Click += (_, _) => LoadSelectedProfile();
        saveProfileButton.Click += (_, _) => SaveCurrentProfile();
        deleteProfileButton.Click += (_, _) => DeleteSelectedProfile();
        closeButton.Click += (_, _) => Close();

        firmwarePage.Controls.AddRange([
            feedbackGroup,
            powerGroup,
            performanceGroup,
            gpioGroup,
            compatibilityGroup,
            profilesGroup,
            .. actionButtons,
            statusLabel,
            layoutLabel
        ]);
        Controls.AddRange([tabs, closeButton]);

        ApplyConfigToControls(DongleConfig.WebConfigDefault);
        LoadGeneralSettingsToControls();
        LoadOverlaySettingsToControls();
        RefreshProfileList();

        Shown += async (_, _) => await LoadConfigAsync();
        FormClosed += (_, _) => toolTip.Dispose();
    }

    /// <summary>Width the General and Overlay tabs need for their checkboxes and label + number rows, page margins included.</summary>
    private int GeneralAndOverlayRequiredWidth()
    {
        CheckBox[] checkBoxes =
        [
            startWithWindowsInput,
            automaticUpdateCheckInput,
            automaticAppUpdateCheckInput,
            overlayLowBatteryInput,
            overlayPsButtonInput,
            overlayChargingChangedInput,
            overlayTrayLeftClickInput
        ];
        var checkBoxWidth = checkBoxes.Max(LayoutHelper.CheckBoxWidth) + 18 + 18;
        var numberRowWidth = 18 + OverlayLabelWidth() + 14 + overlayLowBatteryThresholdInput.Width + 18;
        return Math.Max(checkBoxWidth, numberRowWidth) + 16;
    }

    private int OverlayLabelWidth()
    {
        return Math.Max(180, new[] { AppStrings.LowBatteryThreshold, AppStrings.DisplayDuration }
            .Max(text => LayoutHelper.TextWidth(text, Font)) + 4);
    }

    private void BuildGeneralTab(Control generalPage, int groupWidth)
    {
        var startupGroup = NewGroup(AppStrings.GroupWindowsStartup, new Point(16, 16), new Size(groupWidth, 196));
        startWithWindowsInput.Location = new Point(18, 32);
        automaticUpdateCheckInput.Location = new Point(18, 64);
        automaticAppUpdateCheckInput.Location = new Point(18, 94);
        startupStatusLabel.Width = groupWidth - 22 - 18;
        startupGroup.Controls.AddRange([startWithWindowsInput, automaticUpdateCheckInput, automaticAppUpdateCheckInput, startupStatusLabel]);

        var todoGroup = NewGroup(AppStrings.GroupPlanned, new Point(16, 228), new Size(groupWidth, 110));
        var todoLabel = new Label
        {
            Text = AppStrings.PlannedAudioGuard,
            Location = new Point(18, 30),
            Size = new Size(groupWidth - 40, 62),
            TextAlign = ContentAlignment.MiddleLeft
        };
        todoGroup.Controls.Add(todoLabel);

        startWithWindowsInput.CheckedChanged += (_, _) => SaveGeneralSettingsFromControls();
        automaticUpdateCheckInput.CheckedChanged += (_, _) => SaveGeneralSettingsFromControls();
        automaticAppUpdateCheckInput.CheckedChanged += (_, _) => SaveGeneralSettingsFromControls();
        generalPage.Controls.AddRange([startupGroup, todoGroup]);
    }

    private void LoadGeneralSettingsToControls()
    {
        startWithWindowsInput.Checked = StartupManager.IsEnabled();
        automaticUpdateCheckInput.Checked = appSettings.UpdateCheck.Enabled;
        automaticAppUpdateCheckInput.Checked = appSettings.AppUpdateCheck.Enabled;
        UpdateStartupStatus();
    }

    private void SaveGeneralSettingsFromControls()
    {
        try
        {
            StartupManager.SetEnabled(startWithWindowsInput.Checked);
            appSettings.UpdateCheck.Enabled = automaticUpdateCheckInput.Checked;
            appSettings.AppUpdateCheck.Enabled = automaticAppUpdateCheckInput.Checked;
            appSettings.Save();
            UpdateStartupStatus();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, AppStrings.WindowsStartupTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            startWithWindowsInput.Checked = StartupManager.IsEnabled();
            UpdateStartupStatus();
        }
    }

    private void UpdateStartupStatus()
    {
        startupStatusLabel.Text = startWithWindowsInput.Checked
            ? AppStrings.StartupEnabled(StartupManager.CurrentCommand())
            : AppStrings.StartupDisabled;
    }

    private void BuildOverlayTab(Control overlayPage, int groupWidth)
    {
        var triggersGroup = NewGroup(AppStrings.GroupOverlayTriggers, new Point(16, 16), new Size(groupWidth, 166));
        overlayLowBatteryInput.Location = new Point(18, 30);
        overlayPsButtonInput.Location = new Point(18, 62);
        overlayChargingChangedInput.Location = new Point(18, 94);
        overlayTrayLeftClickInput.Location = new Point(18, 126);
        triggersGroup.Controls.AddRange([
            overlayLowBatteryInput,
            overlayPsButtonInput,
            overlayChargingChangedInput,
            overlayTrayLeftClickInput
        ]);

        var behaviorGroup = NewGroup(AppStrings.GroupOverlayBehavior, new Point(16, 198), new Size(groupWidth, 116));
        var labelWidth = OverlayLabelWidth();
        var thresholdLabel = NewLabel(AppStrings.LowBatteryThreshold);
        thresholdLabel.SetBounds(18, 32, labelWidth, 22);
        var durationLabel = NewLabel(AppStrings.DisplayDuration);
        durationLabel.SetBounds(18, 72, labelWidth, 22);
        overlayLowBatteryThresholdInput.Location = new Point(18 + labelWidth + 14, 30);
        overlayDisplaySecondsInput.Location = new Point(18 + labelWidth + 14, 70);
        behaviorGroup.Controls.AddRange([
            thresholdLabel,
            overlayLowBatteryThresholdInput,
            durationLabel,
            overlayDisplaySecondsInput
        ]);

        var hintLabel = new Label
        {
            Text = AppStrings.OverlayHint,
            Location = new Point(20, 330),
            Size = new Size(groupWidth - 12, 64),
            TextAlign = ContentAlignment.MiddleLeft
        };

        overlayLowBatteryInput.CheckedChanged += (_, _) => SaveOverlaySettingsFromControls();
        overlayPsButtonInput.CheckedChanged += (_, _) => SaveOverlaySettingsFromControls();
        overlayChargingChangedInput.CheckedChanged += (_, _) => SaveOverlaySettingsFromControls();
        overlayTrayLeftClickInput.CheckedChanged += (_, _) => SaveOverlaySettingsFromControls();
        overlayLowBatteryThresholdInput.ValueChanged += (_, _) => SaveOverlaySettingsFromControls();
        overlayDisplaySecondsInput.ValueChanged += (_, _) => SaveOverlaySettingsFromControls();

        overlayPage.Controls.AddRange([triggersGroup, behaviorGroup, hintLabel]);
    }

    private void LoadOverlaySettingsToControls()
    {
        loadingOverlaySettings = true;
        try
        {
            var overlay = appSettings.Overlay;
            overlayLowBatteryInput.Checked = overlay.ShowOnLowBattery;
            overlayPsButtonInput.Checked = overlay.ShowOnPsButton;
            overlayChargingChangedInput.Checked = overlay.ShowOnChargingStateChanged;
            overlayTrayLeftClickInput.Checked = overlay.ShowOnTrayLeftClick;
            overlayLowBatteryThresholdInput.Value = overlay.ClampedLowBatteryThreshold;
            overlayDisplaySecondsInput.Value = overlay.ClampedDisplaySeconds;
        }
        finally
        {
            loadingOverlaySettings = false;
        }
    }

    private void SaveOverlaySettingsFromControls()
    {
        if (loadingOverlaySettings)
        {
            return;
        }

        appSettings.Overlay.ShowOnLowBattery = overlayLowBatteryInput.Checked;
        appSettings.Overlay.ShowOnPsButton = overlayPsButtonInput.Checked;
        appSettings.Overlay.ShowOnChargingStateChanged = overlayChargingChangedInput.Checked;
        appSettings.Overlay.ShowOnTrayLeftClick = overlayTrayLeftClickInput.Checked;
        appSettings.Overlay.LowBatteryThresholdPercent = (int)overlayLowBatteryThresholdInput.Value;
        appSettings.Overlay.DisplaySeconds = (int)overlayDisplaySecondsInput.Value;
        appSettings.Save();
    }

    private void RefreshProfileList(string? selectedName = null)
    {
        var names = BuiltInProfiles.Keys
            .Concat(appSettings.Profiles.Keys.Where(name => !BuiltInProfiles.ContainsKey(name)))
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        profileInput.Items.Clear();
        profileInput.Items.AddRange(names);

        if (names.Length == 0)
        {
            profileInput.SelectedIndex = -1;
            profileInput.Text = "";
            return;
        }

        var index = !string.IsNullOrWhiteSpace(selectedName)
            ? Array.FindIndex(names, name => string.Equals(name, selectedName, StringComparison.OrdinalIgnoreCase))
            : 0;
        profileInput.SelectedIndex = index >= 0 ? index : 0;
    }

    private void LoadSelectedProfile()
    {
        var name = SelectedProfileName();
        if (string.IsNullOrWhiteSpace(name) || !TryGetProfile(name, out var config))
        {
            MessageBox.Show(this, AppStrings.SelectProfileFirst, AppStrings.ProfilesTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var mergedConfig = (currentConfig ?? DongleConfig.WebConfigDefault)
            .WithEditableSettingsFrom(config);
        currentConfig = mergedConfig;
        ApplyConfigToControls(mergedConfig);
        statusLabel.Text = AppStrings.ProfileLoaded(name);
    }

    private void SaveCurrentProfile()
    {
        using var dialog = new ProfileNameForm(SelectedProfileName());
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        ClampInputs();
        var name = dialog.ProfileName;
        if (BuiltInProfiles.ContainsKey(name))
        {
            MessageBox.Show(this, AppStrings.BuiltInProfileReadOnly, AppStrings.ProfilesTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        appSettings.Profiles[name] = ReadConfigFromControls();
        appSettings.Save();
        RefreshProfileList(name);
        statusLabel.Text = AppStrings.ProfileSaved(name);
    }

    private void DeleteSelectedProfile()
    {
        var name = SelectedProfileName();
        if (BuiltInProfiles.ContainsKey(name))
        {
            MessageBox.Show(this, AppStrings.BuiltInProfileUndeletable, AppStrings.ProfilesTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (string.IsNullOrWhiteSpace(name) || !appSettings.Profiles.ContainsKey(name))
        {
            MessageBox.Show(this, AppStrings.SelectProfileFirst, AppStrings.ProfilesTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var result = MessageBox.Show(
            this,
            AppStrings.DeleteProfilePrompt(name),
            AppStrings.DeleteProfileTitle,
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);
        if (result != DialogResult.Yes)
        {
            return;
        }

        appSettings.Profiles.Remove(name);
        appSettings.Save();
        RefreshProfileList();
        statusLabel.Text = AppStrings.ProfileDeleted(name);
    }

    private string SelectedProfileName()
    {
        return profileInput.SelectedItem as string ?? profileInput.Text.Trim();
    }

    private bool TryGetProfile(string name, out DongleConfig config)
    {
        return BuiltInProfiles.TryGetValue(name, out config!)
            || appSettings.Profiles.TryGetValue(name, out config!);
    }

    private async Task LoadConfigAsync()
    {
        await RunUiTaskAsync(AppStrings.LoadingConfig, async () =>
        {
            var config = await client.ReadConfigAsync();
            if (config is null)
            {
                throw new InvalidOperationException(AppStrings.ConfigUnavailable);
            }

            currentConfig = config;
            lastSavedConfig = config;
            layoutDetected = true;
            ApplyConfigToControls(config);
            statusLabel.Text = AppStrings.ConfigLoaded;
        });
    }

    private async Task ApplyConfigAsync()
    {
        await RunUiTaskAsync(AppStrings.ApplyingConfig, async () =>
        {
            ClampInputs();
            var requested = ReadConfigFromControls();
            var applied = await client.ApplyConfigAsync(requested);
            var effective = applied ?? requested;
            currentConfig = effective;
            ApplyConfigToControls(effective);
            statusLabel.Text = DescribeApplyResult(AppStrings.AppliedToRam, requested, applied, RequiresUsbReconnect(effective, lastSavedConfig));
        });
    }

    private async Task SaveConfigAsync()
    {
        await RunUiTaskAsync(AppStrings.SavingConfig, async () =>
        {
            ClampInputs();
            var requested = ReadConfigFromControls();
            var applied = await client.ApplyConfigAsync(requested);
            var effective = applied ?? requested;
            var reconnectRequired = RequiresUsbReconnect(effective, lastSavedConfig);

            await client.SaveConfigAsync();
            currentConfig = effective;
            lastSavedConfig = effective;
            ApplyConfigToControls(effective);
            statusLabel.Text = DescribeApplyResult(AppStrings.SavedToFlash, requested, applied, reconnectRequired);

            if (reconnectRequired)
            {
                BeginInvoke(new Action(() => PromptReconnectUsbAfterSave()));
            }
        });
    }

    private async Task ReconnectUsbAsync()
    {
        await RunUiTaskAsync(AppStrings.ReconnectingUsb, async () =>
        {
            await client.ReconnectUsbAsync();
            statusLabel.Text = AppStrings.UsbReconnectRequested;
        });
    }

    private async Task RunUiTaskAsync(string status, Func<Task> task)
    {
        if (loading)
        {
            return;
        }

        loading = true;
        Enabled = false;
        statusLabel.Text = status;

        try
        {
            await task();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "DS5DongleTray", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            statusLabel.Text = AppStrings.Failed;
        }
        finally
        {
            Enabled = true;
            loading = false;
        }
    }

    private void ApplyConfigToControls(DongleConfig config)
    {
        ConfigureForLayout(config);
        hapticsGainInput.Value = (decimal)config.HapticsGain;
        speakerGainInput.Value = config.SpeakerGain;
        triggerReductionInput.Value = config.TriggerReduction;
        inactiveTimeInput.Value = config.InactiveTimeMinutes;
        disablePicoLedInput.Checked = config.DisablePicoLed;
        SelectChoice(micSelectInput, config.MicSelect, AppStrings.UnknownValue(config.MicSelect));
        SelectChoice(speakerSelectInput, config.SpeakerSelect, AppStrings.UnknownValue(config.SpeakerSelect));
        enableWakeInput.Checked = config.EnableWake;
        SelectChoice(pollingRateInput, config.PollingRateMode, AppStrings.UnknownValue(config.PollingRateMode));
        audioBufferInput.Value = config.AudioBufferLength;
        controllerModeInput.SelectedIndex = config.ControllerMode <= 2 ? config.ControllerMode : 2;
        enableUsbSerialInput.Checked = config.EnableUsbSerial;
        lockVolumeInput.Checked = config.LockVolume;
        singlePacketInput.Checked = config.PacketMode == 1;
        disconnectOnDockInput.Checked = config.DisconnectOnDock;
        SelectChoice(statusGpioPinInput, config.StatusGpioPin, AppStrings.GpioPinName(config.StatusGpioPin));
        SelectChoice(statusGpioModeInput, config.StatusGpioMode, AppStrings.UnknownValue(config.StatusGpioMode));
        ClampInputs();
    }

    /// <summary>Rebuilds layout-dependent choices and enables v0.8.0-only controls for the detected firmware layout.</summary>
    private void ConfigureForLayout(DongleConfig config)
    {
        var layout = config.Layout;
        var isV080 = layout == DongleConfigLayout.V080;
        if (configuredLayout != layout)
        {
            SetChoices(pollingRateInput, isV080 ? PollingChoicesV080 : PollingChoicesLegacy);
            SetChoices(micSelectInput, isV080 ? AudioRouteChoicesV080 : AudioRouteChoicesLegacy);
            SetChoices(speakerSelectInput, isV080 ? AudioRouteChoicesV080 : AudioRouteChoicesLegacy);
            configuredLayout = layout;
        }

        foreach (var control in v080Controls)
        {
            control.Enabled = isV080;
            SetHelpNotice(control, isV080 ? null : AppStrings.RequiresV080);
        }

        UpdateStatusGpioModeEnabled();
        layoutLabel.Text = layoutDetected
            ? AppStrings.FirmwareLayout(config.LayoutText)
            : AppStrings.FirmwareLayoutNotDetected(config.LayoutText);
    }

    /// <summary>Like the web config page, the mode only matters once a pin is chosen.</summary>
    private void UpdateStatusGpioModeEnabled()
    {
        var isV080 = configuredLayout == DongleConfigLayout.V080;
        var pinSelected = SelectedChoice(statusGpioPinInput, DongleConfig.StatusGpioDisabled) != DongleConfig.StatusGpioDisabled;
        statusGpioModeInput.Enabled = isV080 && pinSelected;
        SetHelpNotice(
            statusGpioModeInput,
            !isV080 ? AppStrings.RequiresV080
            : pinSelected ? null
            : AppStrings.SelectGpioPinFirst);
    }

    /// <summary>Registers an item's base help text on its label and input controls.</summary>
    private void RegisterHelp(Control key, string baseText, params Control[] targets)
    {
        helpItems[key] = new HelpItem(baseText, targets);
        SetHelpNotice(key, null);
    }

    /// <summary>Shows the base help, with an optional condition notice on the line below it.</summary>
    private void SetHelpNotice(Control key, string? notice)
    {
        if (!helpItems.TryGetValue(key, out var item))
        {
            return;
        }

        var text = string.IsNullOrEmpty(notice) ? item.BaseText : $"{item.BaseText}\n{notice}";
        foreach (var target in item.Targets)
        {
            currentHelpText[target] = text;
            toolTip.SetToolTip(target, text);
        }
    }

    /// <summary>
    /// Windows sends no mouse messages to a disabled control, so a disabled checkbox never shows its tooltip.
    /// Its GroupBox still receives them: while the pointer is over the disabled checkbox, show the help from
    /// the group, just below the checkbox. Owner and coordinates are both in the GroupBox's client frame.
    /// </summary>
    private void AttachDisabledCheckBoxHelp(GroupBox group, CheckBox checkBox)
    {
        group.MouseMove += (_, e) =>
        {
            var overDisabledCheckBox = !checkBox.Enabled && checkBox.Bounds.Contains(e.Location);
            if (overDisabledCheckBox && currentHelpText.TryGetValue(checkBox, out var text))
            {
                if (!ReferenceEquals(disabledHoverControl, checkBox))
                {
                    HideDisabledCheckBoxHelp();
                    disabledHoverControl = checkBox;
                    disabledHoverOwner = group;
                    toolTip.Show(text, group, checkBox.Left, checkBox.Bottom + 2, toolTip.AutoPopDelay);
                }

                return;
            }

            if (ReferenceEquals(disabledHoverControl, checkBox))
            {
                HideDisabledCheckBoxHelp();
            }
        };
        group.MouseLeave += (_, _) =>
        {
            if (ReferenceEquals(disabledHoverControl, checkBox))
            {
                HideDisabledCheckBoxHelp();
            }
        };
    }

    private void HideDisabledCheckBoxHelp()
    {
        if (disabledHoverOwner is not null)
        {
            toolTip.Hide(disabledHoverOwner);
        }

        disabledHoverControl = null;
        disabledHoverOwner = null;
    }

    private DongleConfig ReadConfigFromControls()
    {
        var baseConfig = currentConfig ?? DongleConfig.WebConfigDefault;

        var config = baseConfig with
        {
            HapticsGain = (float)hapticsGainInput.Value,
            SpeakerGain = (byte)speakerGainInput.Value,
            InactiveTimeMinutes = (byte)inactiveTimeInput.Value,
            DisableInactiveDisconnect = inactiveTimeInput.Value == 0,
            DisablePicoLed = disablePicoLedInput.Checked,
            MicSelect = SelectedChoice(micSelectInput, baseConfig.MicSelect),
            SpeakerSelect = SelectedChoice(speakerSelectInput, baseConfig.SpeakerSelect),
            EnableWake = enableWakeInput.Checked,
            PollingRateMode = SelectedChoice(pollingRateInput, baseConfig.PollingRateMode),
            AudioBufferLength = (byte)audioBufferInput.Value,
            ControllerMode = (byte)controllerModeInput.SelectedIndex,
            EnableUsbSerial = enableUsbSerialInput.Checked,
            TriggerReduction = (byte)triggerReductionInput.Value
        };

        if (baseConfig.Layout != DongleConfigLayout.V080)
        {
            return config;
        }

        return config with
        {
            LockVolume = lockVolumeInput.Checked,
            PacketMode = singlePacketInput.Checked ? (byte)1 : (byte)0,
            DisconnectOnDock = disconnectOnDockInput.Checked,
            StatusGpioPin = SelectedChoice(statusGpioPinInput, baseConfig.StatusGpioPin),
            StatusGpioMode = SelectedChoice(statusGpioModeInput, baseConfig.StatusGpioMode)
        };
    }

    /// <summary>Builds the status line after 0xF6 + 0x01, comparing what was sent with what 0xF7 read back.</summary>
    private static string DescribeApplyResult(string prefix, DongleConfig requested, DongleConfig? applied, bool reconnectRequired)
    {
        var parts = new List<string> { prefix };
        if (applied is null)
        {
            parts.Add(AppStrings.ReadBackFailed);
        }
        else if (requested.Layout == DongleConfigLayout.V080
                 && requested.StatusGpioPin != DongleConfig.StatusGpioDisabled
                 && applied.StatusGpioPin == DongleConfig.StatusGpioDisabled)
        {
            parts.Add(AppStrings.GpioRejected(requested.StatusGpioPin));
        }
        else if (!requested.ToPayload().AsSpan().SequenceEqual(applied.ToPayload()))
        {
            parts.Add(AppStrings.ValuesAdjusted);
        }

        if (reconnectRequired)
        {
            parts.Add(AppStrings.ReconnectRequiredNote);
        }

        return string.Join(" ", parts);
    }

    private void ClampInputs()
    {
        hapticsGainInput.Clamp();
        speakerGainInput.Clamp();
        triggerReductionInput.Clamp();
        inactiveTimeInput.Clamp();
        audioBufferInput.Clamp();
    }

    private async void PromptReconnectUsbAfterSave()
    {
        var result = MessageBox.Show(
            this,
            AppStrings.ReconnectRequiredPrompt,
            AppStrings.ReconnectRequiredTitle,
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (result == DialogResult.Yes)
        {
            await ReconnectUsbAsync();
        }
    }

    private void ResetToDefaults()
    {
        // Keep the device's raw bytes and layout; only editable settings return to firmware defaults.
        currentConfig = (currentConfig ?? DongleConfig.WebConfigDefault).ResetEditableSettings();
        ApplyConfigToControls(currentConfig);
        statusLabel.Text = AppStrings.DefaultsLoaded;
    }

    private static bool RequiresUsbReconnect(DongleConfig config, DongleConfig? previousConfig)
    {
        return config.RequiresUsbReconnect(previousConfig);
    }

    private static GroupBox NewGroup(string text, Point location, Size size)
    {
        return new GroupBox
        {
            Text = text,
            Location = location,
            Size = size
        };
    }

    private static Label NewLabel(string text)
    {
        return new Label
        {
            Text = text,
            TextAlign = ContentAlignment.MiddleLeft
        };
    }

    /// <summary>Places a title label and its choice box on one row; the box fills the rest of the group.</summary>
    private static void PlaceRow(Label label, ComboBox input, int y, int labelColumn, int groupWidth)
    {
        label.SetBounds(RowLeft, y + 2, labelColumn, 22);
        input.Location = new Point(RowLeft + labelColumn + RowGap, y);
        input.Width = groupWidth - input.Left - RowRight;
        LayoutHelper.FitDropDown(input);
    }

    private static ComboBox NewComboBox(string[] items)
    {
        var comboBox = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 134
        };
        comboBox.Items.AddRange(items);
        if (items.Length > 0)
        {
            comboBox.SelectedIndex = 0;
        }

        return comboBox;
    }

    private static void SetChoices(ComboBox comboBox, IReadOnlyList<ChoiceItem> choices)
    {
        comboBox.BeginUpdate();
        comboBox.Items.Clear();
        foreach (var choice in choices)
        {
            comboBox.Items.Add(choice);
        }

        comboBox.EndUpdate();
        comboBox.SelectedIndex = choices.Count > 0 ? 0 : -1;
        LayoutHelper.FitDropDown(comboBox);
    }

    /// <summary>Selects the item with the given firmware value, adding one if the value is not listed so it survives Apply.</summary>
    private static void SelectChoice(ComboBox comboBox, byte value, string fallbackText)
    {
        for (var i = 0; i < comboBox.Items.Count; i++)
        {
            if (comboBox.Items[i] is ChoiceItem item && item.Value == value)
            {
                comboBox.SelectedIndex = i;
                return;
            }
        }

        comboBox.SelectedIndex = comboBox.Items.Add(new ChoiceItem(value, fallbackText));
    }

    private static byte SelectedChoice(ComboBox comboBox, byte fallback)
    {
        return comboBox.SelectedItem is ChoiceItem item ? item.Value : fallback;
    }

    private static NumericUpDown NewNumericInput(int min, int max, int increment)
    {
        return new NumericUpDown
        {
            Minimum = min,
            Maximum = max,
            Increment = increment,
            Width = 86
        };
    }

    private static decimal ClampDecimal(decimal value, decimal min, decimal max)
    {
        return Math.Min(Math.Max(value, min), max);
    }
}

internal sealed class SliderInput : UserControl
{
    private readonly decimal min;
    private readonly decimal max;
    private readonly decimal scale;
    private readonly TrackBar trackBar;
    private readonly NumericUpDown numericInput;
    private bool updating;

    public SliderInput(string labelText, decimal min, decimal max, decimal increment, int decimalPlaces)
    {
        this.min = min;
        this.max = max;
        scale = decimalPlaces == 0 ? 1m : (decimal)Math.Pow(10, decimalPlaces);

        Size = new Size(268, 48);

        var label = new Label
        {
            Text = labelText,
            Location = new Point(0, 0),
            Size = new Size(268, 20),
            TextAlign = ContentAlignment.MiddleLeft
        };

        trackBar = new TrackBar
        {
            Location = new Point(0, 22),
            Size = new Size(178, 28),
            Minimum = 0,
            Maximum = DecimalToTrack(max),
            TickStyle = TickStyle.None,
            SmallChange = Math.Max(1, IncrementToTrack(increment)),
            LargeChange = Math.Max(1, IncrementToTrack(increment) * 5)
        };

        numericInput = new NumericUpDown
        {
            Location = new Point(184, 20),
            Size = new Size(76, 23),
            Minimum = min,
            Maximum = max,
            Increment = increment,
            DecimalPlaces = decimalPlaces
        };

        trackBar.Scroll += (_, _) => SyncFromTrackBar();
        numericInput.ValueChanged += (_, _) => SyncFromNumeric();
        numericInput.Leave += (_, _) => Clamp();

        Controls.AddRange([label, trackBar, numericInput]);
        TitleLabel = label;
        Value = min;
    }

    /// <summary>The item title; the only part of the slider that carries a tooltip.</summary>
    public Label TitleLabel { get; }

    public int TitleTextWidth => LayoutHelper.TextWidth(TitleLabel.Text, TitleLabel.Font);

    /// <summary>Resizes the slider: the title spans the width, the number box stays right, the track fills the rest.</summary>
    public void SetWidth(int width)
    {
        Width = width;
        TitleLabel.Width = width;
        trackBar.Width = width - 90;
        numericInput.Left = width - 84;
    }

    public decimal Value
    {
        get => numericInput.Value;
        set => SetValue(value);
    }

    public void Clamp()
    {
        SetValue(numericInput.Value);
    }

    private void SetValue(decimal value)
    {
        var clamped = Math.Min(Math.Max(value, min), max);
        if (updating)
        {
            return;
        }

        updating = true;
        numericInput.Value = clamped;
        trackBar.Value = DecimalToTrack(clamped);
        updating = false;
    }

    private void SyncFromTrackBar()
    {
        if (updating)
        {
            return;
        }

        updating = true;
        numericInput.Value = TrackToDecimal(trackBar.Value);
        updating = false;
    }

    private void SyncFromNumeric()
    {
        if (updating)
        {
            return;
        }

        SetValue(numericInput.Value);
    }

    private int DecimalToTrack(decimal value)
    {
        return (int)Math.Round((value - min) * scale, MidpointRounding.AwayFromZero);
    }

    private int IncrementToTrack(decimal increment)
    {
        return (int)Math.Round(increment * scale, MidpointRounding.AwayFromZero);
    }

    private decimal TrackToDecimal(int value)
    {
        return Math.Min(Math.Max(min + value / scale, min), max);
    }
}

internal sealed class ProfileNameForm : Form
{
    private readonly TextBox nameInput;

    public ProfileNameForm(string? currentName)
    {
        Text = AppStrings.SaveProfileTitle;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(360, 132);

        var label = new Label
        {
            Text = AppStrings.ProfileName,
            Location = new Point(16, 18),
            Size = new Size(328, 22),
            TextAlign = ContentAlignment.MiddleLeft
        };

        nameInput = new TextBox
        {
            Location = new Point(16, 44),
            Size = new Size(328, 24),
            Text = currentName ?? ""
        };

        var okButton = new Button { Text = AppStrings.Save, Height = 30, DialogResult = DialogResult.OK };
        var cancelButton = new Button { Text = AppStrings.Cancel, Height = 30, DialogResult = DialogResult.Cancel };
        var buttonsWidth = LayoutHelper.FlowWidth(8, 80, okButton, cancelButton);
        LayoutHelper.FlowButtons(344 - buttonsWidth, 88, 8, 80, okButton, cancelButton);

        AcceptButton = okButton;
        CancelButton = cancelButton;
        Controls.AddRange([label, nameInput, okButton, cancelButton]);
    }

    public string ProfileName => nameInput.Text.Trim();

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (DialogResult == DialogResult.OK && string.IsNullOrWhiteSpace(ProfileName))
        {
            MessageBox.Show(this, AppStrings.EnterProfileName, AppStrings.SaveProfileTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
            e.Cancel = true;
            return;
        }

        base.OnFormClosing(e);
    }
}

/// <summary>A combo box entry that carries the raw firmware value behind its label.</summary>
internal sealed record ChoiceItem(byte Value, string Text)
{
    public override string ToString() => Text;
}

/// <summary>Help text for one Firmware tab item and the controls (label and input) that show it.</summary>
internal sealed record HelpItem(string BaseText, Control[] Targets);
