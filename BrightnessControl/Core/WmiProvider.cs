using System.Management;

namespace BrightnessControl.Core;

/// <summary>
/// WMI 亮度控制提供者（適用於筆記本內置顯示器）
/// 使用 Windows WMI (Windows Management Instrumentation) 進行硬件級亮度控制
/// </summary>
public class WmiProvider : IBrightnessProvider
{
    public string Name => "WMI";

    public async Task<bool> IsSupported()
    {
        return await Task.Run(() =>
        {
            try
            {
                using var searcher = new ManagementObjectSearcher(
                    "root\\WMI",
                    "SELECT * FROM WmiMonitorBrightnessMethods"
                );

                return searcher.Get().Count > 0;
            }
            catch
            {
                return false;
            }
        });
    }

    public async Task<bool> IsSupportedForMonitor(IntPtr hMonitor)
    {
        // WMI 通常只支援主顯示器（內置屏）
        return await IsSupported();
    }

    public async Task<int?> GetBrightness()
    {
        return await Task.Run<int?>(() =>
        {
            try
            {
                using var searcher = new ManagementObjectSearcher(
                    "root\\WMI",
                    "SELECT * FROM WmiMonitorBrightness"
                );

                using var results = searcher.Get();
                foreach (ManagementObject obj in results)
                {
                    var brightness = obj["CurrentBrightness"];
                    if (brightness != null)
                    {
                        return Convert.ToInt32(brightness);
                    }
                }

                return null;
            }
            catch
            {
                return null;
            }
        });
    }

    public async Task<int?> GetBrightnessForMonitor(IntPtr hMonitor)
    {
        // WMI 不支援特定顯示器查詢，返回默認值
        return await GetBrightness();
    }

    public async Task<bool> SetBrightness(int value)
    {
        // 驗證範圍
        if (value < 0 || value > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "亮度值必須在 0-100 之間");
        }

        return await Task.Run(() =>
        {
            try
            {
                using var searcher = new ManagementObjectSearcher(
                    "root\\WMI",
                    "SELECT * FROM WmiMonitorBrightnessMethods"
                );

                using var results = searcher.Get();
                foreach (ManagementObject obj in results)
                {
                    obj.InvokeMethod("WmiSetBrightness", new object[]
                    {
                        1,      // Timeout（秒）
                        value   // 亮度值（0-100）
                    });
                    return true;
                }

                return false;
            }
            catch (Exception)
            {
                // 記錄錯誤（後續添加日誌系統）
                return false;
            }
        });
    }

    public async Task<bool> SetBrightnessForMonitor(IntPtr hMonitor, int value)
    {
        // WMI 不支援特定顯示器設定，使用默認方法
        return await SetBrightness(value);
    }
}
