namespace BrightnessControl.Core;

/// <summary>
/// 亮度控制提供者接口
/// 支援三種方式：WMI（內置屏）、DDC/CI（外置屏）、Gamma（通用降級）
/// </summary>
public interface IBrightnessProvider
{
    /// <summary>
    /// Provider 名稱（WMI / DDC / Gamma）
    /// </summary>
    string Name { get; }

    /// <summary>
    /// 檢查當前系統是否支援此 Provider
    /// </summary>
    Task<bool> IsSupported();

    /// <summary>
    /// 檢查特定顯示器是否支援此 Provider
    /// </summary>
    /// <param name="hMonitor">顯示器句柄</param>
    Task<bool> IsSupportedForMonitor(IntPtr hMonitor);

    /// <summary>
    /// 獲取當前亮度（默認顯示器）
    /// </summary>
    /// <returns>亮度值 0-100，失敗返回 null</returns>
    Task<int?> GetBrightness();

    /// <summary>
    /// 獲取指定顯示器的亮度
    /// </summary>
    /// <param name="hMonitor">顯示器句柄</param>
    /// <returns>亮度值 0-100，失敗返回 null</returns>
    Task<int?> GetBrightnessForMonitor(IntPtr hMonitor);

    /// <summary>
    /// 設定亮度（默認顯示器）
    /// </summary>
    /// <param name="value">亮度值 0-100</param>
    /// <returns>是否成功</returns>
    Task<bool> SetBrightness(int value);

    /// <summary>
    /// 設定指定顯示器的亮度
    /// </summary>
    /// <param name="hMonitor">顯示器句柄</param>
    /// <param name="value">亮度值 0-100</param>
    /// <returns>是否成功</returns>
    Task<bool> SetBrightnessForMonitor(IntPtr hMonitor, int value);
}
