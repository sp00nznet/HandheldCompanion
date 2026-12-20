# sp00nznet fork notes: OneXPlayer Mini Pro (6800U)

Branch `oxp-minipro-addons`. The changes are for the OneXPlayer Mini Pro. HC detects it from the
baseboard: product `ONEXPLAYER Mini Pro`, version `V03`, which selects `OneXPlayerMiniPro`.
Other devices behave exactly as upstream.

## Building

`dotnet build HandheldCompanion/HandheldCompanion.csproj -c Release -p:Platform=x64` with only the .NET 10 SDK.
`Directory.Build.props` pulls the net48 reference assemblies from NuGet for the legacy `hidapi.net`,
`steam-hidapi.net` and `controller-hidapi.net` projects, so the .NET Framework Developer Pack isn't needed.

## Add-ons

### 1. Controller reset on wake
- `IDevice.ResetControllerOnResume` (`HandheldCompanion/Devices/IDevice.cs:743`) defaults to `false`.
  `OneXPlayerMiniPro` turns it on (`Devices/OneXPlayer/OneXPlayerMiniPro.cs:75`), because its internal USB
  Xbox 360 pad (045E:028E) re-enumerates on S3 resume.
- `ControllerManager.Resume(OS: true)` (`Managers/ControllerManager.cs:1093`) calls `ResetTargetAfterResume()` (`:1103`).
- `ResetTargetAfterResume()` does this:
  1. Waits 2 s for USB to settle.
  2. Waits up to 10 s for the target controller to be picked again.
  3. Calls `Hide(true)` (`:1134`): HidHide cloak plus one port cycle.
- Because the port cycle sets the `PowerCyclers` flag, the slot helper doesn't count the cycle as a topology change.
- It runs once per resume: an `Interlocked` flag ignores a second resume signal while a reset is queued or running.
- It is skipped when:
  - the target is virtual or not physical,
  - "cloak on connect" (`HIDcloakonconnect`) is off,
  - or a cycle is already in flight, for example `SetTargetController` already hid it.

### 2. Conflict warnings
- `Watchers/LegacyOxpWatcher.cs` is new. It watches the 2022 OneXPlayer app (`C:\Program Files\oxp\oxp.exe`,
  Electron, 0.3.x).
- It's registered in `Watchers/ISpaceWatcher.cs:90`, after `OneXConsoleWatcher`, so OneXConsole still wins
  when both are installed.
- It plugs into the existing OEM-stack plumbing:
  - the Device page warning notification and the manufacturer-app on/off toggle (`DevicePageViewModel`),
  - the welcome screen's "disable OEM stack" option,
  - the uninstall path, which restores the OEM stack by starting `oxp.exe` again.
- **Disable** kills every `oxp` process. **Limitation:** the app's own autostart entry wasn't visible without admin
  rights, so it isn't disabled. If the app comes back at the next sign-in, the warning shows again.
- Steam's "Xbox Extended Feature Support Driver" already has an error notification upstream:
  `Platforms/Games/Steam.cs:241` `HasXboxDriversInstalled()` (the `steamxbox` upper filter on XnaComposite) and
  `Watchers/SteamWatcher.cs:65`. Unchanged.

### 3. 6800U power presets
Added in `Devices/OneXPlayer/OneXPlayerMiniPro.cs:18-50`, within cTDP 4-28 W:

| Name | Sustained / boost | GUID (shared constant) | OS power mode |
|---|---|---|---|
| Default (upstream) | 15 / 15 / 20 | `00000000-0000-0000-0000-000000000000` | Better performance |
| Handheld battery | 8 / 8 / 10 | `961cc777-2547-4f9d-8174-7d86181b8a7a` (`IDevice.BetterBatteryGuid`) | Better battery |
| Balanced | 15 / 15 / 20 | `3af9b8d9-7c97-431d-ad78-34a8bfea439f` (`IDevice.BetterPerformanceGuid`) | Better performance |
| Plugged in | 28 / 28 / 28 | `ded574b5-45a0-4f42-8737-46345c09c238` (`IDevice.BestPerformanceGuid`) | Best performance |

