# MVP 2: graphical interface

Living list of what goes into this version. The design is in [design/interface.html](design/interface.html).

Phase 1 (console, mixing into VB-CABLE and clock drift control) is already finished.

## Features

### Favorites and Library
- [x] Choose the folder used as the library
- [x] **Favorites** section at the top, with the starred sounds
- [x] **Library** section with every sound, favorites included
- [x] Add and remove favorites, and remember them on closing
- [x] Update the list when the files in the folder change
- [x] Search by name in both sections (`Ctrl+F`)

### Play
- [x] Play with one click and stop with another, with the Stop button or with `Esc`
- [x] See what is playing, the time and the progress

### Add sounds
- [x] Choose one or more MP3 or WAV files and **copy** them to the library, without moving the originals
- [x] If the name already exists, save the copy as "name (2)" without overwriting
- [x] Report the files that cannot be read

### Delete sounds
- [x] Delete from each sound's menu, with confirmation
- [x] Move the file to the Recycle Bin, so that it can be restored
- [x] If it is playing, stop it first; if it is a favorite, remove it from Favorites

### Trim
- [x] Open it from each sound's menu
- [x] Choose start and end with two handles or by typing the time, with tenths of a second
- [x] Listen to the range only in your headphones
- [x] Save it as WAV in the library, without touching the original or overwriting another sound

### Volumes
- [x] Three volumes: your voice, sounds for others and sounds for you
- [x] Make it clear that the volume for others does not change what you hear
- [x] Mark at 100% and double-click to go back to it
- [x] Mute your voice without losing its volume
- [x] Indicator of the signal sent to the cable

### Settings (settings only)
- [x] Choose microphone, headphones, folder and dropout protection
- [x] Virtual cable under **Advanced settings**, at the end, with an explanation; it is detected automatically, even after a reinstall
- [x] Explain under "Dropout protection" what it does and when to change it
- [x] Remember settings and volumes on closing
- [x] Light or dark theme, following Windows

### Language
- [x] Spanish and English across the interface, including the User guide, notices and errors
- [x] Choose it in Settings: same as Windows, Español or English
- [x] If Windows is in another language, use English
- [x] Change it instantly, without restarting or interrupting the audio
- [x] Show numbers and times according to the language (`12,5 s` or `12.5 s`) and accept both comma and period when typing
- [x] In the guide, use the names Discord shows in each language, checked in Discord

Rules for the code, from the start:
- No visible text written in the windows or the code: all of it in `Strings.resx` (English) and `Strings.es.resx`.
- The engine and the Windows layer return the kind of error, not a sentence; the interface translates it.
- Whole sentences with placeholders (`{0} sounds added`), not joined pieces, with singular and plural kept apart.
- No fixed widths tuned to one language.
- A test checks that both languages have the same texts and the same placeholders.

### User guide
- [x] A window of its own, which can stay open next to Discord
- [x] **Using the app** section
- [x] **Discord** section: required settings, how to check them and what to do if something goes wrong
- [x] **Games** section: choose CABLE Output in the game's voice chat or in Windows

### Failures
- [x] If the headphones are disconnected, warn and keep sending audio to others, and use them again automatically once reconnected
- [x] If the mic or the cable is disconnected, warn and allow choosing another without restarting
- [x] Warn if VB-CABLE is not installed

Disconnection has been tested with simulated devices; unplugging a real one is still pending.

## Engine changes needed
- [x] Play only in the headphones
- [x] Report the playback position and the level going out through the cable
- [x] Change one device without stopping the others
- [x] Extract a range of a sound, with smoothed edges, and save it as WAV
- [x] Limit peaks in the headphones too

## Next version
The installer, the keyboard shortcuts and the rest of the beta are in [mvp3.md](mvp3.md).

## Out of this version
- Global keyboard shortcuts (planned for MVP 3)
- Several sounds at once
- Waveform, zoom and fine adjustment when trimming
- Files longer than 10 minutes
