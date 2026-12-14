namespace DS5DongleTray;

internal static class PowerStateNames
{
    public static string GetName(byte state, bool isConnected, bool isFresh)
    {
        if (!isConnected)
        {
            return AppStrings.PowerDisconnected;
        }

        if (!isFresh)
        {
            return AppStrings.Unknown;
        }

        return state switch
        {
            0x00 => AppStrings.PowerDischarging,
            0x01 => AppStrings.PowerCharging,
            0x02 => AppStrings.PowerComplete,
            0x0A => AppStrings.PowerAbnormalVoltage,
            0x0B => AppStrings.PowerAbnormalTemperature,
            0x0F => AppStrings.PowerChargingError,
            _ => AppStrings.Unknown
        };
    }
}
