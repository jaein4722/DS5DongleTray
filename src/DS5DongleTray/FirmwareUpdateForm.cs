using System.Drawing;
using System.Windows.Forms;

namespace DS5DongleTray;

internal sealed class FirmwareUpdateForm : Form
{
    private readonly FirmwareUpdater updater;
    private readonly Label currentFirmwareLabel;
    private readonly Label releaseLabel;
    private readonly Label assetLabel;
    private readonly Label statusLabel;
    private readonly TextBox firmwarePathTextBox;
    private readonly Button updateButton;
    private readonly Button browseFirmwareButton;
    private readonly Button installLocalFirmwareButton;
    private readonly Button enterBootloaderButton;
    private readonly Button openReleaseButton;
    private FirmwareRelease? latestRelease;
    private FirmwareVersionStatus latestStatus = FirmwareVersionStatus.Unknown;
    private bool firmwareUpdateSupported;
    private FirmwareReleaseChannel releaseChannel = FirmwareReleaseChannel.Official;

    public FirmwareUpdateForm(FirmwareUpdater updater)
    {
        this.updater = updater;

        Text = AppStrings.FirmwareUpdateTitle;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterScreen;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = true;
        browseFirmwareButton = new Button { Text = AppStrings.Browse, Height = 30, Enabled = false };
        updateButton = new Button { Text = AppStrings.UpdateLatest, Height = 30, Enabled = false };
        installLocalFirmwareButton = new Button { Text = AppStrings.InstallLocalUf2, Height = 30, Enabled = false };
        enterBootloaderButton = new Button { Text = AppStrings.EnterBootloader, Height = 30, Enabled = false };
        openReleaseButton = new Button { Text = AppStrings.OpenRelease, Height = 30, Enabled = false };
        var closeButton = new Button { Text = AppStrings.Close, Height = 30 };
        Button[] actionButtons = [updateButton, installLocalFirmwareButton, enterBootloaderButton, openReleaseButton];

        // The window widens when the localized action buttons need more than the original 520 px.
        var width = Math.Max(520, 16 + LayoutHelper.FlowWidth(6, 110, actionButtons) + 16);
        ClientSize = new Size(width, 322);

        releaseLabel = NewLabel(AppStrings.LatestReleaseChecking, new Point(16, 18), new Size(width - 32, 24));
        currentFirmwareLabel = NewLabel(AppStrings.CurrentFirmwareChecking, new Point(16, 48), new Size(width - 32, 24));
        assetLabel = NewLabel(AppStrings.FirmwareAssetChecking, new Point(16, 78), new Size(width - 32, 24));
        browseFirmwareButton.Width = LayoutHelper.ButtonWidth(browseFirmwareButton, 114);
        browseFirmwareButton.Location = new Point(width - 16 - browseFirmwareButton.Width, 110);
        firmwarePathTextBox = new TextBox { Location = new Point(16, 112), Size = new Size(browseFirmwareButton.Left - 8 - 16, 24) };
        statusLabel = NewLabel("", new Point(16, 154), new Size(width - 32, 58));

        LayoutHelper.FlowButtons(16, 226, 6, 110, actionButtons);
        closeButton.Width = LayoutHelper.ButtonWidth(closeButton, 80);
        closeButton.Location = new Point(width - 16 - closeButton.Width, 278);

        updateButton.Click += async (_, _) => await UpdateFirmwareAsync();
        browseFirmwareButton.Click += (_, _) => BrowseFirmwareFile();
        installLocalFirmwareButton.Click += async (_, _) => await InstallLocalFirmwareAsync();
        enterBootloaderButton.Click += async (_, _) => await EnterBootloaderAsync();
        openReleaseButton.Click += (_, _) =>
        {
            if (latestRelease is not null)
            {
                FirmwareUpdater.OpenReleasePage(latestRelease);
            }
        };
        closeButton.Click += (_, _) => Close();

        Controls.AddRange([
            releaseLabel,
            currentFirmwareLabel,
            assetLabel,
            firmwarePathTextBox,
            browseFirmwareButton,
            statusLabel,
            closeButton,
            updateButton,
            installLocalFirmwareButton,
            enterBootloaderButton,
            openReleaseButton
        ]);
        Shown += async (_, _) => await CheckLatestAsync();
    }

    private async Task CheckLatestAsync()
    {
        try
        {
            var currentFirmware = await updater.GetCurrentFirmwareVersionAsync();
            firmwareUpdateSupported = currentFirmware?.Contains("-custom", StringComparison.OrdinalIgnoreCase) == true;
            releaseChannel = FirmwareUpdater.GetChannelForFirmware(currentFirmware);
            latestRelease = await updater.GetLatestReleaseAsync(releaseChannel);
            latestStatus = FirmwareUpdater.GetVersionStatus(currentFirmware, latestRelease);

            releaseLabel.Text = AppStrings.LatestReleaseWithRepo(latestRelease.Tag, latestRelease.Repository);
            currentFirmwareLabel.Text = AppStrings.CurrentFirmware(currentFirmware);
            assetLabel.Text = AppStrings.FirmwareAsset(latestRelease.Asset.Name);
            updateButton.Text = firmwareUpdateSupported ? AppStrings.UpdateLatest : AppStrings.DownloadLatest;

            if (!firmwareUpdateSupported)
            {
                statusLabel.Text = latestStatus == FirmwareVersionStatus.UpdateAvailable
                    ? AppStrings.OfficialUpdateAvailable
                    : latestStatus == FirmwareVersionStatus.UpToDate
                        ? AppStrings.OfficialUpToDate
                        : AppStrings.OfficialNotDetected;
            }
            else if (latestStatus == FirmwareVersionStatus.UpToDate)
            {
                statusLabel.Text = AppStrings.FirmwareUpToDate;
            }
            else
            {
                statusLabel.Text = latestStatus == FirmwareVersionStatus.Unknown
                    ? AppStrings.FirmwareNotDetectedConnect
                    : AppStrings.CustomUpdateAvailable;
            }

            openReleaseButton.Enabled = true;
            SetBusy(false);
        }
        catch (Exception ex)
        {
            latestStatus = FirmwareVersionStatus.Unknown;
            firmwareUpdateSupported = false;
            currentFirmwareLabel.Text = AppStrings.CurrentFirmwareUnknown;
            statusLabel.Text = AppStrings.CouldNotCheckReleases(ex.Message);
            browseFirmwareButton.Enabled = false;
            installLocalFirmwareButton.Enabled = false;
            enterBootloaderButton.Enabled = false;
        }
    }

