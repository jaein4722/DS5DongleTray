using System.Drawing;
using System.Windows.Forms;

namespace DS5DongleTray;

internal sealed class AppUpdateForm : Form
{
    private readonly AppUpdater updater;
    private readonly Label currentVersionLabel;
    private readonly Label latestVersionLabel;
    private readonly Label assetLabel;
    private readonly Label statusLabel;
    private readonly Button updateButton;
    private readonly Button downloadButton;
    private readonly Button openReleaseButton;
    private AppRelease? latestRelease;
    private FirmwareVersionStatus latestStatus = FirmwareVersionStatus.Unknown;

    public AppUpdateForm(AppUpdater updater)
    {
        this.updater = updater;

        Text = AppStrings.AppUpdateTitle;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterScreen;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = true;
        updateButton = new Button { Text = AppStrings.UpdateApp, Height = 30, Enabled = false };
        downloadButton = new Button { Text = AppStrings.Download, Height = 30, Enabled = false };
        openReleaseButton = new Button { Text = AppStrings.OpenRelease, Height = 30, Enabled = false };
        var closeButton = new Button { Text = AppStrings.Close, Height = 30 };
        Button[] actionButtons = [updateButton, downloadButton, openReleaseButton];

        // The action row and the right-aligned Close button must not overlap, whatever the language.
        closeButton.Width = LayoutHelper.ButtonWidth(closeButton, 80);
        var width = Math.Max(520, 16 + LayoutHelper.FlowWidth(8, 92, actionButtons) + 16 + closeButton.Width + 16);
        ClientSize = new Size(width, 250);

        currentVersionLabel = NewLabel(AppStrings.CurrentApp(AppUpdater.CurrentVersion), new Point(16, 18), new Size(width - 32, 24));
        latestVersionLabel = NewLabel(AppStrings.LatestReleaseChecking, new Point(16, 48), new Size(width - 32, 24));
        assetLabel = NewLabel(AppStrings.AssetChecking, new Point(16, 78), new Size(width - 32, 24));
        statusLabel = NewLabel("", new Point(16, 118), new Size(width - 32, 50));

        LayoutHelper.FlowButtons(16, 178, 8, 92, actionButtons);
        closeButton.Location = new Point(width - 16 - closeButton.Width, 204);

        updateButton.Click += async (_, _) => await UpdateAppAsync();
        downloadButton.Click += async (_, _) => await DownloadAppAsync();
        openReleaseButton.Click += (_, _) =>
        {
            if (latestRelease is not null)
            {
                AppUpdater.OpenReleasePage(latestRelease);
            }
        };
        closeButton.Click += (_, _) => Close();

        Controls.AddRange([
            currentVersionLabel,
            latestVersionLabel,
            assetLabel,
            statusLabel,
            updateButton,
            downloadButton,
            openReleaseButton,
            closeButton
        ]);

        Shown += async (_, _) => await CheckLatestAsync();
    }

    private async Task CheckLatestAsync()
    {
        SetBusy(true);
        try
        {
            var result = await updater.CheckForUpdateAsync();
            latestRelease = result.LatestRelease;
            latestStatus = result.Status;

            latestVersionLabel.Text = AppStrings.LatestRelease(latestRelease.Tag);
            assetLabel.Text = AppStrings.Asset(latestRelease.Asset.Name);
            statusLabel.Text = latestStatus == FirmwareVersionStatus.UpdateAvailable
                ? AppUpdater.CanSelfUpdate(out var reason)
                    ? AppStrings.AppUpdateAvailableRestart
                    : AppStrings.AppUpdateAvailableNoSelfUpdate(reason)
                : AppStrings.AppUpToDate;

            openReleaseButton.Enabled = true;
        }
        catch (Exception ex)
        {
            statusLabel.Text = AppStrings.CouldNotCheckAppReleases(ex.Message);
            latestStatus = FirmwareVersionStatus.Unknown;
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task UpdateAppAsync()
    {
        if (latestRelease is null)
        {
            return;
        }

        if (!AppUpdater.CanSelfUpdate(out var reason))
        {
            MessageBox.Show(this, reason, AppStrings.AppUpdateDialogTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var confirm = MessageBox.Show(
            this,
            AppStrings.ConfirmAppUpdate,
            AppStrings.UpdateAppTitle,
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
            var download = await updater.DownloadLatestAsync(latestRelease, useTempDirectory: true, progress);
            statusLabel.Text = AppStrings.StartingUpdater;
            AppUpdater.StartSelfUpdate(download.DownloadPath);
            Application.Exit();
        }
        catch (Exception ex)
        {
            statusLabel.Text = AppStrings.AppUpdateFailed(ex.Message);
            MessageBox.Show(this, ex.Message, AppStrings.AppUpdateFailedTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            SetBusy(false);
        }
    }

    private async Task DownloadAppAsync()
    {
        if (latestRelease is null)
        {
            return;
        }

        SetBusy(true);
        var progress = new Progress<string>(message => statusLabel.Text = message);

        try
        {
            var download = await updater.DownloadLatestAsync(latestRelease, useTempDirectory: false, progress);
            statusLabel.Text = AppStrings.DownloadedTo(download.DownloadPath);
        }
        catch (Exception ex)
        {
            statusLabel.Text = AppStrings.DownloadFailed(ex.Message);
            MessageBox.Show(this, ex.Message, AppStrings.AppDownloadFailedTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void SetBusy(bool busy)
    {
        var updateAvailable = latestRelease is not null && latestStatus == FirmwareVersionStatus.UpdateAvailable;
        updateButton.Enabled = !busy && updateAvailable && AppUpdater.CanSelfUpdate(out _);
        downloadButton.Enabled = !busy && updateAvailable;
        openReleaseButton.Enabled = !busy && latestRelease is not null;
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
