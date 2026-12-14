using System.Text;
using HidSharp;

namespace DS5DongleTray;

internal sealed class DongleHidClient
{
    private const int SonyVid = 0x054C;
    private const int DualSensePid = 0x0CE6;
    private const int DualSenseEdgePid = 0x0DF2;
    private const byte ReportFirmwareVersion = 0xF8;
    private const byte ReportConfig = 0xF7;
    private const byte ReportCommand = 0xF6;
    private const byte ReportRssi = 0xF9;
    private const int FeatureReportLength = 64;
    private const int InputReportReadTimeoutMs = 300;
    private const int InputReportReadAttempts = 3;
    private const byte CommandApplyConfig = 0x01;
    private const byte CommandSaveConfig = 0x02;
    private const byte CommandReconnectUsb = 0x03;
    private const byte CommandEnterBootloader = 0x04;
    private const int SetReportSettleDelayMs = 50;
    private string? lastDevicePath;

    private static readonly (int Vid, int Pid)[] CandidateIds =
    [
        (SonyVid, DualSensePid),
        (SonyVid, DualSenseEdgePid)
    ];

    public Task<DongleSnapshot> ReadSnapshotAsync()
    {
        return Task.Run(ReadSnapshot);
    }

    private DongleSnapshot ReadSnapshot()
    {
        Log("Starting DS5Dongle poll.");

        foreach (var hidDevice in EnumerateCandidates())
        {
            try
            {
                if (!hidDevice.TryOpen(out var stream))
                {
                    continue;
                }

                using (stream)
                {
                    stream.ReadTimeout = 1000;
                    stream.WriteTimeout = 1000;

                    var firmware = TryReadFirmware(stream);
                    if (string.IsNullOrWhiteSpace(firmware))
                    {
                        continue;
                    }

                    lastDevicePath = hidDevice.DevicePath;
                    var (rssi, audio) = TryReadRssi(stream);
                    var battery = TryReadBatteryFromInput(hidDevice, stream);
                    var config = TryReadConfig(stream, firmware, out var configUnsupported);

                    return new DongleSnapshot
                    {
                        DeviceFound = true,
                        DevicePath = hidDevice.DevicePath,
                        FirmwareVersion = firmware,
                        Rssi = rssi,
                        Audio = audio,
                        Battery = battery,
                        Config = config,
                        BatteryUnsupported = false,
                        ConfigUnsupported = configUnsupported
                    };
                }
            }
            catch (Exception ex)
            {
                Log($"Device poll failed: {ex.GetType().Name}: {ex.Message}");
            }
        }

        lastDevicePath = null;
        return new DongleSnapshot { DeviceFound = false };
    }

    public Task<DongleConfig?> ReadConfigAsync()
    {
        return Task.Run(() =>
        {
            var opened = OpenDongleDeviceStream();
            using var stream = opened.Stream;
            return TryReadConfig(stream, opened.Firmware, out _);
        });
    }

    public Task<BatteryStatus?> ReadInputBatteryAsync()
    {
        return Task.Run(() =>
        {
            var opened = OpenInputDeviceStream();
            using var stream = opened.Stream;
            return TryReadBatteryFromInput(opened.Device, stream, 30, 2, log: false);
        });
    }

    /// <summary>
    /// Sends 0xF6 + 0x01 with the full raw-preserving body, then reads 0xF7 back. The read acts as an
    /// ordering barrier before a following save and returns the values after firmware validation.
    /// </summary>
    public Task<DongleConfig?> ApplyConfigAsync(DongleConfig config)
    {
        return Task.Run(() =>
        {
            var opened = OpenDongleDeviceStream();
            using var stream = opened.Stream;
            var payload = config.ToPayload();
            var report = NewCommandReport(CommandApplyConfig);
            Buffer.BlockCopy(payload, 0, report, 2, Math.Min(payload.Length, report.Length - 2));
            stream.SetFeature(report);
            Thread.Sleep(SetReportSettleDelayMs);
            return TryReadConfig(stream, opened.Firmware, out _);
        });
    }

    public Task SaveConfigAsync()
    {
        return SendCommandAsync(CommandSaveConfig);
    }

    public Task ReconnectUsbAsync()
    {
        return SendCommandAsync(CommandReconnectUsb);
    }

    public Task EnterBootloaderAsync()
    {
        return Task.Run(() =>
        {
            var snapshot = ReadSnapshot();
            if (!snapshot.SupportsTrayFirmwareUpdate)
            {
                throw new InvalidOperationException(
                    AppStrings.BootloaderRequiresCustom(snapshot.FirmwareVersion));
            }

            using var stream = OpenDongleStream();
            stream.SetFeature(NewCommandReport(CommandEnterBootloader));
        });
    }

    private static IEnumerable<HidDevice> EnumerateCandidates()
    {
        var list = DeviceList.Local;
        foreach (var (vid, pid) in CandidateIds)
        {
            foreach (var device in list.GetHidDevices(vid, pid))
            {
                yield return device;
            }
        }
    }

    private HidStream OpenDongleStream()
    {
        return OpenDongleDeviceStream().Stream;
    }

    private (HidDevice Device, HidStream Stream, string? Firmware) OpenInputDeviceStream()
    {
        var cachedDevice = FindCachedDevice();
        if (cachedDevice is not null)
        {
            try
            {
                if (cachedDevice.TryOpen(out var stream))
                {
                    stream.ReadTimeout = 100;
                    stream.WriteTimeout = 100;
                    return (cachedDevice, stream, null);
                }
            }
            catch (Exception ex)
            {
                Log($"Open cached input device failed: {ex.GetType().Name}: {ex.Message}");
            }
        }

        return OpenDongleDeviceStream();
    }