    private async Task UpdateFirmwareAsync()
    {
        var confirmMessage = firmwareUpdateSupported
            ? AppStrings.ConfirmCustomUpdate
            : AppStrings.ConfirmOfficialDownload;
        var confirm = MessageBox.Show(this, confirmMessage, AppStrings.FirmwareUpdateDialogTitle, MessageBoxButtons.OKCancel, MessageBoxIcon.Question);

        if (confirm != DialogResult.OK)
        {
            return;
        }

        SetBusy(true);
        var progress = new Progress<string>(message => statusLabel.Text = message);

        try
        {
            if (firmwareUpdateSupported)
            {
                var result = await updater.DownloadAndInstallLatestAsync(releaseChannel, progress);
                statusLabel.Text = AppStrings.UpdatedWith(result.Release.Asset.Name);
            }
            else
            {
                var result = await updater.DownloadLatestAsync(releaseChannel, progress);
                firmwarePathTextBox.Text = result.DownloadPath;
                statusLabel.Text = AppStrings.DownloadedFlashManually(result.Release.Asset.Name);
            }
        }
        catch (Exception ex)
        {
            statusLabel.Text = AppStrings.UpdateFailed(ex.Message);
            MessageBox.Show(this, ex.Message, AppStrings.FirmwareUpdateFailedDialogTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void BrowseFirmwareFile()
    {
        using var dialog = new OpenFileDialog
        {
            Title = AppStrings.SelectUf2Title,
            Filter = AppStrings.Uf2Filter,
            DefaultExt = "uf2",
            AddExtension = true,
            AutoUpgradeEnabled = false,
            CheckFileExists = true,
            DereferenceLinks = false,
            InitialDirectory = GetInitialFirmwareDirectory(),
            Multiselect = false,
            RestoreDirectory = true,
            ValidateNames = true
        };

        statusLabel.Text = AppStrings.OpeningFilePicker;
        try
        {
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                firmwarePathTextBox.Text = dialog.FileName;
                statusLabel.Text = AppStrings.ReadyToInstallUf2;
            }
            else
            {
                statusLabel.Text = AppStrings.FileSelectionCanceled;
            }
        }
        catch (Exception ex)
        {
            statusLabel.Text = AppStrings.FilePickerFailed(ex.Message);
            MessageBox.Show(this, ex.Message, AppStrings.FilePickerFailedTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task InstallLocalFirmwareAsync()
    {
        var firmwarePath = firmwarePathTextBox.Text.Trim().Trim('"');
        if (string.IsNullOrWhiteSpace(firmwarePath))
        {
            MessageBox.Show(this, AppStrings.SelectUf2First, AppStrings.LocalFirmwareTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var confirm = MessageBox.Show(
            this,
            AppStrings.ConfirmInstallLocal(firmwarePath),
            AppStrings.InstallSelectedFirmwareTitle,
            MessageBoxButtons.OKCancel,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.OK)
        {
            return;
        }

        SetBusy(true);
        var progress = new Progress<string>(message => statusLabel.Text = message);

        try
        {
            var destination = await updater.InstallLocalFirmwareAsync(firmwarePath, progress);
            statusLabel.Text = AppStrings.InstalledTo(Path.GetFileName(firmwarePath), destination);
        }
        catch (Exception ex)
        {
            statusLabel.Text = AppStrings.ManualUpdateFailed(ex.Message);
            MessageBox.Show(this, ex.Message, AppStrings.ManualUpdateFailedTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task EnterBootloaderAsync()
    {
        var confirm = MessageBox.Show(
            this,
            AppStrings.ConfirmEnterBootloader,
            AppStrings.EnterBootloaderTitle,
            MessageBoxButtons.OKCancel,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.OK)
        {
            return;
        }

        SetBusy(true);
        var progress = new Progress<string>(message => statusLabel.Text = message);

        try
        {
            await updater.EnterBootloaderOnlyAsync(progress);
        }
        catch (Exception ex)
        {
            statusLabel.Text = AppStrings.BootloaderFailed(ex.Message);
            MessageBox.Show(this, ex.Message, AppStrings.BootloaderFailedTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void SetBusy(bool busy)
    {
        updateButton.Enabled = !busy && latestRelease is not null && latestStatus == FirmwareVersionStatus.UpdateAvailable;
        browseFirmwareButton.Enabled = !busy && firmwareUpdateSupported;
        installLocalFirmwareButton.Enabled = !busy && firmwareUpdateSupported;
        enterBootloaderButton.Enabled = !busy && firmwareUpdateSupported;
        openReleaseButton.Enabled = !busy && latestRelease is not null;
    }

    private static string GetInitialFirmwareDirectory()
    {
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        return Directory.Exists(documents) ? documents : Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
    }

    private static Label NewLabel(string text, Point location, Size size)
    {
        return new Label
        {
            Text = text,
            Location = location,
            Size = size,
            TextAlign = ContentAlignment.MiddleLeft
        };
    }
}
