# MVP 3: first beta

Living list of what goes into the first version that other people can install.

## Confirmed

### Keyboard shortcuts
- [x] Play and stop a sound with a shortcut, without leaving the game
- [x] Assign, change and remove the shortcut from each sound's menu
- [x] Five suggestions, `Alt+1` to `Alt+5`, or any other combination
- [x] Warn if the shortcut is already in use, in the app or in another program
- [x] Reject those that would get in the way of typing or using Windows. This is why `Ctrl+Alt` is not suggested:
      on the Spanish keyboard it equals `AltGr`, so `Ctrl+Alt+2` would make it impossible to type `@`
- [x] `Alt+0` stops whatever sound is playing
- [x] Try it inside a game

### Theme
- [x] Choose it in Settings: same as Windows, light or dark

### Installer (last)
- [x] Install without administrator rights and without installing .NET separately
- [x] **Create a default folder**: the library in `Music\Soundboard` and the settings in `%APPDATA%\Soundboard`
- [x] Updating or uninstalling does not delete the library
- [x] Tool: Velopack, through `tools/build-installer.ps1`
- [x] Announce new versions inside the app and update with one click
- [x] Icon: the whole robot from 48 px, only the head below that. Source: [design/logo.png](design/logo.png)

Decisions:
- **Size:** the installer takes 69 MB, .NET included.
- **VB-CABLE:** not included. Its license allows distributing it if its origin is credited and it stays
  donationware, but it is a driver: it needs administrator rights and a restart. The app already detects it and links to the download.
- **Signing:** Microsoft's service for individuals is only available in the US and Canada. SignPath Foundation signs
  open source projects for free, with an OSI-approved license. Unsigned, Windows shows a warning on install.

### Distribution
- [ ] Publish the installer in GitHub Releases
- [ ] Decide whether the repository becomes public: until then nobody else can download it or receive new versions

### Documentation
- [ ] README for people installing it: what it does, requirements, installation, VB-CABLE and screenshots
- [x] Developer documentation: build, test and publish a version
- [x] User guide updated with the shortcuts and the noise suppression in games

## Proposed, undecided
- [ ] Shortcut to mute your voice
- [ ] Error log in a file, and a clear message if the app closes because of a failure
- [x] Version number visible in Settings
- [ ] Notes for each version
- [ ] Repository license and notices of the libraries used
- [ ] Decide what to do about the Windows warning for unsigned programs
- [ ] Keep the app in the system tray when minimized
- [ ] Try the installation on another PC, without .NET or VB-CABLE
- [ ] Finish the pending MVP 2 tests: unplug real headphones and a long Discord session
- [ ] Where to report problems (for example, GitHub Issues)

## Ideas without a version
- "Open audio": also send what another application is playing through the cable. Just curiosity for now.
