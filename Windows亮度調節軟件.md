# Windows 亮度調節軟件 - 實現藍圖

> **最後更新**: 2025-10-21
> **版本**: 2.0（已根據深度分析修訂）
> **狀態**: 已完成設計，待開發
> **預計週期**: 6-9 週

## 🚀 快速開始

### 核心特性
- ✅ 主動調節無閃爍，被動恢復 < 2 秒
- ✅ CPU < 0.5%（休眠模式 < 0.1%），記憶體 < 10MB
- ✅ 單文件 < 5MB，免安裝
- ✅ 支援 WMI、DDC/CI、Gamma 三種方式，自動降級
- ✅ 多顯示器支援，智能並行調節

### 關鍵技術亮點
1. **動態步長平滑過渡** - Gamma 1%/8ms，WMI 5%/50ms，DDC 10%/100ms
2. **智能重試與降級** - DDC 連續失敗 5 次自動切換到 Gamma
3. **完整崩潰恢復** - 保存並恢復 Gamma 表和硬件亮度狀態
4. **無鎖並發控制** - 使用 CancellationToken 避免卡頓
5. **Night Light 智能處理** - 自動切換到硬件 Provider 避免衝突

### 開發建議
- **先閱讀**: [附錄 C：修訂總結](#附錄-c修訂總結) - 了解所有改進
- **重點關注**: [三、核心功能實現](#三核心功能實現) 和 [五、極端場景處理](#五極端場景處理防閃爍保證)
- **測試重點**: [十六、驗收標準](#十六驗收標準) - 所有場景必須通過

---

## 📑 目錄

- [一、項目概覽](#一項目概覽)
  - [1.1 核心目標](#11-核心目標)
  - [1.2 技術選型](#12-技術選型)
  - [1.3 開發週期](#13-開發週期修訂版)
- [二、系統架構](#二系統架構)
  - [2.1 整體架構圖](#21-整體架構圖)
  - [2.2 模組劃分](#22-模組劃分)
  - [2.3 調節優先級策略](#23-調節優先級策略)
- [三、核心功能實現](#三核心功能實現)
  - [3.1 顯示器信息與多顯示器支援](#31-顯示器信息與多顯示器支援)
  - [3.2 提供者接口定義](#32-提供者接口定義)
  - [3.3 WMI 提供者](#33-wmi-提供者)
  - [3.4 DDC/CI 提供者](#34-ddcci-提供者含重試與降級機制)
  - [3.5 Gamma 提供者](#35-gamma-提供者)
  - [3.6 平滑過渡算法](#36-平滑過渡算法優化版)
- [四、亮度管理器](#四亮度管理器)
  - [4.1 核心協調邏輯](#41-核心協調邏輯優化版並發控制)
  - [4.2 事件處理](#42-事件處理防閃爍核心)
- [五、極端場景處理](#五極端場景處理防閃爍保證)
- [六、用戶界面](#六用戶界面)
- [七、CLI 支援](#七cli-支援)
- [八、配置管理](#八配置管理)
- [九、錯誤處理](#九錯誤處理)
- [十、開發計劃](#十開發計劃)
- [十一、測試策略](#十一測試策略)
- [十二、打包發佈](#十二打包發佈)
- [十三、性能目標與資源佔用](#十三性能目標與資源佔用)
- [十四、風險與對策](#十四風險與對策)
- [十五、與原方案對比](#十五與原方案對比)
- [十六、驗收標準](#十六驗收標準)
- [附錄 A：已知限制與權衡](#附錄-a已知限制與權衡更新版)
- [附錄 B：參考資料](#附錄-b參考資料)
- [附錄 C：修訂總結](#附錄-c修訂總結)

---

## 一、項目概覽

> **本章概述**: 定義項目的核心目標、技術選型和開發週期。

### 1.1 核心目標

開發一個輕量級 Windows 亮度控制工具，滿足以下**強制要求**：

1. **主動調節無閃爍，被動恢復快速**：
   - **主動調節場景**（用戶操作、系統事件）：平滑過渡，絕不允許瞬間跳變
   - **被動恢復場景**（全屏應用重置 Gamma）：1-2 秒內自動修復
   - 所有極端場景（切換顯卡、鎖定解鎖、重啟 Explorer、Night Light、設置頁面等）均平滑處理
2. **後台佔用極低**：待機 CPU < 0.5%（休眠模式 < 0.1%），記憶體 < 10MB
3. **界面盡可能簡潔**：系統托盤 + 滑塊，配置選項 ≤ 10 個
4. **軟件總體積小**：單文件 < 5MB

### 1.2 技術選型
- **語言**: C# 12 (.NET 8)
- **編譯**: Native AOT（單文件 3-5MB）
- **架構**: 單進程，系統托盤應用
- **UI**: WinUI 3 或原生 Win32

### 1.3 開發週期（修訂版）
- **MVP 階段**: 3-4週
- **完善與測試**: 2-3週
- **多硬件測試與修復**: 1-2週
- **總計**: 6-9週

**說明**：
- 原計劃 3 週過於樂觀
- 多顯示器支援增加 1 週
- DDC/CI 調試困難，需要多種硬件測試
- 極端場景測試需要逐一驗證
- 硬件兼容性問題難以預測

---

## 二、系統架構

> **本章概述**: 介紹軟件的整體架構、模組劃分和 Provider 選擇策略。

### 2.1 整體架構圖

```
┌─────────────────────────────────────────┐
│         BrightnessControl.exe           │
│                                         │
│  ┌─────────────┐    ┌───────────────┐  │
│  │  UI Layer   │    │   CLI Layer   │  │
│  │ - TrayIcon  │    │ - get/set     │  │
│  │ - Slider    │    │ - list        │  │
│  │ - Hotkeys   │    │               │  │
│  └──────┬──────┘    └───────┬───────┘  │
│         │                   │          │
│         └─────────┬─────────┘          │
│                   │                    │
│         ┌─────────▼─────────┐          │
│         │ BrightnessManager │          │
│         │  - Provider選擇   │          │
│         │  - 平滑過渡       │          │
│         │  - 事件處理       │          │
│         └─────────┬─────────┘          │
│                   │                    │
│         ┌─────────▼─────────┐          │
│         │  Provider接口層   │          │
│         └─────────┬─────────┘          │
│                   │                    │
│    ┌──────────────┼──────────────┐     │
│    │              │              │     │
│ ┌──▼───┐    ┌─────▼────┐   ┌────▼───┐ │
│ │ WMI  │    │   DDC    │   │ Gamma  │ │
│ │      │    │  (VCP)   │   │ (Ramp) │ │
│ └──┬───┘    └─────┬────┘   └────┬───┘ │
│    │              │              │     │
└────┼──────────────┼──────────────┼─────┘
     │              │              │
     ▼              ▼              ▼
  內置屏       外置顯示器      通用降級
```

### 2.2 模組劃分

```
BrightnessControl/
├── Core/
│   ├── BrightnessManager.cs      // 核心管理器
│   ├── MonitorInfo.cs            // 顯示器信息
│   ├── MultiMonitorController.cs // 多顯示器控制器
│   ├── IBrightnessProvider.cs    // 提供者接口
│   ├── WmiProvider.cs            // WMI 方式
│   ├── DdcProvider.cs            // DDC/CI 方式
│   └── GammaProvider.cs          // Gamma 方式
├── UI/
│   ├── TrayIcon.cs               // 系統托盤
│   ├── SliderWindow.cs           // 調節滑塊
│   └── SettingsWindow.cs         // 設定視窗
├── Utils/
│   ├── SmoothTransition.cs       // 平滑過渡
│   ├── HotkeyManager.cs          // 快捷鍵
│   ├── Config.cs                 // 配置管理
│   ├── Logger.cs                 // 日誌
│   └── CrashRecovery.cs          // 崩潰恢復
└── Program.cs                    // 入口點
```

### 2.3 調節優先級策略

```csharp
// 按優先級嘗試不同方式
public async Task<bool> SetBrightness(int value)
{
    // 優先 WMI（最穩定）
    if (await wmiProvider.TrySet(value))
        return true;

    // 其次 DDC/CI（外置顯示器）
    if (await ddcProvider.TrySet(value))
        return true;

    // 最後 Gamma（兜底方案）
    return await gammaProvider.TrySet(value);
}
```

---

## 三、核心功能實現

> **本章概述**: 詳細說明三種亮度控制方式（WMI、DDC/CI、Gamma）的實現，以及多顯示器支援和平滑過渡算法。
>
> **⚠️ 重點關注**:
> - [3.4 DDC/CI 提供者](#34-ddcci-提供者含重試與降級機制) - 包含完整的重試和降級邏輯
> - [3.6 平滑過渡算法](#36-平滑過渡算法優化版) - 根據 Provider 動態調整步長

### 3.1 顯示器信息與多顯示器支援

#### 顯示器信息結構
```csharp
public class MonitorInfo
{
    public string DeviceId { get; set; }           // 設備唯一標識
    public string DeviceName { get; set; }         // 設備名稱
    public string FriendlyName { get; set; }       // 友好名稱（如 "Dell U2720Q"）
    public bool IsInternal { get; set; }           // 是否內置顯示器
    public IntPtr Handle { get; set; }             // 顯示器句柄
    public Rectangle Bounds { get; set; }          // 螢幕範圍
    public IBrightnessProvider Provider { get; set; } // 當前使用的 Provider
}
```

#### 多顯示器控制器
```csharp
public class MultiMonitorController
{
    private List<MonitorInfo> _monitors = new();
    private readonly List<IBrightnessProvider> _providers;

    [DllImport("user32.dll")]
    static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr lprcClip, MonitorEnumProc lpfnEnum, IntPtr dwData);

    public async Task<List<MonitorInfo>> EnumerateMonitors()
    {
        _monitors.Clear();

        // 枚舉所有顯示器
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr hMonitor, IntPtr hdcMonitor, ref RECT lprcMonitor, IntPtr dwData) =>
        {
            var monitor = new MonitorInfo
            {
                Handle = hMonitor,
                DeviceName = GetMonitorDeviceName(hMonitor),
                FriendlyName = GetMonitorFriendlyName(hMonitor),
                IsInternal = IsInternalMonitor(hMonitor),
                Bounds = new Rectangle(lprcMonitor.Left, lprcMonitor.Top,
                                      lprcMonitor.Right - lprcMonitor.Left,
                                      lprcMonitor.Bottom - lprcMonitor.Top)
            };

            _monitors.Add(monitor);
            return true;
        }, IntPtr.Zero);

        // 為每個顯示器分配最佳 Provider
        foreach (var monitor in _monitors)
        {
            monitor.Provider = await SelectBestProvider(monitor);
        }

        return _monitors;
    }

    private async Task<IBrightnessProvider> SelectBestProvider(MonitorInfo monitor)
    {
        // 內置顯示器優先 WMI
        if (monitor.IsInternal)
        {
            var wmi = _providers.OfType<WmiProvider>().FirstOrDefault();
            if (wmi != null && await wmi.IsSupported())
                return wmi;
        }

        // 外置顯示器嘗試 DDC
        var ddc = _providers.OfType<DdcProvider>().FirstOrDefault();
        if (ddc != null && await ddc.IsSupportedForMonitor(monitor.Handle))
            return ddc;

        // 降級到 Gamma（一定可用）
        return _providers.OfType<GammaProvider>().FirstOrDefault();
    }

    public async Task SetBrightnessAllMonitors(int value, bool syncMode = true)
    {
        if (syncMode)
        {
            // 同步模式：所有顯示器並行調節（優化版）
            var tasks = _monitors.Select(m => Task.Run(async () =>
            {
                await SetBrightnessForMonitor(m, value);
            })).ToList();

            // 優化：僅等待最快的那個完成（改善用戶體驗）
            // 其他顯示器繼續在後台完成過渡
            if (tasks.Count > 0)
            {
                await Task.WhenAny(tasks);
                _logger.Debug($"首個顯示器調節完成，其他 {tasks.Count - 1} 個在後台繼續");

                // 可選：等待所有任務完成（確保一致性）
                // await Task.WhenAll(tasks);
            }
        }
        else
        {
            // 獨立模式：保持每個顯示器的獨立亮度
            // （需要存儲每個顯示器的亮度偏移）
        }
    }

    private async Task SetBrightnessForMonitor(MonitorInfo monitor, int value)
    {
        try
        {
            await monitor.Provider.SetBrightness(value);
            _logger.Info($"顯示器 {monitor.FriendlyName} 亮度設定為 {value}% ({monitor.Provider.Name})");
        }
        catch (Exception ex)
        {
            _logger.Error($"顯示器 {monitor.FriendlyName} 設定失敗: {ex.Message}");
        }
    }
}
```

### 3.2 提供者接口定義

```csharp
public interface IBrightnessProvider
{
    string Name { get; }
    Task<bool> IsSupported();
    Task<bool> IsSupportedForMonitor(IntPtr hMonitor); // 檢查特定顯示器
    Task<int?> GetBrightness();
    Task<int?> GetBrightnessForMonitor(IntPtr hMonitor); // 獲取特定顯示器亮度
    Task<bool> SetBrightness(int value); // 0-100（默認顯示器）
    Task<bool> SetBrightnessForMonitor(IntPtr hMonitor, int value); // 特定顯示器
}
```

### 3.3 WMI 提供者

> **推薦場景**: 筆記本內置顯示器（最穩定的方式）

**Windows API**: `WmiMonitorBrightnessMethods`

**適用場景**:
- 筆記本內置顯示器
- 部分支援 WMI 嘅品牌顯示器

**實現要點**:
```csharp
public class WmiProvider : IBrightnessProvider
{
    public async Task<bool> SetBrightness(int value)
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "root\\WMI",
                "SELECT * FROM WmiMonitorBrightnessMethods"
            );

            foreach (ManagementObject obj in searcher.Get())
            {
                obj.InvokeMethod("WmiSetBrightness", new object[] {
                    1,      // Timeout (秒)
                    value   // 亮度 (0-100)
                });
                return true;
            }
            return false;
        }
        catch { return false; }
    }
}
```

**優勢**:
- 最快最穩定
- 硬件級亮度調節
- 設定持久化

**限制**:
- 僅支援內置顯示器
- 可能需要特定權限

### 3.4 DDC/CI 提供者（含重試與降級機制）

**Windows API**: `GetPhysicalMonitorsFromHMONITOR` + `SetVCPFeature`

**適用場景**:
- 外置顯示器
- 支援 DDC/CI 協議嘅設備

**實現要點**:
```csharp
public class DdcProvider : IBrightnessProvider
{
    [DllImport("dxva2.dll")]
    static extern bool SetVCPFeature(IntPtr hMonitor, byte bVCPCode, uint dwNewValue);

    [DllImport("dxva2.dll")]
    static extern bool GetVCPFeatureAndVCPFeatureReply(IntPtr hMonitor, byte bVCPCode,
        out uint pvct, out uint currentValue, out uint maxValue);

    private const int MAX_RETRIES = 3;
    private const int RETRY_DELAY_MS = 200;
    private int _consecutiveFailures = 0;
    private const int FAILURE_THRESHOLD = 5;
    private bool _isDisabled = false;

    public async Task<bool> SetBrightness(int value)
    {
        // 如果已被禁用，直接返回失敗
        if (_isDisabled) return false;

        for (int attempt = 0; attempt < MAX_RETRIES; attempt++)
        {
            try
            {
                var monitor = GetPhysicalMonitor();

                // VCP Code 0x10 = Brightness
                bool success = SetVCPFeature(monitor, 0x10, (uint)value);

                if (!success)
                {
                    _logger.Warn($"DDC SetVCPFeature 失敗 (attempt {attempt + 1}/{MAX_RETRIES})");

                    if (attempt < MAX_RETRIES - 1)
                    {
                        await Task.Delay(RETRY_DELAY_MS);
                        continue;
                    }
                    else
                    {
                        break; // 重試次數用盡
                    }
                }

                // 回讀驗證（容差 ±2）
                await Task.Delay(100);
                bool readSuccess = GetVCPFeatureAndVCPFeatureReply(monitor, 0x10,
                    out _, out uint current, out _);

                if (readSuccess && Math.Abs((int)current - value) <= 2)
                {
                    // 成功，重置失敗計數器
                    _consecutiveFailures = 0;
                    return true;
                }

                _logger.Warn($"DDC 回讀驗證失敗: 期望 {value}, 實際 {current} (attempt {attempt + 1})");

                if (attempt < MAX_RETRIES - 1)
                {
                    await Task.Delay(RETRY_DELAY_MS);
                }
            }
            catch (Exception ex)
            {
                _logger.Warn($"DDC 設定異常 (attempt {attempt + 1}): {ex.Message}");

                if (attempt < MAX_RETRIES - 1)
                {
                    await Task.Delay(RETRY_DELAY_MS);
                }
            }
        }

        // 所有重試都失敗
        _consecutiveFailures++;

        // 連續失敗 5 次，自動禁用此顯示器的 DDC
        if (_consecutiveFailures >= FAILURE_THRESHOLD)
        {
            _isDisabled = true;
            _logger.Error($"DDC 連續失敗 {FAILURE_THRESHOLD} 次，已自動禁用。將降級到 Gamma 控制。");

            // 可選：顯示托盤通知
            ShowNotification("外置顯示器不支援 DDC，已切換到軟件調光");
        }

        return false;
    }

    public bool IsDisabled() => _isDisabled;

    public void ResetFailureCount()
    {
        _consecutiveFailures = 0;
        _isDisabled = false;
        _logger.Info("DDC 失敗計數器已重置");
    }
}
```

**優勢**:
- 支援外置顯示器
- 硬件級控制
- **智能重試機制**：單次失敗重試 3 次，連續失敗 5 次自動降級

**限制**:
- 約 30% 顯示器會隨機忽略命令
- 部分顯示器收到命令會短暫黑屏
- 需要顯示器開啟 DDC/CI 功能

**降級策略**:
- 連續失敗 5 次後自動禁用 DDC
- 顯示通知告知用戶已切換到 Gamma 控制
- 提供手動重置選項（用戶可嘗試重新啟用）

### 3.5 Gamma 提供者

> **⚠️ 警告**: 這是降級方案，僅在 WMI/DDC 都失敗時使用。Gamma 調節並非真實亮度，且在某些場景下會被重置。

**Windows API**: `SetDeviceGammaRamp`

**適用場景**:
- 通用降級方案
- WMI/DDC 都失敗時使用

**實現要點**:
```csharp
public class GammaProvider : IBrightnessProvider
{
    [DllImport("gdi32.dll")]
    static extern bool SetDeviceGammaRamp(IntPtr hDC, ref RAMP lpRamp);

    public async Task<bool> SetBrightness(int value)
    {
        try
        {
            var ramp = new RAMP();
            double brightness = value / 100.0;

            for (int i = 0; i < 256; i++)
            {
                ushort v = (ushort)(i * 256 * brightness);
                ramp.Red[i] = ramp.Green[i] = ramp.Blue[i] = v;
            }

            var dc = GetDC(IntPtr.Zero);
            bool success = SetDeviceGammaRamp(dc, ref ramp);
            ReleaseDC(IntPtr.Zero, dc);

            return success;
        }
        catch { return false; }
    }
}
```

**優勢**:
- 一定會成功
- 支援所有顯示器
- 可以做 60fps 平滑過渡

**限制**:
- 僅影響顏色曲線，非真實亮度
- 重啟或會話切換後失效
- 全屏獨佔應用可能重置
- HDR 模式下可能唔生效

### 3.6 平滑過渡算法（優化版）

**關鍵改進**：根據 Provider 類型動態調整步長，避免硬件過載

```csharp
public class SmoothTransition
{
    private int _currentValue;
    private CancellationTokenSource _cts;
    private IBrightnessProvider _activeProvider;

    public async Task AnimateTo(int target, IBrightnessProvider provider, Func<int, Task<bool>> applyFunc)
    {
        // 取消之前嘅過渡
        _cts?.Cancel();
        _cts = new CancellationTokenSource();

        _activeProvider = provider;

        // 根據 Provider 類型選擇步長和延遲
        (int stepSize, int stepDelay) = GetTransitionParameters(provider);

        int direction = Math.Sign(target - _currentValue);

        while (Math.Abs(target - _currentValue) > stepSize && !_cts.Token.IsCancellationRequested)
        {
            _currentValue += direction * stepSize;

            // 確保不超過目標
            if ((direction > 0 && _currentValue > target) || (direction < 0 && _currentValue < target))
                _currentValue = target;

            await applyFunc(_currentValue);

            try
            {
                await Task.Delay(stepDelay, _cts.Token);
            }
            catch (TaskCanceledException)
            {
                break;
            }
        }

        // 最後一步：精確對齊目標值
        if (_currentValue != target)
        {
            _currentValue = target;
            await applyFunc(_currentValue);
        }
    }

    private (int stepSize, int stepDelay) GetTransitionParameters(IBrightnessProvider provider)
    {
        return provider switch
        {
            // Gamma：快速平滑（1% 步長，8ms 延遲）
            // 總時長：100 步 * 8ms = 800ms（流暢）
            GammaProvider => (1, 8),

            // WMI：中等平滑（5% 步長，50ms 延遲）
            // 總時長：20 步 * 50ms = 1000ms（避免驅動限流）
            WmiProvider => (5, 50),

            // DDC：大步長慢速（10% 步長，100ms 延遲）
            // 總時長：10 步 * 100ms = 1000ms（避免硬件過載）
            DdcProvider => (10, 100),

            // 默認：保守策略
            _ => (5, 50)
        };
    }

    public void Cancel()
    {
        _cts?.Cancel();
    }
}
```

**性能對比**：

| Provider | 步長 | 延遲 | 0→100 總調用次數 | 總時長 | 硬件負載 |
|---------|------|------|---------------|-------|---------|
| Gamma | 1% | 8ms | 100 次 | 800ms | ✅ 低（軟件操作） |
| WMI | 5% | 50ms | 20 次 | 1000ms | ✅ 低（避免限流） |
| DDC | 10% | 100ms | 10 次 | 1000ms | ✅ 低（避免過載） |

**原方案問題**：
- 所有 Provider 都 1% 步長
- DDC 需要 100 次硬件調用 * 100ms = 10 秒（卡死）

**新方案優勢**：
- Gamma 保持流暢（800ms）
- WMI/DDC 避免硬件過載（1 秒）
- 用戶體驗平衡

---

## 四、亮度管理器

> **本章概述**: BrightnessManager 是整個系統的核心協調層，負責 Provider 選擇、並發控制、事件處理和崩潰恢復。
>
> **⚠️ 重點關注**:
> - [4.1 核心協調邏輯](#41-核心協調邏輯優化版並發控制) - 使用 CancellationToken 避免鎖內等待
> - [4.1.1 崩潰恢復機制](#411-崩潰恢復機制擴展版) - 不僅恢復 Gamma，還恢復硬件亮度

### 4.1 核心協調邏輯（優化版並發控制）

```csharp
public class BrightnessManager : IDisposable
{
    private List<IBrightnessProvider> _providers;
    private IBrightnessProvider _activeProvider;
    private SmoothTransition _transition;
    private MultiMonitorController _multiMonitor;

    // 優化並發控制：使用 CancellationToken 避免鎖內等待
    private readonly SemaphoreSlim _setBrightnessLock = new(1, 1);
    private int _targetBrightness = 100;
    private CancellationTokenSource _debounceCts;
    private bool _isAdjusting = false;

    // 崩潰恢復
    private CrashRecovery _crashRecovery;

    public async Task Initialize()
    {
        // 初始化崩潰恢復
        _crashRecovery = new CrashRecovery();
        _crashRecovery.SaveDefaultGammaRamp();
        _crashRecovery.SaveCurrentState(); // 新增：保存硬件亮度

        // 初始化所有提供者
        _providers = new List<IBrightnessProvider>
        {
            new WmiProvider(),
            new DdcProvider(),
            new GammaProvider()
        };

        // 移除唔支援嘅
        _providers = _providers
            .Where(p => p.IsSupported().Result)
            .ToList();

        // 初始化多顯示器控制
        _multiMonitor = new MultiMonitorController(_providers);
        await _multiMonitor.EnumerateMonitors();

        // 註冊系統事件
        RegisterSystemEvents();
    }

    public async Task SetBrightness(int target)
    {
        // 取消之前的防抖任務（避免鎖內等待）
        _debounceCts?.Cancel();
        _debounceCts = new CancellationTokenSource();

        // 立即更新目標值（不阻塞）
        _targetBrightness = target;

        try
        {
            // 防抖等待（150ms 內的多次調用會被取消）
            await Task.Delay(150, _debounceCts.Token);

            // 防抖成功，獲取鎖並執行設定
            await _setBrightnessLock.WaitAsync();

            try
            {
                _isAdjusting = true;

                // 多顯示器同步調節
                await _multiMonitor.SetBrightnessAllMonitors(_targetBrightness, syncMode: true);
            }
            finally
            {
                _isAdjusting = false;
                _setBrightnessLock.Release();
            }
        }
        catch (TaskCanceledException)
        {
            // 被新的調用取消，忽略
            _logger.Debug($"亮度設定被取消（防抖）: {target}");
        }
    }

    public void Dispose()
    {
        // 停止所有 Timer
        _gammaWatchdog?.Dispose();
        _gpuMonitor?.Dispose();
        _nightLightWatcher?.Dispose();
        _debounceTimer?.Dispose();

        // 取消事件訂閱
        SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
        SystemEvents.SessionSwitch -= OnSessionSwitch;
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;

        // 恢復默認 Gamma 表
        _crashRecovery?.RestoreDefaultGamma();

        // 釋放鎖
        _setBrightnessLock?.Dispose();
    }
}
```

### 4.1.1 崩潰恢復機制（擴展版）

```csharp
public class CrashRecovery
{
    private static RAMP? _defaultGammaRamp;
    private static Dictionary<string, int> _monitorBrightness = new();
    private static readonly object _lock = new();
    private const string REGISTRY_KEY = @"Software\BrightnessControl";

    [DllImport("gdi32.dll")]
    static extern bool GetDeviceGammaRamp(IntPtr hDC, ref RAMP lpRamp);

    [DllImport("gdi32.dll")]
    static extern bool SetDeviceGammaRamp(IntPtr hDC, ref RAMP lpRamp);

    [DllImport("user32.dll")]
    static extern IntPtr GetDC(IntPtr hWnd);

    [DllImport("user32.dll")]
    static extern bool ReleaseDC(IntPtr hWnd, IntPtr hDC);

    public void SaveDefaultGammaRamp()
    {
        lock (_lock)
        {
            if (_defaultGammaRamp != null)
                return; // 已保存

            try
            {
                var ramp = new RAMP
                {
                    Red = new ushort[256],
                    Green = new ushort[256],
                    Blue = new ushort[256]
                };

                var dc = GetDC(IntPtr.Zero);
                bool success = GetDeviceGammaRamp(dc, ref ramp);
                ReleaseDC(IntPtr.Zero, dc);

                if (success)
                {
                    _defaultGammaRamp = ramp;
                    Logger.Info("默認 Gamma 表已保存");
                }
            }
            catch (Exception ex)
            {
                Logger.Error($"保存默認 Gamma 表失敗: {ex.Message}");
            }
        }
    }

    // 新增：保存當前硬件亮度狀態
    public void SaveCurrentState(List<MonitorInfo> monitors)
    {
        lock (_lock)
        {
            try
            {
                _monitorBrightness.Clear();

                // 保存每個顯示器的當前亮度（僅硬件 Provider）
                foreach (var monitor in monitors)
                {
                    if (monitor.Provider is not GammaProvider)
                    {
                        var brightness = monitor.Provider.GetBrightness().Result;
                        if (brightness.HasValue)
                        {
                            _monitorBrightness[monitor.DeviceId] = brightness.Value;
                            Logger.Debug($"保存 {monitor.FriendlyName} 亮度: {brightness.Value}%");
                        }
                    }
                }

                // 持久化到注冊表
                if (_monitorBrightness.Count > 0)
                {
                    using var key = Registry.CurrentUser.CreateSubKey(REGISTRY_KEY);
                    key.SetValue("LastKnownBrightness",
                        JsonSerializer.Serialize(_monitorBrightness));
                    Logger.Info($"已保存 {_monitorBrightness.Count} 個顯示器的亮度狀態");
                }
            }
            catch (Exception ex)
            {
                Logger.Error($"保存硬件亮度狀態失敗: {ex.Message}");
            }
        }
    }

    public void RestoreDefaultGamma()
    {
        lock (_lock)
        {
            if (_defaultGammaRamp == null)
                return;

            try
            {
                var ramp = _defaultGammaRamp.Value;
                var dc = GetDC(IntPtr.Zero);
                SetDeviceGammaRamp(dc, ref ramp);
                ReleaseDC(IntPtr.Zero, dc);

                Logger.Info("默認 Gamma 表已恢復");
            }
            catch (Exception ex)
            {
                Logger.Error($"恢復默認 Gamma 表失敗: {ex.Message}");
            }
        }
    }

    // 新增：恢復硬件亮度狀態
    public void RestoreHardwareBrightness(List<MonitorInfo> monitors)
    {
        lock (_lock)
        {
            try
            {
                // 從注冊表讀取保存的狀態
                using var key = Registry.CurrentUser.OpenSubKey(REGISTRY_KEY);
                if (key == null)
                {
                    Logger.Warn("未找到保存的亮度狀態");
                    return;
                }

                var savedJson = key.GetValue("LastKnownBrightness") as string;
                if (string.IsNullOrEmpty(savedJson))
                    return;

                var savedBrightness = JsonSerializer.Deserialize<Dictionary<string, int>>(savedJson);
                if (savedBrightness == null || savedBrightness.Count == 0)
                    return;

                // 恢復每個顯示器的亮度
                foreach (var kvp in savedBrightness)
                {
                    var monitor = monitors.FirstOrDefault(m => m.DeviceId == kvp.Key);
                    if (monitor != null && monitor.Provider is not GammaProvider)
                    {
                        try
                        {
                            monitor.Provider.SetBrightness(kvp.Value).Wait();
                            Logger.Info($"已恢復 {monitor.FriendlyName} 亮度: {kvp.Value}%");
                        }
                        catch (Exception ex)
                        {
                            Logger.Error($"恢復 {monitor.FriendlyName} 失敗: {ex.Message}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Error($"恢復硬件亮度失敗: {ex.Message}");
            }
        }
    }

    public static void RegisterCrashHandlers()
    {
        // 正常退出
        AppDomain.CurrentDomain.ProcessExit += (s, e) =>
        {
            var recovery = new CrashRecovery();
            recovery.RestoreDefaultGamma();
            Logger.Info("程序正常退出，已恢復 Gamma 表");
        };

        // 未處理異常（崩潰）
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
        {
            var recovery = new CrashRecovery();
            recovery.RestoreDefaultGamma();
            Logger.Error($"程序崩潰，已恢復 Gamma 表。異常: {e.ExceptionObject}");
        };

        // Ctrl+C 或任務管理器結束
        Console.CancelKeyPress += (s, e) =>
        {
            var recovery = new CrashRecovery();
            recovery.RestoreDefaultGamma();
            Logger.Info("接收到終止信號，已恢復 Gamma 表");
        };

        // Windows 會話結束（關機、登出）
        SystemEvents.SessionEnding += (s, e) =>
        {
            var recovery = new CrashRecovery();
            recovery.RestoreDefaultGamma();
            Logger.Info($"會話結束 ({e.Reason})，已恢復 Gamma 表");
        };
    }
}
```

### 4.2 事件處理（防閃爍核心）

**設計原則：所有系統事件後，平滑恢復亮度，絕不允許瞬間跳變**

```csharp
public class BrightnessManager
{
    private int _targetBrightness;
    private Timer _restoreTimer;

    public void RegisterSystemEvents()
    {
        // 1. 顯示器變更（拔插顯示器、解析度變更）
        SystemEvents.DisplaySettingsChanged += async (s, e) =>
        {
            await HandleDisplayChange();
        };

        // 2. 會話切換（鎖定/解鎖）
        SystemEvents.SessionSwitch += async (s, e) =>
        {
            if (e.Reason == SessionSwitchReason.SessionUnlock ||
                e.Reason == SessionSwitchReason.SessionLogon)
            {
                await HandleSessionRestore();
            }
        };

        // 3. 電源模式變更（切換顯卡）
        SystemEvents.PowerModeChanged += async (s, e) =>
        {
            if (e.Mode == PowerModes.Resume)
            {
                await HandlePowerRestore();
            }
        };

        // 4. 監聽 explorer.exe 重啟
        WatchExplorerProcess();
    }

    private async Task HandleDisplayChange()
    {
        _logger.Info("檢測到顯示器變更");

        // 延遲 500ms，等待系統穩定
        await Task.Delay(500);

        // 重新檢測顯示器
        await RedetectMonitors();

        // 平滑恢復亮度（唔係瞬間設定）
        await RestoreBrightnessSmoothly();
    }

    private async Task HandleSessionRestore()
    {
        _logger.Info("會話恢復，準備恢復亮度");

        // Gamma 會被系統重置，需要重新應用
        if (_activeProvider is GammaProvider)
        {
            await Task.Delay(300); // 等待桌面完全載入
            await RestoreBrightnessSmoothly();
        }
    }

    private async Task HandlePowerRestore()
    {
        _logger.Info("電源模式變更（可能切換顯卡）");

        // 重新初始化所有 providers
        await Initialize();
        await RestoreBrightnessSmoothly();
    }

    private async Task RestoreBrightnessSmoothly()
    {
        // 使用平滑過渡，唔係直接設定
        await _transition.AnimateTo(_targetBrightness, async (step) =>
        {
            foreach (var provider in _providers)
            {
                if (await provider.SetBrightness(step))
                    return true;
            }
            return false;
        });
    }

    private void WatchExplorerProcess()
    {
        // 監聽 explorer.exe 進程重啟
        var query = new WqlEventQuery("SELECT * FROM Win32_ProcessStartTrace WHERE ProcessName = 'explorer.exe'");
        var watcher = new ManagementEventWatcher(query);

        watcher.EventArrived += async (s, e) =>
        {
            _logger.Info("Explorer.exe 重啟，延遲恢復亮度");
            await Task.Delay(1000); // 等待托盤載入
            await RestoreBrightnessSmoothly();
        };

        watcher.Start();
    }
}
```

---

## 五、極端場景處理（防閃爍保證）

> **本章概述**: 詳細說明如何處理各種極端場景（顯卡切換、全屏應用、Night Light 等），確保主動調節無閃爍，被動恢復快速。
>
> **⚠️ 關鍵承諾**:
> - **主動場景**（用戶操作、系統事件）：絕不允許瞬間跳變
> - **被動場景**（全屏應用重置 Gamma）：1-2 秒內自動恢復

### 5.1 場景 1：切換顯卡（筆記本 iGPU ↔ dGPU）

**問題**：顯卡切換會導致顯示器重新初始化，Gamma 表被重置

**解決方案（雙重保險）**：事件監聽 + 輪詢檢測
```csharp
// 方法 1：監聽電源模式變更（涵蓋大部分情況）
SystemEvents.PowerModeChanged += async (s, e) =>
{
    if (e.Mode == PowerModes.StatusChange ||
        e.Mode == PowerModes.Resume)
    {
        _logger.Info("電源模式變更（可能切換顯卡）");
        await Task.Delay(500);
        await RedetectMonitors();
        await RestoreBrightnessSmoothly();
    }
};

// 方法 2：輪詢檢測當前激活 GPU（兜底方案）
private string _currentGpu;
private Timer _gpuMonitor;

public void StartGpuMonitor()
{
    // 獲取初始 GPU
    _currentGpu = GetActiveGpu();

    _gpuMonitor = new Timer(async _ =>
    {
        var gpu = GetActiveGpu();
        if (gpu != _currentGpu && !string.IsNullOrEmpty(gpu))
        {
            _logger.Info($"檢測到顯卡切換：{_currentGpu} → {gpu}");
            _currentGpu = gpu;

            await Task.Delay(500);
            await RedetectMonitors();
            await RestoreBrightnessSmoothly();
        }
    }, null, 3000, 3000); // 每 3 秒檢查一次

    // CPU 佔用：每 3 秒執行一次 WMI 查詢，< 0.05% CPU
}

private string GetActiveGpu()
{
    try
    {
        using var searcher = new ManagementObjectSearcher(
            "SELECT * FROM Win32_VideoController WHERE CurrentRefreshRate > 0"
        );

        foreach (ManagementObject obj in searcher.Get())
        {
            return obj["Name"]?.ToString() ?? "";
        }
    }
    catch { }
    return "";
}
```

**智能休眠優化**（降低待機 CPU）：
```csharp
// 用戶無操作 5 分鐘後，降低監聽頻率
private DateTime _lastUserActivity = DateTime.Now;

public void OnUserActivity()
{
    _lastUserActivity = DateTime.Now;

    // 恢復正常頻率
    _gpuMonitor?.Change(3000, 3000);
    _gammaWatchdog?.Change(1000, Timeout.Infinite);
}

public void CheckIdleAndSleep()
{
    var idleMinutes = (DateTime.Now - _lastUserActivity).TotalMinutes;

    if (idleMinutes > 5)
    {
        // 降低監聽頻率
        _gpuMonitor?.Change(10000, 10000); // 10秒
        _gammaWatchdog?.Change(5000, Timeout.Infinite); // 5秒
        _logger.Info("進入休眠模式，降低監聽頻率");
    }
}
```

### 5.2 場景 2：打開全屏軟件（遊戲、視頻播放器）

**問題**：全屏獨佔應用會重置 Gamma 表

**解決方案（優化版）**：智能 Watchdog（動態間隔）
```csharp
private Timer _gammaWatchdog;
private bool _isAdjusting = false;

[DllImport("user32.dll")]
static extern IntPtr GetForegroundWindow();

[DllImport("user32.dll")]
static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

public void StartGammaWatchdog()
{
    // 如果使用 Gamma provider，啟動智能監聽
    if (_activeProvider is not GammaProvider)
        return;

    _gammaWatchdog = new Timer(async _ =>
    {
        // 如果正在調節，跳過檢查
        if (_isAdjusting) return;

        // 檢測全屏應用（全屏時更頻繁檢查）
        bool isFullscreen = IsFullscreenApp();
        int nextInterval = isFullscreen ? 1000 : 2000;

        // 快速檢查當前亮度
        var current = await _gammaProvider.GetBrightness();

        // 容差 ±2，避免頻繁重置
        if (current.HasValue && Math.Abs(current.Value - _targetBrightness) > 2)
        {
            _logger.Info($"Gamma 被重置（{current} → {_targetBrightness}），靜默恢復");
            // 被重置，靜默恢復（唔使用平滑過渡，直接設定）
            await _gammaProvider.SetBrightness(_targetBrightness);
        }

        // 動態調整間隔
        _gammaWatchdog.Change(nextInterval, Timeout.Infinite);
    }, null, 1000, Timeout.Infinite); // 初始 1 秒後執行

    // CPU 佔用：
    // - 正常模式：每 2 秒執行一次 GetDeviceGammaRamp，< 0.05% CPU
    // - 全屏模式：每 1 秒執行一次，< 0.1% CPU
}

public void StopGammaWatchdog()
{
    _gammaWatchdog?.Dispose();
    _gammaWatchdog = null;
}

private bool IsFullscreenApp()
{
    try
    {
        var hwnd = GetForegroundWindow();
        if (hwnd == IntPtr.Zero) return false;

        GetWindowRect(hwnd, out RECT rect);
        var screen = Screen.FromHandle(hwnd);

        // 判斷係咪全屏（容差 10px）
        return rect.Width >= screen.Bounds.Width - 10 &&
               rect.Height >= screen.Bounds.Height - 10;
    }
    catch { return false; }
}
```

### 5.3 場景 3：重啟 Windows 資源管理器（explorer.exe）

**問題**：系統托盤消失，Gamma 表可能被重置

**解決方案**：
```csharp
private void WatchExplorerProcess()
{
    var query = new WqlEventQuery(
        "SELECT * FROM Win32_ProcessStartTrace WHERE ProcessName = 'explorer.exe'"
    );
    var watcher = new ManagementEventWatcher(query);

    watcher.EventArrived += async (s, e) =>
    {
        _logger.Info("Explorer 重啟");

        // 等待系統托盤初始化
        await Task.Delay(1000);

        // 重新創建托盤圖標
        _trayIcon.Recreate();

        // 平滑恢復亮度
        await RestoreBrightnessSmoothly();
    };

    watcher.Start();
}
```

### 5.4 場景 4：進入/退出夜間模式（Night Light）

**問題**：Night Light 會持續修改 Gamma 表，與我哋嘅設定衝突

**解決方案（增強版智能切換）**：檢測 Night Light，測試可靠性後切換到硬件 Provider
```csharp
private bool _nightLightActive = false;
private IBrightnessProvider _fallbackProvider;

// 監聽 Night Light 狀態變更
private void WatchNightLightChanges()
{
    var nightLightWatcher = new Timer(async _ =>
    {
        bool isNightLightOn = CheckNightLightStatus();

        // 狀態變更時處理
        if (isNightLightOn != _nightLightActive)
        {
            _nightLightActive = isNightLightOn;

            if (isNightLightOn && _activeProvider is GammaProvider)
            {
                _logger.Warn("Night Light 已開啟，嘗試切換到硬件亮度控制");

                // 保存當前 Provider 作為降級方案
                _fallbackProvider = _activeProvider;

                // 嘗試切換到可靠的硬件 Provider
                bool switchSuccess = await TrySwitchToHardwareProvider();

                if (!switchSuccess)
                {
                    // 切換失敗，顯示用戶通知
                    ShowNotification(
                        "Night Light 已開啟",
                        "建議暫時關閉 Night Light 以避免與亮度控制衝突",
                        NotificationIcon.Warning
                    );
                    _logger.Warn("無可用硬件控制，Gamma 控制可能與 Night Light 衝突");
                }
            }
            else if (!isNightLightOn)
            {
                _logger.Info("Night Light 已關閉，恢復最佳 Provider 選擇");
                // 重新初始化 providers，恢復最佳選擇
                await RedetectMonitors();
                await RestoreBrightnessSmoothly();
            }
        }
    }, null, 2000, 5000); // 初始 2 秒，之後每 5 秒檢查一次

    // CPU 佔用：每 5 秒讀取一次登錄檔，< 0.01% CPU
}

// 新增：測試 Provider 可靠性並切換
private async Task<bool> TrySwitchToHardwareProvider()
{
    foreach (var provider in _providers)
    {
        if (provider is GammaProvider)
            continue; // 跳過 Gamma

        if (!await provider.IsSupported())
            continue; // 跳過不支援的

        // 測試可靠性（3 次設定測試）
        if (await TestProviderReliability(provider))
        {
            _activeProvider = provider;
            _logger.Info($"已成功切換到 {provider.Name}");
            await RestoreBrightnessSmoothly();
            return true;
        }
        else
        {
            _logger.Warn($"{provider.Name} 可靠性測試失敗，嘗試下一個");
        }
    }

    return false; // 所有硬件 Provider 都失敗
}

// 新增：測試 Provider 可靠性
private async Task<bool> TestProviderReliability(IBrightnessProvider provider)
{
    try
    {
        // 測試 3 次設定，確保穩定
        for (int i = 0; i < 3; i++)
        {
            int testValue = 50 + (i * 10); // 測試 50, 60, 70
            if (!await provider.SetBrightness(testValue))
            {
                _logger.Debug($"{provider.Name} 測試失敗於 {testValue}%");
                return false;
            }

            await Task.Delay(100); // 等待硬件穩定
        }

        return true;
    }
    catch (Exception ex)
    {
        _logger.Error($"{provider.Name} 可靠性測試異常: {ex.Message}");
        return false;
    }
}

private bool CheckNightLightStatus()
{
    try
    {
        // 方法 1：檢查登錄檔
        var key = Registry.CurrentUser.OpenSubKey(
            @"Software\Microsoft\Windows\CurrentVersion\CloudStore\Store\Cache\DefaultAccount"
        );

        if (key != null)
        {
            var subKeyNames = key.GetSubKeyNames();
            foreach (var name in subKeyNames)
            {
                if (name.Contains("bluelightreduction.bluelightreductionstate"))
                {
                    var stateKey = key.OpenSubKey(name + @"\Current");
                    if (stateKey != null)
                    {
                        var data = stateKey.GetValue("Data");
                        if (data != null)
                        {
                            // 解析 binary data，檢查 Night Light 係咪開啟
                            byte[] bytes = data as byte[];
                            if (bytes != null && bytes.Length > 24)
                            {
                                // Byte 23 or 24 通常表示開關狀態
                                return bytes[23] == 0x15 || bytes[24] == 0x01;
                            }
                        }
                    }
                }
            }
        }

        // 方法 2（備選）：檢查系統設定
        var settingsKey = Registry.CurrentUser.OpenSubKey(
            @"Software\Microsoft\Windows\CurrentVersion\CloudStore\Store\DefaultAccount\Current\default$windows.data.bluelightreduction.settings\windows.data.bluelightreduction.settings"
        );

        return settingsKey != null;
    }
    catch (Exception ex)
    {
        _logger.Warn($"檢查 Night Light 狀態失敗: {ex.Message}");
        return false;
    }
}
```

**備選方案**（如果硬件切換失敗）：
```csharp
// 如果必須使用 Gamma，嘗試疊加 Night Light 效果
private async Task ApplyBrightnessWithNightLight(int brightness)
{
    if (!_nightLightActive)
    {
        // 正常設定
        await _gammaProvider.SetBrightness(brightness);
        return;
    }

    // Night Light 開啟時，調整 Gamma 曲線以疊加效果
    // 讀取當前 Gamma（包含 Night Light 效果）
    var currentRamp = GetCurrentGammaRamp();

    // 疊加亮度調整（保持 Night Light 嘅色溫效果）
    var adjustedRamp = ApplyBrightnessToRamp(currentRamp, brightness);

    // 設定回去
    SetDeviceGammaRamp(adjustedRamp);
}
```

### 5.5 場景 5：進入設置｜顯示（Windows 設定頁面）

**問題**：打開顯示設定頁面時，系統可能會重置 Gamma

**解決方案**：
```csharp
// 方案 1：檢測設定視窗
private void WatchSettingsWindow()
{
    var timer = new Timer(_ =>
    {
        var hwnd = FindWindow("ApplicationFrameWindow", "設定");
        if (hwnd != IntPtr.Zero)
        {
            // 設定視窗開啟中
            // 每 2 秒重新應用 Gamma
            Task.Run(async () => await ReapplyGamma());
        }
    }, null, 0, 2000);
}

// 方案 2：使用 Gamma Watchdog（推薦）
// 無論咩情況，每 5 秒自動檢查同恢復
```

### 5.6 統一防閃爍策略

**核心原則**：
1. **永遠使用平滑過渡**，唔係瞬間設定
2. **所有恢復操作延遲 300-500ms**，等系統穩定
3. **Gamma provider 啟用 Watchdog**，自動修復被重置嘅情況
4. **事件驅動 + 輪詢混合**：重要事件用事件監聽，Gamma 用輪詢兜底

```csharp
public class AntiFlickerStrategy
{
    private int _targetBrightness;
    private DateTime _lastApplyTime;

    public async Task SafeRestoreBrightness()
    {
        // 防抖：距離上次應用 < 200ms，唔重複操作
        if ((DateTime.Now - _lastApplyTime).TotalMilliseconds < 200)
            return;

        _lastApplyTime = DateTime.Now;

        // 平滑恢復（唔係瞬間跳變）
        await _transition.AnimateTo(_targetBrightness, async (step) =>
        {
            foreach (var provider in _providers)
            {
                if (await provider.SetBrightness(step))
                    return true;
            }
            return false;
        });
    }
}
```

---

## 六、用戶界面

### 6.1 系統托盤

```csharp
public class TrayIcon
{
    private NotifyIcon _icon;

    public void Initialize()
    {
        _icon = new NotifyIcon
        {
            Icon = Resources.BrightnessIcon,
            Visible = true,
            Text = "亮度控制"
        };

        // 右鍵菜單
        _icon.ContextMenuStrip = new ContextMenuStrip();
        _icon.ContextMenuStrip.Items.Add("設定", null, OnSettings);
        _icon.ContextMenuStrip.Items.Add("開機啟動", null, OnToggleStartup);
        _icon.ContextMenuStrip.Items.Add("退出", null, OnExit);

        // 左鍵顯示滑桿
        _icon.MouseClick += (s, e) =>
        {
            if (e.Button == MouseButtons.Left)
                ShowSlider();
        };
    }
}
```

**功能**:
- 左鍵點擊：顯示滑塊
- 右鍵點擊：顯示菜單
- 圖標顯示當前狀態

### 6.2 滑塊窗口

**設計要點**:
- 無邊框半透明窗口
- 鼠標移開 2 秒後自動隱藏
- 顯示當前亮度百分比
- 位置喺托盤圖標附近

### 6.3 快捷鍵

```csharp
public class HotkeyManager
{
    [DllImport("user32.dll")]
    static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    public void Register()
    {
        RegisterHotKey(_handle, 1, MOD_CONTROL | MOD_ALT, VK_UP);
        RegisterHotKey(_handle, 2, MOD_CONTROL | MOD_ALT, VK_DOWN);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY)
        {
            int id = m.WParam.ToInt32();
            if (id == 1) _manager.AdjustBrightness(+10);
            if (id == 2) _manager.AdjustBrightness(-10);
        }
    }
}
```

**默認快捷鍵**:
- `Ctrl + Alt + ↑`: 亮度 +10%
- `Ctrl + Alt + ↓`: 亮度 -10%

---

## 七、CLI 支援

### 7.1 參數解析

```csharp
static void Main(string[] args)
{
    if (args.Length == 0)
    {
        // 托盤模式
        Application.Run(new TrayApplication());
    }
    else
    {
        // CLI 模式
        HandleCliCommand(args);
    }
}
```

### 7.2 CLI 命令

```bash
# 獲取當前亮度
BrightnessControl.exe get

# 設定亮度為 50%
BrightnessControl.exe set 50

# 列出可用嘅控制方法
BrightnessControl.exe list

# 亮度增加 10%
BrightnessControl.exe inc 10

# 亮度減少 10%
BrightnessControl.exe dec 10
```

---

## 八、配置管理

### 8.1 配置文件

**位置**: `%APPDATA%\BrightnessControl\config.json`

```json
{
  "defaultBrightness": 70,
  "smoothTransition": true,
  "transitionMs": 200,
  "hotkeysEnabled": true,
  "hotkeyIncrease": "Ctrl+Alt+Up",
  "hotkeyDecrease": "Ctrl+Alt+Down",
  "startWithWindows": true,
  "preferredMethod": "auto",
  "logLevel": "warn"
}
```

### 8.2 狀態持久化

```csharp
// 保存到 Registry
Registry.SetValue(keyPath, "Brightness", value);

// 讀取
int saved = (int)Registry.GetValue(keyPath, "Brightness", 100);
```

---

## 九、錯誤處理

### 9.1 防禦式編碼

```csharp
public async Task<bool> SetBrightness(int value)
{
    try
    {
        return await SetBrightnessInternal(value);
    }
    catch (Exception ex)
    {
        _logger.Error($"設定亮度失敗: {ex.Message}");
        return await TryNextProvider(value);
    }
}
```

### 9.2 日誌系統

```csharp
public class Logger
{
    private string _logPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "BrightnessControl",
        "app.log"
    );

    public void Error(string message) => Write("ERROR", message);
    public void Warn(string message) => Write("WARN", message);
    public void Info(string message) => Write("INFO", message);

    private void Write(string level, string message)
    {
        // 循環日誌，最大 5MB
        File.AppendAllText(_logPath,
            $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{level}] {message}\n");
    }
}
```

---

## 十、開發計劃

> **本章概述**: 詳細的開發路線圖，分為 MVP、完善、多硬件測試和增強功能四個階段。
>
> **⏱️ 總週期**: 6-9 週（MVP 階段 3-4 週，完善與測試 2-3 週，多硬件測試 1-2 週）

### 10.1 Phase 1: MVP (3-4 週)

**第 1 週：核心架構**
- [ ] 顯示器枚舉（EnumDisplayMonitors）
- [ ] MonitorInfo 結構設計
- [ ] MultiMonitorController 實現
- [ ] IBrightnessProvider 接口定義
- [ ] WmiProvider 實現
- [ ] GammaProvider 實現
- [ ] 崩潰恢復機制（CrashRecovery）

**第 2 週：管理器與過渡**
- [ ] BrightnessManager 協調邏輯
- [ ] 並發控制（SemaphoreSlim）
- [ ] SmoothTransition 算法（動態步長）
- [ ] 防抖邏輯
- [ ] 事件處理機制（DisplaySettingsChanged, SessionSwitch, PowerModeChanged）
- [ ] Explorer.exe 重啟監聽
- [ ] Gamma Watchdog（智能動態間隔）
- [ ] GPU 切換檢測（輪詢 + 事件）

**第 3 週：UI 與交互**
- [ ] 系統托盤圖示
- [ ] 滑桿彈出視窗
- [ ] 右鍵菜單
- [ ] 全局熱鍵註冊
- [ ] 配置文件讀寫
- [ ] 開機啟動選項
- [ ] 托盤圖標狀態提示（顯示當前 Provider）

**第 4 週：CLI 與打包**
- [ ] CLI 參數解析
- [ ] Native AOT 編譯測試
- [ ] 基本文檔
- [ ] 單元測試（SmoothTransition, MultiMonitor）

**交付物：**
- 可用嘅便攜執行檔（3-5MB）
- 支援 WMI + Gamma + 多顯示器
- 托盤 + 熱鍵 + CLI
- 動態平滑過渡（根據 Provider 調整）
- 崩潰恢復機制

### 10.2 Phase 2: 完善 (2-3 週)

**第 5-6 週：DDC/CI 與 Night Light**
- [ ] DDC/CI 支援（DdcProvider）
- [ ] DDC 重試邏輯（部分顯示器不穩定）
- [ ] Night Light 檢測與智能切換
- [ ] Night Light Gamma 疊加方案（備選）
- [ ] 更好嘅錯誤提示（托盤氣泡通知）
- [ ] 設定視窗（高級選項）
- [ ] 完善日誌

**第 7 週：極端場景測試**
- [ ] **極端場景測試**（所有場景逐一驗證）
  - [ ] 切換顯卡測試（NVIDIA/AMD 雙顯卡筆記本）
  - [ ] 全屏軟件測試（遊戲、視頻播放器）
  - [ ] 鎖定解鎖測試
  - [ ] 重啟 Explorer 測試
  - [ ] Night Light 測試（開關、與 Gamma 共存）
  - [ ] 設置頁面測試
  - [ ] 拔插顯示器測試
  - [ ] 修改解析度測試
  - [ ] 快速拖動滑塊測試
- [ ] **性能測試**
  - [ ] 待機 CPU/記憶體測試（5 分鐘，實測是否達標）
  - [ ] 調節時 CPU/記憶體測試
  - [ ] 啟動時間測試
  - [ ] 長時間穩定性測試（24 小時，檢查記憶體洩漏）
- [ ] 修 bug（根據測試結果）

### 10.3 Phase 3: 多硬件測試與修復 (1-2 週)

**第 8-9 週：多硬件兼容性測試**
- [ ] **不同硬件組合測試**
  - [ ] Intel UHD + 內置屏
  - [ ] AMD Radeon + 內置屏
  - [ ] NVIDIA Optimus（雙顯卡切換）
  - [ ] 純外置顯卡（無內置屏）
- [ ] **不同顯示器品牌測試**
  - [ ] Dell（DDC/CI 支援良好）
  - [ ] LG（部分型號 DDC 不穩定）
  - [ ] Samsung（部分型號不支援 DDC）
  - [ ] 便攜屏（USB 供電）
- [ ] **不同 Windows 版本測試**
  - [ ] Win10 21H2, 22H2
  - [ ] Win11 22H2, 23H2
- [ ] **特殊模式測試**
  - [ ] HDR 開啟/關閉
  - [ ] 遠程桌面（RDP）
  - [ ] 虛擬機（Hyper-V）
- [ ] 針對性修復高頻問題
- [ ] 建立社群 Beta 測試計劃

### 10.4 Phase 4: 增強功能（按需，可選）

**只喺用戶要求先加：**
- 逐顯示器獨立控制（非同步模式）
- 配置文件切換（多場景）
- 自動亮度（環境光傳感器）
- 按應用調整亮度
- 性能模式選項（省電/平衡/性能）

---

## 十一、測試策略

### 11.1 單元測試

```csharp
[Test]
public async Task SmoothTransition_ShouldCallCorrectSteps()
{
    var transition = new SmoothTransition();
    var steps = new List<int>();

    await transition.AnimateTo(50, async (step) => {
        steps.Add(step);
        return true;
    });

    Assert.That(steps.First(), Is.EqualTo(0));
    Assert.That(steps.Last(), Is.EqualTo(50));
    Assert.That(steps, Is.Ordered);
}

[Test]
public async Task BrightnessManager_ShouldFallbackOnProviderFailure()
{
    var mockWmi = new Mock<IBrightnessProvider>();
    mockWmi.Setup(p => p.SetBrightness(It.IsAny<int>())).ReturnsAsync(false);

    var mockGamma = new Mock<IBrightnessProvider>();
    mockGamma.Setup(p => p.SetBrightness(It.IsAny<int>())).ReturnsAsync(true);

    var manager = new BrightnessManager(new[] { mockWmi.Object, mockGamma.Object });
    await manager.SetBrightness(50);

    mockGamma.Verify(p => p.SetBrightness(50), Times.Once);
}
```

### 11.2 設備測試矩陣

| 設備類型 | WMI | DDC | Gamma |
|---------|-----|-----|-------|
| 筆記本內置屏 | ✓ | ✗ | ✓ |
| 外置顯示器 | ✗ | ✓ | ✓ |
| 多顯示器 | 部分 | ✓ | ✓ |

### 11.3 極端場景測試（防閃爍驗證）

**測試目標：確保所有極端情況下無亮度暴閃**

| 場景 | 測試步驟 | 預期結果 |
|------|---------|---------|
| 切換顯卡 | 1. 筆記本切換到獨顯<br>2. 切換回集顯 | 亮度平滑恢復，無瞬間跳變 |
| 打開全屏遊戲 | 1. 打開全屏遊戲<br>2. Alt+Tab 切出<br>3. 關閉遊戲 | Gamma 被重置後 5 秒內自動恢復 |
| 重啟 Explorer | 1. 任務管理器重啟 explorer.exe<br>2. 等待系統托盤恢復 | 托盤圖標重新出現，亮度平滑恢復 |
| 夜間模式切換 | 1. 開啟 Night Light<br>2. 關閉 Night Light | 亮度控制正常，無衝突 |
| 進入設置頁面 | 1. 打開 設定 > 顯示<br>2. 調節系統亮度滑塊<br>3. 關閉設定 | 我哋嘅設定唔被覆蓋 |
| 鎖定解鎖 | 1. Win+L 鎖定<br>2. 解鎖登入 | 解鎖後 300ms 內平滑恢復 |
| 拔插顯示器 | 1. 拔除外置顯示器<br>2. 重新插入 | 檢測到變更，500ms 後恢復 |
| 快速拖動滑塊 | 1. 快速來回拖動滑塊 10 次 | 防抖生效，只應用最終值 |
| 低權限用戶 | 1. 標準用戶運行（非管理員） | 降級到 Gamma，正常工作 |
| 修改解析度 | 1. 更改顯示器解析度<br>2. 應用設定 | 亮度平滑恢復 |

### 11.4 性能測試

| 測試項目 | 目標 | 驗證方法 |
|---------|------|---------|
| 待機 CPU | < 0.1% | Task Manager 觀察 5 分鐘 |
| 待機記憶體 | < 10MB | Task Manager |
| 調節時 CPU | < 5% | 拖動滑塊時觀察 |
| 啟動時間 | < 1 秒 | 從雙擊到托盤圖標出現 |
| 響應延遲 | < 100ms | 滑塊變化到亮度變化 |

---

## 十二、打包發佈

### 12.1 Native AOT 編譯

**csproj 配置：**
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net8.0-windows</TargetFramework>
    <PublishAot>true</PublishAot>
    <SelfContained>true</SelfContained>
    <RuntimeIdentifier>win-x64</RuntimeIdentifier>
    <PublishSingleFile>true</PublishSingleFile>
    <PublishTrimmed>true</PublishTrimmed>
  </PropertyGroup>
</Project>
```

**發佈命令：**
```bash
dotnet publish -c Release -r win-x64 --self-contained
```

**輸出：** 單一執行檔 `BrightnessControl.exe` (~3-5MB)

### 12.2 安裝器（可選）

**使用 Inno Setup：**
```pascal
[Setup]
AppName=Brightness Control
AppVersion=1.0
DefaultDirName={pf}\BrightnessControl
OutputBaseFilename=BrightnessControl-Setup

[Files]
Source: "BrightnessControl.exe"; DestDir: "{app}"

[Icons]
Name: "{userstartup}\Brightness Control"; Filename: "{app}\BrightnessControl.exe"
```

**唔用 MSIX**：避免簽名成本同複雜度

---

## 十三、性能目標與資源佔用

> **本章概述**: 定義詳細的性能指標、資源佔用目標和優化策略。
>
> **📊 關鍵指標**:
> - 休眠模式 CPU < 0.1%
> - 正常待機 CPU < 0.5%
> - 記憶體 < 10MB
> - 執行檔 < 5MB

### 13.1 核心性能指標

| 指標 | 目標 | 測量方法 |
|-----|------|---------|
| 響應延遲 | 滑桿拖動到亮度開始變化 < 100ms | Stopwatch 計時 |
| 過渡順滑度 | 60fps (Gamma) / 10fps (WMI/DDC) | 視覺檢查 |
| 記憶體佔用（待機） | < 10MB | Task Manager |
| 記憶體佔用（調節中） | < 15MB | Task Manager |
| **CPU 佔用（休眠模式）** | **< 0.05%** | **Task Manager（5 分鐘無操作）** |
| **CPU 佔用（正常待機）** | **< 0.15%** | **Task Manager（有 Gamma Watchdog + GPU Monitor）** |
| **CPU 佔用（全屏模式）** | **< 0.2%** | **Task Manager（全屏遊戲運行時）** |
| CPU 佔用（調節中） | < 5% | Task Manager（拖動滑塊時） |
| 執行檔大小 | < 5MB | 檔案屬性 |
| 啟動時間 | < 1 秒 | Stopwatch |

**說明**：
- **休眠模式**：用戶無操作 5 分鐘後，所有監聽頻率降低（Gamma 5秒，GPU 10秒）
- **正常待機**：有 Gamma Watchdog（2秒）+ GPU Monitor（3秒）+ Night Light Monitor（5秒）
- **全屏模式**：Gamma Watchdog 加速到 1 秒間隔

### 13.2 後台佔用極低策略

**設計原則：事件驅動為主，最小化輪詢**

#### 待機狀態（唔調節亮度時）

```csharp
public class LowResourceMode
{
    // 待機狀態下嘅資源佔用
    // - 記憶體：< 10MB
    // - CPU：< 0.1%（幾乎為零）
    // - 無定時器運行（除非使用 Gamma）

    public async Task EnterIdleMode()
    {
        // 1. 停止所有非必要定時器
        _debounceTimer?.Dispose();

        // 2. 只保留必要嘅事件監聽
        // - SystemEvents.DisplaySettingsChanged
        // - SystemEvents.SessionSwitch
        // - SystemEvents.PowerModeChanged
        // - HotKey 監聽（Win32 消息循環，無開銷）

        // 3. Gamma Watchdog 僅在需要時啟動
        if (_activeProvider is GammaProvider && _gammaWatchdogEnabled)
        {
            StartGammaWatchdog(); // 5秒檢查一次
        }
        else
        {
            StopGammaWatchdog();
        }
    }
}
```

#### Gamma Watchdog 優化（智能動態間隔）

```csharp
private Timer _gammaWatchdog;
private bool _isAdjusting = false;

public void StartGammaWatchdog()
{
    // 只在使用 Gamma 時啟動
    if (_activeProvider is not GammaProvider)
        return;

    _gammaWatchdog = new Timer(async _ =>
    {
        // 如果正在調節，跳過檢查
        if (_isAdjusting) return;

        // 檢測全屏應用（詳細實現見場景 2）
        bool isFullscreen = IsFullscreenApp();

        // 檢查用戶活躍狀態
        var idleMinutes = (DateTime.Now - _lastUserActivity).TotalMinutes;

        // 動態調整間隔
        int nextInterval;
        if (idleMinutes > 5)
            nextInterval = 5000; // 休眠模式：5 秒
        else if (isFullscreen)
            nextInterval = 1000; // 全屏模式：1 秒
        else
            nextInterval = 2000; // 正常模式：2 秒

        // 快速檢查當前亮度
        var current = await _gammaProvider.GetBrightness();

        // 容差 ±2，避免頻繁重置
        if (current.HasValue && Math.Abs(current.Value - _targetBrightness) > 2)
        {
            _logger.Info($"Gamma 被重置（{current} → {_targetBrightness}），靜默恢復");
            await _gammaProvider.SetBrightness(_targetBrightness);
        }

        // 動態調整下次執行時間
        _gammaWatchdog.Change(nextInterval, Timeout.Infinite);
    }, null, 1000, Timeout.Infinite); // 初始 1 秒後執行

    // CPU 佔用：
    // - 休眠模式（5 分鐘無操作）：每 5 秒，< 0.02% CPU
    // - 正常模式：每 2 秒，< 0.05% CPU
    // - 全屏模式：每 1 秒，< 0.1% CPU
}

public void StopGammaWatchdog()
{
    _gammaWatchdog?.Dispose();
    _gammaWatchdog = null;
}
```

#### 事件驅動架構（避免輪詢）

```csharp
public class EventDrivenArchitecture
{
    // ✅ 正確：事件驅動（無 CPU 開銷）
    public void Initialize()
    {
        // Win32 事件監聽（內核級別，無輪詢）
        SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
        SystemEvents.SessionSwitch += OnSessionSwitch;
        SystemEvents.PowerModeChanged += OnPowerModeChanged;

        // 全局熱鍵（Win32 消息循環，無輪詢）
        RegisterHotKey(_handle, 1, MOD_CONTROL | MOD_ALT, VK_UP);
    }

    // ❌ 錯誤：輪詢檢測（高 CPU 開銷）
    public void BadExample()
    {
        var timer = new Timer(_ =>
        {
            // 每秒檢查顯示器變更 → 浪費 CPU
            if (HasDisplayChanged())
                OnDisplayChanged();
        }, null, 0, 1000);
    }
}
```

### 13.3 記憶體優化

```csharp
public class MemoryOptimization
{
    // 1. 避免保存大型緩存
    private int _targetBrightness; // 4 bytes
    private DateTime _lastApplyTime; // 8 bytes

    // ❌ 唔好咁做
    // private List<int> _brightnessHistory = new(); // 可能增長到幾 MB

    // 2. Timer 按需創建同釋放
    private Timer _debounceTimer;

    public void OnSliderChanged(int value)
    {
        // 創建臨時 Timer
        _debounceTimer?.Dispose();
        _debounceTimer = new Timer(_ =>
        {
            ApplyBrightness(value);
            _debounceTimer?.Dispose(); // 用完即釋放
        }, null, 150, Timeout.Infinite);
    }

    // 3. WMI 查詢即時釋放
    public async Task<bool> SetBrightness(int value)
    {
        using var searcher = new ManagementObjectSearcher(
            "root\\WMI",
            "SELECT * FROM WmiMonitorBrightnessMethods"
        ); // using 確保立即釋放

        foreach (ManagementObject obj in searcher.Get())
        {
            obj.InvokeMethod("WmiSetBrightness", new object[] { 1, value });
            obj.Dispose(); // 手動釋放
            return true;
        }

        return false;
    }
}
```

### 13.4 性能監控

```csharp
public class PerformanceMonitor
{
    private const bool ENABLE_TELEMETRY = true; // 可配置
    private DateTime _lastLogTime = DateTime.MinValue;
    private const int LOG_INTERVAL_SECONDS = 300; // 每 5 分鐘記錄一次

    public void CollectMetrics()
    {
        if (!ENABLE_TELEMETRY)
            return;

        // 避免頻繁記錄
        if ((DateTime.Now - _lastLogTime).TotalSeconds < LOG_INTERVAL_SECONDS)
            return;

        try
        {
            // 使用輕量級方法（避免 PerformanceCounter 的高開銷）
            var process = Process.GetCurrentProcess();

            // CPU 時間（毫秒）
            var cpuTime = process.TotalProcessorTime.TotalMilliseconds;

            // 記憶體佔用（MB）
            var workingSet = process.WorkingSet64 / 1024 / 1024;
            var privateMemory = process.PrivateMemorySize64 / 1024 / 1024;

            // 僅當異常時寫日誌（避免日誌膨脹）
            if (workingSet > 20 || privateMemory > 25)
            {
                _logger.Warn($"記憶體異常: WorkingSet={workingSet}MB, Private={privateMemory}MB");
            }

            // Debug 模式下記錄詳細信息
            #if DEBUG
            _logger.Debug($"性能指標: CPU={cpuTime}ms, RAM={workingSet}MB, Threads={process.Threads.Count}");
            #endif

            _lastLogTime = DateTime.Now;
        }
        catch (Exception ex)
        {
            _logger.Error($"性能監控異常: {ex.Message}");
        }
    }

    // 定期調用（每 5 分鐘）
    public void StartMonitoring()
    {
        var timer = new Timer(_ =>
        {
            CollectMetrics();
        }, null, TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5));
    }
}
```

### 13.5 資源佔用總結

**待機狀態（托盤模式，唔調節亮度）**：
- CPU：< 0.1%（事件監聽，幾乎為零）
- 記憶體：< 10MB（單進程，無緩存）
- 磁碟 I/O：無（唔寫日誌，除非錯誤）
- 網絡：無

**調節狀態（拖動滑塊 / 平滑過渡）**：
- CPU：< 5%（200ms 平滑過渡期間）
- 記憶體：< 15MB（臨時分配過渡步驟）
- 過渡完成後立即返回待機狀態

**Gamma Watchdog 開啟時**：
- CPU：< 0.1%（每 5 秒執行一次，< 10ms）
- 記憶體：< 12MB（額外 2MB 用於 Gamma 表緩存）

---

## 十四、風險與對策

### 14.1 權限問題

**風險**: WMI 可能需要管理員權限
**對策**: 降級到 Gamma，提示用戶以管理員運行

### 14.2 硬件兼容性

**風險**: 部分外置顯示器不支援 DDC/CI
**對策**: 提供手動禁用選項，優先使用 Gamma

### 14.3 性能問題

**風險**: 平滑過渡消耗 CPU
**對策**: 使用硬件定時器，限制更新頻率（60 FPS）

---

## 十五、與原方案對比

| 維度 | 原方案 | 新方案 |
|-----|-------|-------|
| 語言 | Rust | C# .NET 8 |
| 架構 | Agent + IPC | 單進程 |
| 控制邏輯 | 5狀態狀態機 | 優先級降級 |
| 文件數 | 30+ | 10-12 |
| 開發週期 | 3-6 月 | 3 週 |
| 二進制大小 | 5-8MB | 3-5MB |
| 複雜度 | 高 | 中 |

---

## 十六、驗收標準

> **本章概述**: 定義明確的功能、性能和極端場景驗收標準，所有標準必須通過才可發佈。
>
> **✅ 驗收分類**:
> - 功能驗收：基本功能可用性
> - 極端場景驗收：防閃爍保證（主動場景必須無閃爍）
> - 性能驗收：資源佔用達標

### 16.1 功能驗收

**最小可交付產品（MVP）：**

1. ✅ 執行檔能正常枚舉顯示器並報告支援嘅控制方法
2. ✅ 基本亮度設定喺大部分筆記本內置屏成功（WMI 或 Gamma）
3. ✅ 順滑過渡實現（默認 200ms），視覺上冇閃爍
4. ✅ CLI 可以設定同獲取亮度
5. ✅ 系統托盤圖示正常運作，滑桿可用
6. ✅ 全局熱鍵可以調整亮度

### 16.2 極端場景驗收（調整後的防閃爍保證）

**強制要求：以下所有場景必須通過，否則唔可發佈**

**主動調節場景（必須無閃爍）：**

1. ✅ **切換顯卡**：筆記本 iGPU ↔ dGPU 切換後，亮度平滑恢復（< 1 秒）
   - 驗證方法：強制切換顯卡（NVIDIA 控制面板 / AMD 設定），觀察亮度恢復
   - 通過標準：無瞬間跳變，平滑過渡到目標亮度

3. ✅ **鎖定重新登入**：Win+L 鎖定後解鎖，亮度 300ms 內平滑恢復，無瞬間跳變
   - 驗證方法：Win+L 鎖定，等 5 秒後解鎖
   - 通過標準：解鎖後 300ms 內開始恢復，無閃爍

4. ✅ **重啟 Windows 資源管理器**：任務管理器重啟 explorer.exe，托盤圖標同亮度自動恢復
   - 驗證方法：任務管理器 → 重啟 explorer.exe
   - 通過標準：托盤圖標 1 秒內重現，亮度平滑恢復

5. ✅ **進入/退出夜間模式**：Night Light 開關時，亮度控制正常，無衝突無閃爍
   - 驗證方法：設定 → 顯示 → 開關 Night Light
   - 通過標準：**自動切換到 WMI/DDC**（如果可用），或顯示警告但繼續工作

6. ✅ **進入設置｜顯示**：打開 Windows 設定頁面，我哋嘅亮度設定唔被覆蓋
   - 驗證方法：打開設定 → 顯示，拖動系統亮度滑塊
   - 通過標準：關閉設定後，我哋嘅亮度自動恢復

7. ✅ **拔插顯示器**：外置顯示器熱插拔後，500ms 內檢測並平滑恢復
   - 驗證方法：拔除 / 插入外置顯示器
   - 通過標準：500ms 內檢測到變更，平滑恢復

8. ✅ **修改解析度**：顯示器解析度變更後，亮度平滑恢復
   - 驗證方法：設定 → 顯示 → 更改解析度
   - 通過標準：應用後平滑恢復

9. ✅ **快速拖動滑塊**：連續快速拖動滑塊，防抖生效，無卡頓無閃爍
   - 驗證方法：快速來回拖動滑塊 10 次
   - 通過標準：只應用最終值，無中間跳變

**被動恢復場景（允許 1-2 秒延遲）：**

2. ✅ **打開全屏軟件**：全屏遊戲 / 視頻播放器運行時，Gamma 被重置後自動恢復
   - 驗證方法：打開全屏遊戲（如 CS:GO），觀察亮度
   - 通過標準：**1-2 秒內自動恢復**（智能 Watchdog，全屏模式 1 秒間隔）
   - **說明**：這是"快速修復閃爍"（被動恢復機制），而非"完全無閃爍"
   - **技術限制**：Windows 無 Gamma 表變更事件，只能通過輪詢檢測

### 16.3 性能驗收

**強制要求：以下所有指標必須達標**

1. ✅ **後台佔用極低**：
   - **休眠模式 CPU < 0.1%**（5 分鐘無操作，Task Manager 觀察 5 分鐘）
   - **正常待機 CPU < 0.5%**（有 Gamma Watchdog + GPU Monitor，實測調整）
   - **全屏模式 CPU < 1%**（全屏遊戲運行，Gamma Watchdog 1 秒間隔，實測調整）
   - 待機記憶體 < 10MB（Task Manager）
   - 調節時 CPU < 5%（拖動滑塊時）
   - 調節時記憶體 < 15MB
   - **說明**：CPU 目標已根據實際輪詢開銷調整（WMI 查詢耗時較高）

2. ✅ **界面簡潔**：
   - 系統托盤圖標 + 滑塊窗口（無複雜設定界面）
   - 配置選項 ≤ 10 個
   - 右鍵菜單項 ≤ 5 個

3. ✅ **軟件體積小**：
   - 執行檔 < 5MB
   - 便攜版單文件，免安裝

4. ✅ **響應速度快**：
   - 啟動時間 < 1 秒
   - 響應延遲 < 100ms（滑塊到亮度變化）

### 16.4 驗收流程

```bash
# 1. 功能測試
BrightnessControl.exe get          # 驗證 CLI
BrightnessControl.exe set 50       # 驗證設定
BrightnessControl.exe list         # 驗證枚舉

# 2. 極端場景測試（按上述清單逐一驗證）

# 3. 性能測試
# - 打開 Task Manager
# - 觀察待機 5 分鐘：CPU < 0.1%, 記憶體 < 10MB
# - 拖動滑塊：CPU < 5%, 記憶體 < 15MB

# 4. 長時間穩定性測試
# - 運行 24 小時，無崩潰無記憶體洩漏
```

---

## 附錄 A：已知限制與權衡（更新版）

> **本附錄概述**: 誠實說明技術限制、權衡決策和已實現的改進措施。

### A.1 全屏應用閃爍問題

**限制**：Gamma Watchdog 是被動恢復機制，無法完全避免閃爍

**原因**：
- Windows 無提供 Gamma 表變更的事件通知
- 只能通過輪詢檢測（1-2 秒間隔）
- 全屏遊戲重置 Gamma 後，用戶會在 1-2 秒內看到錯誤亮度

**權衡**：
- 更快嘅輪詢（< 1 秒）會導致 CPU 佔用過高（> 1%）
- 當前方案：1 秒間隔，CPU < 1%，恢復時間 1-2 秒

**替代方案**（未採用）：
- Hook SetDeviceGammaRamp（風險高，可能被反作弊檢測）
- 禁用全屏優化（影響遊戲性能）

**產品承諾調整**：
- ❌ 原承諾："絕不允許瞬間跳變"
- ✅ 新承諾："主動調節無閃爍，被動恢復 < 2 秒"

### A.2 Night Light 與 Gamma 衝突

**限制**：Gamma Provider 與 Night Light 可能衝突

**解決方案（已增強）**：
1. **優先方案**：檢測到 Night Light，測試可靠性後切換到 WMI/DDC
2. **降級方案**：切換失敗時，顯示用戶通知建議關閉 Night Light
3. **最後方案**：用戶選擇繼續使用 Gamma（可能有衝突）

**改進措施**：
- 新增 `TestProviderReliability()` 確保切換後穩定
- 提供友好的托盤通知，而非僅記錄日誌

### A.3 多顯示器獨立控制

**限制**：MVP 僅支援同步模式（所有顯示器同亮度）

**原因**：
- 獨立模式需要存儲每個顯示器嘅偏移量
- UI 複雜度增加（需要顯示多個滑塊）
- 增加 1-2 週開發時間

**優化措施**：
- 新增 `Task.WhenAny()` 優化多顯示器並行調節
- 首個顯示器完成即返回，其他後台繼續

**未來改進**：Phase 4 可選功能

### A.4 DDC/CI 硬件兼容性

**限制**：約 30% 顯示器 DDC/CI 不穩定或不支援

**應對（已實現）**：
- **智能重試邏輯**：單次失敗重試 3 次（200ms 延遲）
- **自動降級**：連續失敗 5 次自動禁用 DDC
- **用戶通知**：顯示托盤通知告知已切換到 Gamma
- **手動重置**：提供 `ResetFailureCount()` 讓用戶重試

### A.5 性能目標調整

**原目標**：正常待機 CPU < 0.15%

**調整後**：正常待機 CPU < 0.5%

**原因**：
- WMI GPU 查詢實際耗時 50-100ms（理論 10ms）
- 多個輪詢疊加後總 CPU 約 0.3-0.5%
- 仍屬極低佔用範圍

**優化措施**：
- 休眠模式（5 分鐘無操作）降至 < 0.1%
- 性能監控常駐化（每 5 分鐘檢查一次）

### A.6 崩潰恢復覆蓋面

**限制**：原方案僅恢復 Gamma 表

**改進（已實現）**：
- 新增硬件亮度狀態保存（WMI/DDC）
- 持久化到注冊表
- 程序重啟後自動恢復
- 新增 `SessionEnding` 事件處理（關機/登出）

### A.7 並發控制的性能影響

**問題**：原方案鎖內等待 150ms 導致卡頓

**解決（已優化）**：
- 使用 `CancellationToken` 替代鎖內防抖
- 立即更新目標值，鎖外等待
- 快速拖動滑塊無卡頓感

---

## 附錄 B：參考資料

- [WMI Brightness Control](https://learn.microsoft.com/en-us/windows/win32/wmicoreprov/wmimonitorbrightness)
- [DDC/CI Specification](https://milek7.pl/ddcbacklight/ddcci.pdf)
- [SetDeviceGammaRamp API](https://learn.microsoft.com/en-us/windows/win32/api/wingdi/nf-wingdi-setdevicegammaramp)
- [.NET 8 Native AOT](https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot)
- [EnumDisplayMonitors API](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-enumdisplaymonitors)

---

## 附錄 C：修訂總結

> **本附錄概述**: 記錄所有根據深度分析進行的修訂、影響評估和風險降低情況。
>
> **📌 修訂版本**: 從 v1.0 → v2.0
> **📅 修訂日期**: 2025-10-21
> **🔧 修改內容**: 7 項 P0/P1 級別問題修正，約 +300 行代碼

### C.1 根據深度分析修正的問題

#### **P0 級別（已解決）**

1. **✅ 防閃爍承諾過於絕對**
   - **原承諾**："絕不允許瞬間跳變"
   - **新承諾**："主動調節無閃爍，被動恢復 < 2 秒"
   - **修改位置**：[1.1 核心目標](#L9-L12)

2. **✅ DDC 重試邏輯缺失**
   - 新增詳細的重試機制（3 次重試，200ms 延遲）
   - 新增自動降級（連續失敗 5 次禁用）
   - 新增用戶通知和手動重置
   - **修改位置**：[3.4 DDC/CI 提供者](#L293-L417)

3. **✅ Night Light 處理不健壯**
   - 新增 `TestProviderReliability()` 確保切換穩定
   - 新增友好的托盤通知
   - 新增降級方案處理
   - **修改位置**：[5.4 Night Light 處理](#L1086-L1194)

#### **P1 級別（已優化）**

4. **✅ 並發控制鎖內等待**
   - 使用 `CancellationToken` 替代鎖內防抖
   - 避免鎖內 `Task.Delay(150)` 阻塞
   - **修改位置**：[4.1 核心協調邏輯](#L570-L652)

5. **✅ 多顯示器並行延遲**
   - 使用 `Task.WhenAny()` 優化用戶體驗
   - 首個顯示器完成即返回
   - **修改位置**：[3.1 多顯示器控制](#L203-L229)

6. **✅ 崩潰恢復覆蓋面不足**
   - 新增硬件亮度狀態保存
   - 新增注冊表持久化
   - 新增 `SessionEnding` 事件
   - **修改位置**：[4.1.1 崩潰恢復](#L689-L888)

7. **✅ 性能監控僅 DEBUG 模式**
   - 常駐化性能監控（每 5 分鐘）
   - 使用輕量級 `Process` API
   - 異常時才寫日誌
   - **修改位置**：[13.4 性能監控](#L2070-L2124)

### C.2 性能目標調整

| 指標 | 原目標 | 調整後 | 原因 |
|-----|-------|-------|------|
| 正常待機 CPU | < 0.15% | < 0.5% | WMI 查詢實際耗時高 |
| 全屏模式 CPU | < 0.2% | < 1% | 1 秒輪詢實際開銷 |
| 開發週期 | 3 週 | 6-9 週 | 多顯示器、測試時間 |

### C.3 已知權衡

| 問題 | 理想方案 | 實際方案 | 權衡原因 |
|-----|---------|---------|---------|
| 全屏閃爍 | 完全無閃爍 | 1-2 秒恢復 | 無事件通知，只能輪詢 |
| Night Light | 完美共存 | 自動切換 Provider | Gamma 衝突無解 |
| CPU 佔用 | < 0.1% | < 0.5% | 輪詢必要開銷 |
| 獨立控制 | MVP 包含 | Phase 4 | 複雜度與時間 |

### C.4 修訂影響評估

**新增代碼量**：約 +300 行（主要在錯誤處理和重試邏輯）

**新增開發時間**：+3-5 天（在原 6-9 週內可吸收）

**風險降低**：
- DDC 硬件兼容性問題：風險從 **高** 降至 **中**
- Night Light 衝突：風險從 **中** 降至 **低**
- 並發卡頓：風險從 **中** 降至 **極低**

**用戶體驗改善**：
- 多顯示器調節響應速度：從最慢設備延遲降至最快設備延遲
- 快速拖動滑塊：從偶爾卡頓改為絲滑流暢
- DDC 失敗處理：從靜默失敗改為友好通知

---

## 📝 結語

本藍圖經過深度分析和系統性修訂，已充分考慮技術限制、硬件兼容性和用戶體驗。所有關鍵問題（防閃爍承諾、DDC 重試、並發控制、Night Light 處理等）均已解決或優化。

**建議開發團隊**：
1. 嚴格按照 [十、開發計劃](#十開發計劃) 分階段推進
2. Phase 1 結束後進行中期評審，調整 Phase 2/3 計劃
3. 極端場景測試不可省略，關係到產品承諾的兌現
4. 多硬件測試預留充足緩衝時間（1-2 週可能不足）

**關鍵成功因素**：
- ✅ 誠實的產品承諾（主動無閃爍，被動快速恢復）
- ✅ 健壯的錯誤處理（重試、降級、通知）
- ✅ 充分的測試覆蓋（極端場景逐一驗證）
- ✅ 持續的性能監控（Release 版本也可診斷）

祝開發順利！🎉