    private HidDevice? FindCachedDevice()
    {
        if (string.IsNullOrWhiteSpace(lastDevicePath))
        {
            return null;
        }

        return EnumerateCandidates()
            .FirstOrDefault(device => string.Equals(device.DevicePath, lastDevicePath, StringComparison.OrdinalIgnoreCase));
    }

    private (HidDevice Device, HidStream Stream, string Firmware) OpenDongleDeviceStream()
    {
        foreach (var hidDevice in EnumerateCandidates())
        {
            try
            {
                if (!hidDevice.TryOpen(out var stream))
                {
                    continue;
                }

                stream.ReadTimeout = 1000;
                stream.WriteTimeout = 1000;

                var firmware = TryReadFirmware(stream);
                if (!string.IsNullOrWhiteSpace(firmware))
                {
                    lastDevicePath = hidDevice.DevicePath;
                    return (hidDevice, stream, firmware);
                }

                stream.Dispose();
            }
            catch (Exception ex)
            {
                Log($"Open dongle failed: {ex.GetType().Name}: {ex.Message}");
            }
        }

        throw new InvalidOperationException(AppStrings.DongleNotFound);
    }

    private static string? TryReadFirmware(HidStream stream)
    {
        try
        {
            var report = GetFeature(stream, ReportFirmwareVersion);
            var end = Array.IndexOf(report, (byte)0, 1);
            if (end < 0)
            {
                end = report.Length;
            }

            return Encoding.ASCII.GetString(report, 1, end - 1).Trim();
        }
        catch (Exception ex)
        {
            Log($"Firmware read failed: {ex.GetType().Name}: {ex.Message}");
            return null;
        }
    }

    /// <summary>0xF9: byte0 = RSSI (int8), byte1 = audio gating flags (bit7 marks the byte as valid).</summary>
    private static (int? Rssi, DongleAudioState? Audio) TryReadRssi(HidStream stream)
    {
        try
        {
            var report = GetFeature(stream, ReportRssi);
            return (unchecked((sbyte)report[1]), DongleAudioState.FromFlags(report[2]));
        }
        catch (Exception ex)
        {
            Log($"RSSI read failed: {ex.GetType().Name}: {ex.Message}");
            return (null, null);
        }
    }

    private static BatteryStatus? TryReadBatteryFromInput(
        HidDevice hidDevice,
        HidStream stream,
        int readTimeoutMs = InputReportReadTimeoutMs,
        int attempts = InputReportReadAttempts,
        bool log = true)
    {
        var oldReadTimeout = stream.ReadTimeout;
        try
        {
            stream.ReadTimeout = readTimeoutMs;
            var reportLength = Math.Max(hidDevice.GetMaxInputReportLength(), FeatureReportLength);

            for (var attempt = 0; attempt < attempts; attempt++)
            {
                var report = new byte[reportLength];
                var bytesRead = stream.Read(report);
                if (bytesRead == 0)
                {
                    continue;
                }

                if (report[0] != 0x01)
                {
                    if (log)
                    {
                        Log($"Skipped input report 0x{report[0]:X2} while looking for battery state.");
                    }
                    continue;
                }

                var battery = BatteryStatus.FromInputReport(report, bytesRead);
                if (log)
                {
                    Log($"Input battery read succeeded: bytes={bytesRead}, level={battery.LevelRaw}, percent={battery.Percent}, state=0x{battery.PowerState:X2}, usbPower={battery.IsUsbPowered}.");
                }
                return battery;
            }

            if (log)
            {
                Log("No 0x01 input report was observed while looking for battery state.");
            }
        }
        catch (Exception ex)
        {
            if (log)
            {
                Log($"Input battery read failed: {ex.GetType().Name}: {ex.Message}");
            }
        }
        finally
        {
            stream.ReadTimeout = oldReadTimeout;
        }

        return null;
    }

    private static DongleConfig? TryReadConfig(HidStream stream, string? firmwareVersion, out bool unsupported)
    {
        unsupported = false;

        try
        {
            var report = GetFeature(stream, ReportConfig);
            var config = DongleConfig.FromFeaturePayload(report, firmwareVersion);
            Log($"Config read: version={config.ConfigVersion}, layout={config.Layout}, firmware={firmwareVersion ?? "unknown"}.");
            unsupported = !config.IsSupported;
            return unsupported ? null : config;
        }
        catch (Exception ex)
        {
            unsupported = true;
            Log($"Config read failed: {ex.GetType().Name}: {ex.Message}");
            return null;
        }
    }

    private static byte[] GetFeature(HidStream stream, byte reportId)
    {
        var report = new byte[FeatureReportLength];
        report[0] = reportId;
        stream.GetFeature(report);
        return report;
    }

    private Task SendCommandAsync(byte command)
    {
        return Task.Run(() =>
        {
            using var stream = OpenDongleStream();
            stream.SetFeature(NewCommandReport(command));
        });
    }

    private static byte[] NewCommandReport(byte command)
    {
        var report = new byte[FeatureReportLength];
        report[0] = ReportCommand;
        report[1] = command;
        return report;
    }

    private static void Log(string message)
    {
        try
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "DS5DongleTray");
            Directory.CreateDirectory(dir);
            File.AppendAllText(
                Path.Combine(dir, "DS5DongleTray.log"),
                $"{DateTimeOffset.Now:O} {message}{Environment.NewLine}");
        }
        catch
        {
            // Logging must never break tray polling.
        }
    }
}