The default profile used to take `OneXPlayerMini`'s nTDP. It now takes the Mini Pro's own (`:18`).

## Per-game profiles (for PULLDOWN)

- **Folder:** `%LOCALAPPDATA%\HandheldCompanion\profiles\` (`App.SettingsPath` + `profiles`,
  `Managers/ProfileManager.cs:59`). Subfolders are also scanned.
- **File:** `<profile Guid>.json` (`Profile.GetFileName()`), Newtonsoft JSON written with `TypeNameHandling.All`,
  so objects carry `$type`.
- **Hot reload:** a `FileSystemWatcher` on the folder (`ProfileManager.cs:152-154`) loads a new file while HC runs.
- **Matching:** by `Path`, the full path to the game's exe. `Executables` can list more exe names.
- **Required:** a non-empty `Name`, a non-empty `Guid`, a `Path` (or `LaunchString`), and `Version` newer than 0.27.0.13.
  Older or versionless files are rejected as outdated (`ProfileManager.cs:840-862`).
- **Power:** `PowerProfiles` is a map from the power line status to a power-profile GUID. `0` = on battery
  (`PowerLineStatus.Offline`), `1` = plugged in (`Online`). `Guid.Empty` means the default profile.
  There is no TDP number in a game profile: TDP lives in the power profile it points to. Use the GUIDs above.

**Don't hand-write a minimal profile.** `new Profile(path)` also runs `Layout.FillInherit()` and copies the default
layout's title and author. A bare JSON skips that, and the game can end up with an empty button layout. Clone HC's
own Default profile instead:

1. In the profiles folder, open the `.json` with `"Default": true`.
2. Change only these fields: `Name`, `Path`, `Executables`, `Guid` (a new one, and the file name to match),
   `Default` → `false`, `Enabled` → `true`, `FileName` → `"<guid>.json"`, `PowerProfiles."0"` and `PowerProfiles."1"`.
3. Keep `Version`, `$type` and everything else as they are.
4. Write it to a temporary name in the same folder, then rename it to `<guid>.json`.
   That's how HC saves its own files (`ProfileManager.cs:1110-1140`), and it avoids reading half-written files.

The relevant fields, as they appear after cloning (abbreviated):

```json
{
  "$type": "HandheldCompanion.Profile, HandheldCompanion",
  "Name": "ZERO SET",
  "Path": "C:\\Users\\me\\AppData\\Local\\shelf\\games\\zeroset\\20261220-0100-abc1234\\zeroset.exe",
  "Executables": { "$type": "System.Collections.Generic.List`1[[System.String, System.Private.CoreLib]], System.Private.CoreLib", "$values": [ "zeroset.exe" ] },
  "FileName": "5b1f0d2e-8f8e-4d55-9f43-2f0a2b8e6c11.json",
  "Guid": "5b1f0d2e-8f8e-4d55-9f43-2f0a2b8e6c11",
  "Enabled": true,
  "Default": false,
  "Version": "1.5.2.1",
  "PowerProfiles": {
    "$type": "System.Collections.Generic.Dictionary`2[[System.Int32, System.Private.CoreLib],[System.Guid, System.Private.CoreLib]], System.Private.CoreLib",
    "0": "961cc777-2547-4f9d-8174-7d86181b8a7a",
    "1": "ded574b5-45a0-4f42-8737-46345c09c238"
  }
}
```

The exact `$type` strings and the `Version` format above are inferred from the Newtonsoft settings in the code,
not from a file HC wrote. Copy them from the real Default profile rather than from this example.

## Not verified

None of this has run on hardware: HC was built (0 errors) but not started, because starting it installs drivers.
To check on the device:
- **Wake reset:** sleep and resume, then look in HC's log for `Resume: re-hiding`, and watch whether Steam's
  controller list stays steady.
- **Power presets:** the three presets appear on the Performance page.
- **oxp warning:** with `oxp.exe` running, the warning appears, and the Device page toggle stops the app.
