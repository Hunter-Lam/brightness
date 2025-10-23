using System.Runtime.InteropServices;

namespace BrightnessControl.Core;

/// <summary>
/// Gamma 亮度控制提供者（通用降級方案）
/// 通過修改 Gamma 色彩曲線模擬亮度調節
/// 注意：這不是真實硬件亮度，會在某些場景下被重置
/// </summary>
public class GammaProvider : IBrightnessProvider
{
    public string Name => "Gamma";

    #region Win32 API

    [StructLayout(LayoutKind.Sequential)]
    public struct RAMP
    {
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
        public ushort[] Red;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
        public ushort[] Green;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
        public ushort[] Blue;

        public RAMP()
        {
            Red = new ushort[256];
            Green = new ushort[256];
            Blue = new ushort[256];
        }
    }

    [DllImport("gdi32.dll")]
    private static extern bool SetDeviceGammaRamp(IntPtr hDC, ref RAMP lpRamp);

    [DllImport("gdi32.dll")]
    private static extern bool GetDeviceGammaRamp(IntPtr hDC, ref RAMP lpRamp);

    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool ReleaseDC(IntPtr hWnd, IntPtr hDC);

    #endregion

    public Task<bool> IsSupported()
    {
        // Gamma 調節在所有 Windows 系統上都可用
        return Task.FromResult(true);
    }

    public Task<bool> IsSupportedForMonitor(IntPtr hMonitor)
    {
        // Gamma 支援所有顯示器
        return Task.FromResult(true);
    }

    public async Task<int?> GetBrightness()
    {
        return await Task.Run<int?>(() =>
        {
            try
            {
                var ramp = new RAMP();
                var dc = GetDC(IntPtr.Zero);

                try
                {
                    if (!GetDeviceGammaRamp(dc, ref ramp))
                    {
                        return null;
                    }

                    // 從 Gamma 表反推亮度值
                    // 取中間值（索引 128）來估算
                    double brightness = ramp.Red[128] / 65535.0 / (128.0 / 255.0);
                    return (int)(brightness * 100);
                }
                finally
                {
                    ReleaseDC(IntPtr.Zero, dc);
                }
            }
            catch
            {
                return null;
            }
        });
    }

    public Task<int?> GetBrightnessForMonitor(IntPtr hMonitor)
    {
        // Gamma 無法區分特定顯示器，返回默認值
        return GetBrightness();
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
                var ramp = new RAMP();
                double brightness = value / 100.0;

                // 生成 Gamma 曲線
                for (int i = 0; i < 256; i++)
                {
                    ushort v = (ushort)(i * 256 * brightness);

                    // 確保不超過最大值
                    if (v > 65535)
                        v = 65535;

                    ramp.Red[i] = v;
                    ramp.Green[i] = v;
                    ramp.Blue[i] = v;
                }

                var dc = GetDC(IntPtr.Zero);
                try
                {
                    return SetDeviceGammaRamp(dc, ref ramp);
                }
                finally
                {
                    ReleaseDC(IntPtr.Zero, dc);
                }
            }
            catch (Exception)
            {
                return false;
            }
        });
    }

    public Task<bool> SetBrightnessForMonitor(IntPtr hMonitor, int value)
    {
        // Gamma 無法區分特定顯示器，使用默認方法
        return SetBrightness(value);
    }

    /// <summary>
    /// 獲取當前 Gamma 表（用於崩潰恢復）
    /// </summary>
    public RAMP? GetCurrentGammaRamp()
    {
        try
        {
            var ramp = new RAMP();
            var dc = GetDC(IntPtr.Zero);

            try
            {
                if (GetDeviceGammaRamp(dc, ref ramp))
                {
                    return ramp;
                }
                return null;
            }
            finally
            {
                ReleaseDC(IntPtr.Zero, dc);
            }
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// 恢復指定的 Gamma 表
    /// </summary>
    public bool RestoreGammaRamp(RAMP ramp)
    {
        try
        {
            var dc = GetDC(IntPtr.Zero);
            try
            {
                return SetDeviceGammaRamp(dc, ref ramp);
            }
            finally
            {
                ReleaseDC(IntPtr.Zero, dc);
            }
        }
        catch
        {
            return false;
        }
    }
}
