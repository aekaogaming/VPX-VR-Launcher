# Running more than one VPX VR Launcher instance

The launcher supports one window per profile. Each profile has its own `settings.json`, favourites, collections,
play history/statistics, downloads and pending download queue, artwork cache, logs, and VPX preference/plugin folders.

## First installation and existing data

Start the launcher normally for the first installation. This is the `default` profile and deliberately keeps the
existing `%APPDATA%\VrTableManager` data folder and the existing Windows VPX `%APPDATA%\VPinballX` and
`%LOCALAPPDATA%` locations. No migration is needed.

## Second installation

Create a second shortcut to the same launcher executable. In the shortcut's **Target** field, add this after the
closing quote of the executable path:

```text
--profile secondary
```

For example:

```text
"D:\Apps\VPX VR Launcher\VrTableManager.exe" --profile secondary
```

The second profile is created under `%APPDATA%\VrTableManager\Profiles\secondary` the first time it starts.
Open Setup in that instance and select the second VPX installation. Set its Tables folder to the same shared Tables
folder used by the first instance. Its VPX roaming and local application-data folders and backup folder are stored inside that profile. Missing VPX plugin files and plugin enable flags are seeded from the normal Windows VPX profile; other VPX settings and plugin options remain profile-specific.

You can use another profile name in place of `secondary`. Profile names are folder names, not paths. A profile can
only be opened once; a second launch of that same profile focuses its existing window. Different profiles can run
at the same time.

For an explicitly chosen data location, the launcher also accepts:

```text
--data-dir "E:\VPX Launcher Data\Profile 2"
```

## Shared table folder

The table library remains shared by design. Operations that install, import, remove, rename, patch, or update table
content acquire an exclusive cross-process lock on the affected table root. A second launcher waits for the first
operation to finish. The lock is an open file handle, not a marker-file check, so Windows releases it if a launcher
crashes or is forcibly closed.

VPX's global preferences and plugin configuration are isolated per profile. Files that are physically stored in the
shared Tables folder remain shared by design, including table-side `.ini` files and per-table PinMAME/NVRAM data.
Avoid playing the *same table* in both VPX installations at the same time if those table-side files must not be shared.
