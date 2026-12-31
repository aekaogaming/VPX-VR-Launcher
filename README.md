# BGFX Pinball Gizzard -Puke Edition

**Install and play Visual Pinball X tables without juggling downloads, ROMs and add-ons.** Browse the Virtual Pinball Spreadsheet, install tables, keep them updated, and launch them in VR, on your desktop or on a pinball cabinet.

![My Tables: your collection, with updates, add-ons and one-click Play](docs/screenshots/my-tables.jpg)

It works with PC VR headsets that have an OpenXR runtime and the official Visual Pinball X 10.9 VR build. VPX must be version 10.9 or later.

## Features

### Get and manage tables
- **Full catalog.** Browse the [Virtual Pinball Spreadsheet](https://virtualpinballspreadsheet.github.io/), with versions, authors and features. Filter by VR readiness, manufacturer, era, machine type and theme.
- **One-click installation.** For community sites, sign in and accept the site's terms in your browser, then click Download. The manager picks up the file and installs it. Direct links and GitHub downloads run automatically.
- **Install files you already have.** Add a table archive or `.vpx` file from My Tables.
- **ROM management.** The manager reads each table's script, finds the ROM it needs and checks for missing parent ROMs.
- **Search and navigation.** Search names, makers, authors, themes, years and ROMs. Use the A–Z rail to jump through either table list.
- **Favourites, play history and collections.** Organise My Tables with favourites, recent and most-played filters, personal collections and smart collections.

### Table add-ons and fixes
- **PuP packs**, colour DMDs, AltSound and backglasses are matched to the table and installed where VPX expects them.
- **VPU Remixes** let you apply a `.dif` patch to a table you already have, then restore the original when needed.
- **Rules and instruction cards** are available from table details.
- **Custom artwork.** Choose your own picture for a My Tables card. Backglass artwork remains available to Couch Mode.

### Play your way
Choose **VR**, **Desktop** or **Cabinet** at the top of My Tables. The manager remembers your choice and returns to the table list when VPX closes.

- **VR:** play in your headset using VPX's VR build.
- **Desktop:** play in a VPX window on your monitor.
- **Cabinet:** launch VPX in cabinet mode using your existing VPX cabinet configuration.

### Couch Mode
Press **COUCH MODE** on My Tables, or F11, to browse and play with large cards in a full-screen view. Move through All, Favourites, Recently played, Most played and your collections, then press Start or Enter to play. Couch Mode works with a game controller, cabinet buttons, keyboard or mouse.

![Couch mode: a row of tables full screen, with Medieval Madness selected and Play below](docs/screenshots/couch-mode.jpg)

### Controllers and cabinet buttons
Use the flipper, magna-save and Start buttons configured in VPX to move around the manager. Xbox, PlayStation and other game controllers are supported too. See [Cabinet buttons and game controllers](docs/cabinet-buttons.md).

### Setup and maintenance
- Install or update VPX and check for VPX updates in **Setup → Visual Pinball X**.
- Configure controls, headset settings, VR graphics and table fit.
- **FIT VR TO ME** helps set a consistent table size and height.
- VPX settings are layered over your own `VPinballX.ini`; the manager does not replace your original file. See [VPX settings](docs/vpx-settings.md).
- Setup → Maintenance shows launch notes, disk use, cache cleanup and settings backups.
- The manager checks for its own updates at startup. Table and add-on updates are shown in My Tables.

## Screenshots

| | |
|---|---|
| ![Table cards with add-on menus](docs/screenshots/table-cards.jpg) | ![Get Tables: the Virtual Pinball Spreadsheet catalog](docs/screenshots/get-tables.jpg) |
| **My Tables:** installed tables, artwork, add-ons and Play | **Get Tables:** browse and install catalog tables |
| ![A table's versions, authors and features](docs/screenshots/table-versions.jpg) | ![Setup: VPX installation and settings](docs/screenshots/setup.jpg) |
| **Table details:** versions, authors and one-click Install | **Setup:** VPX, controls, headset, fit and graphics |

## Getting started

1. Download the latest Windows x64 ZIP from [Releases](https://github.com/aekaogaming/VPX-VR-Launcher/releases), unzip it and run `BGFXPinballGizzard-PukeEdition.exe`.
2. In **Setup**, install Visual Pinball X and check that your headset's OpenXR runtime is active if you plan to play in VR.
3. In **Get Tables**, choose a table and click **Install**. If its page opens in your browser, sign in if needed, accept the site's terms and click Download.
4. When installation finishes, choose VR, Desktop or Cabinet in **My Tables** and press **Play**.

You need Windows 10 or 11 (64-bit), Visual Pinball X and a web browser. See [Installing tables and add-ons](docs/installing-tables.md) for more detail.

## Guides

- [Installing tables and add-ons](docs/installing-tables.md): tables, ROMs, PuP packs, colour DMDs, AltSound, backglasses and VPU Remixes
- [Online leaderboards (PINemHi)](docs/leaderboards.md): sending scores and viewing leaderboards
- [Custom artwork](docs/custom-artwork.md): choosing pictures for My Tables cards and Couch Mode backglasses
- [VPX settings](docs/vpx-settings.md): VPinballX.ini, VR and desktop settings, FIT VR TO ME and controls
- [Cabinet buttons and game controllers](docs/cabinet-buttons.md): navigating the manager and using Couch Mode

Want to build it yourself or help out? See [DEVELOPING.md](DEVELOPING.md).

## Credits

- Table data from the [Virtual Pinball Spreadsheet](https://virtualpinballspreadsheet.github.io/).
- High scores are read with maps from the [Pinball Memory Maps](https://github.com/tomlogic/pinball-memory-maps) project, available under the [Open Database License (ODbL) v1.0](http://opendatacommons.org/licenses/odbl/1.0/).
- Rules and strategy pages from [The Pinball Primer](https://pinballprimer.github.io/).

## License

VR Table Manager is released under the [MIT License](LICENSE). The libraries, fonts and data it uses have separate licenses; see [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
