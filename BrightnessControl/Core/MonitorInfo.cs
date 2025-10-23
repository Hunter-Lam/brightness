using System.Drawing;

namespace BrightnessControl.Core;

/// <summary>
/// 顯示器信息結構
/// </summary>
public class MonitorInfo
{
    /// <summary>
    /// 設備唯一標識
    /// </summary>
    public string DeviceId { get; set; } = string.Empty;

    /// <summary>
    /// 設備名稱（如 "\\.\DISPLAY1"）
    /// </summary>
    public string DeviceName { get; set; } = string.Empty;

    /// <summary>
    /// 友好名稱（如 "Dell U2720Q"）
    /// </summary>
    public string FriendlyName { get; set; } = string.Empty;

    /// <summary>
    /// 是否內置顯示器（筆記本屏幕）
    /// </summary>
    public bool IsInternal { get; set; }

    /// <summary>
    /// 顯示器句柄
    /// </summary>
    public IntPtr Handle { get; set; }

    /// <summary>
    /// 螢幕範圍（位置和大小）
    /// </summary>
    public Rectangle Bounds { get; set; }

    /// <summary>
    /// 當前使用的 Provider（WMI/DDC/Gamma）
    /// </summary>
    public IBrightnessProvider? Provider { get; set; }

    /// <summary>
    /// 當前亮度值（0-100）
    /// </summary>
    public int CurrentBrightness { get; set; } = 100;

    /// <summary>
    /// 是否主顯示器
    /// </summary>
    public bool IsPrimary { get; set; }

    public override string ToString()
    {
        var type = IsInternal ? "內置" : "外置";
        var provider = Provider?.Name ?? "未知";
        return $"{FriendlyName} ({type}, {provider}, {CurrentBrightness}%)";
    }
}
