# VR Table Manager: developer notes

How the desktop app works under the hood. For using it, start with the [README](../README.md) and the guides in [docs](../docs). Building and testing are in [DEVELOPING.md](../DEVELOPING.md).

## How it works

- **Get Tables** – catalog from the Virtual Pinball Spreadsheet (`vpsdb.json`), filtered to VPX table releases and optionally VR-ready tables (`VR` or `Hybrid`).
- **Install** – direct links download straight away. Community sites ask that you download yourself, so the file page opens in your browser and `AssistedDownloader` picks the finished file up from Downloads. ROM downloads use the same flow.
- **Unpack** – each VPX table is put in a separate folder laid out the way VPX 10.9 expects: `pinmame/roms`, `music`, `altsound`, `serum` / `vni`, `pupvideos`, and its backglass beside the `.vpx`. A `vrtm.json` manifest records which VPS entry it came from.
- **ROMs** – the installer reads the table script to find its ROM, falling back to the VPS list. Clone ROMs are installed with their parent set when needed.
- **PuP packs** – VPX's PinUP plugin reads packs from the table's `pupvideos` folder. The app finds the pack folder in the archive, names it after the folder the table script opens, and copies only that folder. Pack installers and `.bat` files are never run.
- **DMD colours and AltSound** – ROM-specific colorizations and sound packs install in the folders VPX's plugins expect. Their catalog ids and versions are recorded in `vrtm.json` for updates.
- **Backglass and rules** – `.directb2s` files are copied beside the table. Rules and instruction cards are opened from The Pinball Primer and the catalog.
- **Plugins** – VR and desktop launches configure VPX's PinMAME, Serum, VNI, AltSound, AlphaDMD, PinUP Player, FlexDMD and B2S plugins through the manager's settings layers.
- **Lobby** – the 3D lobby uses the same VPX table scanner and launch path as the manager, and shares favourites and play history.
- **Play** – VPX runs with `-Ini` and `-Play`; the manager applies the selected VR, desktop or cabinet settings, waits for VPX to close, and returns to the manager or lobby.
- **Setup** – VPX installation, controls and VR graphics are grouped together. Shared headset, lobby, cabinet and app settings are in their respective setup sections.

The manager supports VPX tables only. Legacy non-VPX table manifests are ignored by the scanner; their old settings keys are not used by the current build.
