# Installing Blu Ray Maker Pro 9000

Releases are published on the project's
[GitHub Releases page](https://github.com/jayco413/pro9000_blu_ray_maker_pro/releases).

| Download | For | Contents |
|---|---|---|
| `BluRayMakerPro9000-<version>-Setup.msi` | Windows x64 | Desktop app and `bdmaker`, Start menu shortcut, `bdmaker` on `PATH` |
| `bdmaker-<version>-win-x64.zip` | Windows x64 | Desktop app and `bdmaker`, plus `scripts/` |
| `bdmaker-<version>-linux-x64.tar.gz` | Linux x64 | Desktop app and `bdmaker`, plus `scripts/` |

All of them are self-contained: no .NET runtime needs to be installed. Each release also lists `SHA256SUMS`.
In the archives, `bdmaker(.exe)`, `BluRayMakerPro9000(.exe)`, the `appsettings*.json` files and `scripts/` sit at the
top level of the archive.

## Prerequisites

| Tool | Needed for | Notes |
|---|---|---|
| FFmpeg (`ffmpeg`, `ffprobe`) | probing and encoding | On `PATH`, or set `Tools:Ffmpeg` / `Tools:Ffprobe`. |
| tsMuxeR | muxing title clips | On `PATH`, or set `Tools:TsMuxer`. |
| PostgreSQL 13+ | projects (database windows and commands) | Not needed for the disc plan windows or `bdmaker disc`. |
| libbluray tools, `mkudffs`/`xorriso` | validation, UDF images (optional) | Linux, or WSL on Windows. Build the libbluray tools with `scripts/build-libbluray-tools.sh` (in the repository: `scripts/disc/`). |
| VLC | playback checks (optional) | Uses libbluray for menus. |

`bdmaker doctor` reports which of these it finds.

## Windows: the MSI

`BluRayMakerPro9000-<version>-Setup.msi` installs, for every user of the PC:

- the desktop app and the `bdmaker` command line in `C:\Program Files\Blu Ray Maker Pro 9000\`;
- the helper `scripts\` folder next to them;
- a **Blu Ray Maker Pro 9000** shortcut in the Start menu;
- the install folder on the machine `PATH`, so `bdmaker` runs from any new terminal window (terminals that were already
  open keep their old `PATH` until restarted).

Installing needs administrator rights (Windows asks for them). Installing a newer, or a rebuilt same-version, MSI
replaces the existing install; installing an older one is refused.

Double-click the MSI, or from an administrator terminal with a log:

```
msiexec /i BluRayMakerPro9000-<version>-Setup.msi /qn /l*v install.log
msiexec /x BluRayMakerPro9000-<version>-Setup.msi /qn /l*v uninstall.log
```

Uninstall also works from **Settings > Apps > Installed apps**. It removes the program files, the shortcut and the
`PATH` entry. It never touches projects in the database, your workspaces, your configuration folder or stored
credentials.

## Windows and Linux: the archives

Unpack the archive anywhere and put the folder on your `PATH`, for example on Linux:

```sh
mkdir -p ~/.local/opt/bdmaker
tar -xzf bdmaker-<version>-linux-x64.tar.gz -C ~/.local/opt/bdmaker
ln -s ~/.local/opt/bdmaker/bdmaker ~/.local/bin/bdmaker
```

The `scripts/` folder (also installed by the MSI) holds the helpers: `make-udf-iso.ps1` (UDF 2.50 image from a disc
folder, Windows), `build-libbluray-tools.sh` (builds the libbluray developer tools, Linux/WSL), `validate-libbluray.sh`
(runs them over a disc folder or image) and `verify-iso.sh` (compares an image with its disc folder). In the
repository they live in `scripts/disc/`.

## First run

The program reads `appsettings.json` and `appsettings.<Environment>.json` from its install folder (read-only), then
your own overrides. There is deliberately no default environment: `BDMAKER_ENVIRONMENT` (or `DOTNET_ENVIRONMENT`,
which wins when both are set) must name one of `LocalDevelopment`, `Development`, `Test`, `Staging` or `Production`,
or `bdmaker` stops with a message saying so. Set `BDMAKER_ENVIRONMENT` for your account once; it is read only by this
product (the installer does not set it):

```powershell
[Environment]::SetEnvironmentVariable('BDMAKER_ENVIRONMENT', 'Development', 'User')   # Windows
```

```sh
echo 'export BDMAKER_ENVIRONMENT=Development' >> ~/.profile                              # Linux
```

Do **not** set `DOTNET_ENVIRONMENT` for your whole account: every .NET program on the machine reads it, so they would
all start in that environment. Keep it for one process (a script, a test run, a debug profile).

Then configure the database host, credentials, workspaces, read-only media roots and tool paths as described in
[CONFIGURATION.md](CONFIGURATION.md), store the database password in your OS credential store, and run:

```
bdmaker doctor
bdmaker db deploy
```

The desktop app (Blu Ray Maker Pro 9000 in the Start menu, or `BluRayMakerPro9000` on Linux) has the project
explorer, menu designer, disc plan preview with a remote control, plan check, budget and build windows; see
[the editor guide](BluRayMakerPro9000/INDEX.md). `bdmaker` remains the complete interface for scripts and agents
([command reference](BluRayMakerPro9000.Cli/INDEX.md)). Without an environment the app still starts: the disc
plan windows work and the project windows explain what is missing.

### Database password

- **Windows**: Windows Credential Manager, a generic credential whose name is the configured credential target
  (`bdmaker-dev-db` for development, `bdmaker-db` for production by default). Only its password is read. Create it in
  Control Panel > Credential Manager > Windows Credentials > Add a generic credential, or with
  `cmdkey /generic:bdmaker-dev-db /user:bdmaker_dev /pass` (prompts for the password).
- **Linux** (and any non-Windows system): the desktop keyring through libsecret's `secret-tool` (Ubuntu/Debian package
  `libsecret-tools`, with GNOME Keyring or KWallet running). Store it once per credential target; `secret-tool`
  prompts for the password, so it never appears on a command line or in shell history:

  ```
  secret-tool store --label='Blu Ray Maker Pro 9000 bdmaker-dev-db' service bluray-maker-pro-9000 target bdmaker-dev-db
  ```

`bdmaker doctor` shows the right command when the secret is missing.

## Building from source

Needs the .NET 10 SDK. From the repository root:

```
dotnet build BluRayMakerPro9000.slnx -c Release
dotnet publish BluRayMakerPro9000 -c Release -r linux-x64 --self-contained   # desktop app for Linux
dotnet build BluRayMakerPro9000.Installer -c Release                           # Windows MSI (WiX 5, restored by NuGet)
```

The locally built MSI is written to `BluRayMakerPro9000.Installer\bin\Release\`.
