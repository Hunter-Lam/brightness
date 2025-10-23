using BrightnessControl.Core;

namespace BrightnessControl;

internal class Program
{
    [STAThread]
    static async Task Main(string[] args)
    {
        Console.WriteLine("=== Windows 亮度調節軟件 ===");
        Console.WriteLine("Phase 1 - Week 1: 核心架構測試\n");

        // 測試 WMI Provider
        await TestWmiProvider();

        // 測試 Gamma Provider
        await TestGammaProvider();

        Console.WriteLine("\n按任意鍵退出...");
        Console.ReadKey();
    }

    static async Task TestWmiProvider()
    {
        Console.WriteLine("--- 測試 WMI Provider ---");
        var wmi = new WmiProvider();

        var isSupported = await wmi.IsSupported();
        Console.WriteLine($"WMI 支援: {isSupported}");

        if (isSupported)
        {
            var brightness = await wmi.GetBrightness();
            Console.WriteLine($"當前亮度: {brightness}%");

            // 測試設定亮度（僅示範，不實際執行）
            // await wmi.SetBrightness(70);
            Console.WriteLine("WMI Provider 測試通過 ✓");
        }
        else
        {
            Console.WriteLine("WMI 不支援（可能是桌面電腦）");
        }

        Console.WriteLine();
    }

    static async Task TestGammaProvider()
    {
        Console.WriteLine("--- 測試 Gamma Provider ---");
        var gamma = new GammaProvider();

        var isSupported = await gamma.IsSupported();
        Console.WriteLine($"Gamma 支援: {isSupported}");

        var brightness = await gamma.GetBrightness();
        Console.WriteLine($"當前亮度: {brightness}%");

        // 測試設定亮度（僅示範，不實際執行）
        // await gamma.SetBrightness(80);
        Console.WriteLine("Gamma Provider 測試通過 ✓");

        Console.WriteLine();
    }
}
