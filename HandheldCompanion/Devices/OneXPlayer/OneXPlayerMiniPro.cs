using HandheldCompanion.Managers;
using HandheldCompanion.Inputs;
using WindowsInput.Events;

namespace HandheldCompanion.Devices;

public class OneXPlayerMiniPro : OneXPlayerMini
{
    public OneXPlayerMiniPro()
    {
        // https://www.amd.com/en/products/apu/amd-ryzen-7-6800u
        nTDP = new double[] { 15, 15, 20 };
        cTDP = new double[] { 4, 28 };
        GfxClock = new double[] { 100, 2200 };
        CpuClock = 4700;

        // the base constructor built the default profile from OneXPlayerMini's nTDP
        DevicePowerProfiles[0].TDPOverrideValues = (double[])nTDP.Clone();

        // 6800U presets; fixed GUIDs so each start finds the same profile
        DevicePowerProfiles.Add(new("Handheld battery", "Mini Pro 6800U: 8 W sustained, 10 W boost. Longest battery life for 2D, retro and older 3D games.")
        {
            Default = true,
            DeviceDefault = true,
            OSPowerMode = OSPowerMode.BetterBattery,
            Guid = BetterBatteryGuid,
            TDPOverrideEnabled = true,
            TDPOverrideValues = new[] { 8.0d, 8.0d, 10.0d }
        });

        DevicePowerProfiles.Add(new("Balanced", "Mini Pro 6800U: 15 W sustained, 20 W boost. The 6800U's rated envelope.")
        {
            Default = true,
            DeviceDefault = true,
            OSPowerMode = OSPowerMode.BetterPerformance,
            Guid = BetterPerformanceGuid,
            TDPOverrideEnabled = true,
            TDPOverrideValues = new[] { 15.0d, 15.0d, 20.0d }
        });

        DevicePowerProfiles.Add(new("Plugged in", "Mini Pro 6800U: 28 W sustained and boost, the device maximum. Meant for use on the charger.")
        {
            Default = true,
            DeviceDefault = true,
            OSPowerMode = OSPowerMode.BestPerformance,
            Guid = BestPerformanceGuid,
            TDPOverrideEnabled = true,
            TDPOverrideValues = new[] { 28.0d, 28.0d, 28.0d }
        });

        // IMU matrices loaded from OneXPlayerMiniPro.json (AcceleroMatrix only, GyroMatrix inherited from OneXPlayerMini)

        OEMChords.Clear();

        OEMChords.Add(new KeyboardChord("Orange",
            [KeyCode.LControl, KeyCode.LWin, KeyCode.LMenu],
            [KeyCode.LControl, KeyCode.LWin, KeyCode.LMenu],
            false, ButtonFlags.OEM1
        ));

        OEMChords.Add(new KeyboardChord("Keyboard",
            [KeyCode.RControl, KeyCode.LWin, KeyCode.O],
            [KeyCode.O, KeyCode.LWin, KeyCode.RControl],
            false, ButtonFlags.OEM2
        ));

        OEMChords.Add(new KeyboardChord("Function",
            [KeyCode.LWin, KeyCode.D],
            [KeyCode.LWin, KeyCode.D],
            false, ButtonFlags.OEM3
        ));
    }

    // the internal Xbox 360 pad (045E:028E) re-enumerates on S3 resume
    public override bool ResetControllerOnResume => true;

    public override string GetGlyph(ButtonFlags button)
    {
        switch (button)
        {
            case ButtonFlags.OEM1:
                return "\u2219";
            case ButtonFlags.OEM2:
                return "\u2210";
            case ButtonFlags.OEM3:
                return "\u2218";
        }

        return defaultGlyph;
    }
}