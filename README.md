# PhoneBox Now Playing

A custom landscape Now Playing widget for [PhoneBox](https://github.com/ersinkoc/phonebox), with a Windows artwork relay and a small Stremio title-and-cover editor. Use a spare phone as a media dashboard for your PC over PhoneBox's existing connection, including USB.

[Download for Windows](https://github.com/Smorwex/phonebox-now-playing/releases/latest) · [Polska instrukcja](docs/README.pl.md) · [Upstream Stremio discussion](https://github.com/ersinkoc/phonebox/issues/2943)

[![Build and test](https://github.com/Smorwex/phonebox-now-playing/actions/workflows/ci.yml/badge.svg)](https://github.com/Smorwex/phonebox-now-playing/actions/workflows/ci.yml)

![Animated demo showing Spotify, Stremio and Firefox in the Now Playing widget](docs/media/now-playing.gif)

## Screenshots

The previews show the widget with fictional media and original demo artwork.

| Spotify | Stremio |
|---|---|
| ![Music layout with artwork and playback controls](docs/media/now-playing.png) | ![Stremio movie layout with a long title and hour-format times](docs/media/stremio-widget.png) |

| Apple Music | YouTube Music |
|---|---|
| ![Apple Music with a pink-red accent and square cover](docs/media/apple-music.png) | ![YouTube Music with a red accent and track controls](docs/media/youtube-music.png) |

| Firefox | Edge |
|---|---|
| ![Compact Firefox video layout with a wide thumbnail](docs/media/compact-widget.png) | ![Microsoft Edge video with a teal accent and wide thumbnail](docs/media/edge-video.png) |

| VLC | Plex |
|---|---|
| ![VLC film with an orange accent and hours in the playback timer](docs/media/vlc-film.png) | ![Plex video with a gold accent and wide artwork](docs/media/plex-video.png) |

## Features

- Displays the active media application's name, title, artist and album.
- Previous, play/pause and next controls, plus a touch-friendly seek bar when the current player supports seeking. The arrow keys also seek when the bar has keyboard focus.
- Elapsed, remaining and total time. Movies lasting an hour or more use `HH:MM:SS`; shorter items use `M:SS`. Active streams without a known duration show **LIVE**.
- Long video titles wrap to two lines with an ellipsis. Music applications use a compact single-line title. The layout adapts to both large widgets and wider, shorter panels.
- Retrieves artwork from the PhoneBox agent. Browser and streaming-video thumbnails preserve their aspect ratio, music artwork and Stremio covers fill a square. A placeholder appears when no artwork is available.
- Retries late or unavailable artwork and retains the last valid image during a temporary artwork gap for the same app, title and artist. It checks the media identity before displaying artwork, so an old thumbnail does not leak into a different track or player.
- App-name accents use the application's recognizable colors. An unknown app retains its reported name and uses a neutral accent.
- Optional translucent player over PhoneBox's own wallpaper, including animated WebP. The default appearance uses blurred current artwork behind the controls.
- Optional quick horizontal swipe to request a neighboring page, without waiting for finger release. It leaves seek gestures available on the progress bar.
- The Windows helper is local, works in the background, and resumes after temporary PhoneBox/API connection failures.

## Stremio

Windows can report Stremio's playback position while providing little or no useful artwork or title metadata. This project adds a small editor to supply that information manually.

| Windows title and cover editor | Square crop controls |
|---|---|
| ![Stremio editor with a sample film title and preview cover](docs/media/stremio-editor.png) | ![Stremio crop dialog with a movable square frame and zoom slider](docs/media/stremio-crop.png) |

1. Start a film in the **desktop Stremio app**.
2. Tap the purple **STREMIO** label on the phone or open **PhoneBox Now Playing - Stremio** on the Windows desktop.
3. Enter the movie or episode title, paste an image with **Ctrl+V**, or choose an image file.
4. Click the cover or **Crop** to move the square selection. Use the slider or mouse wheel to zoom, and **Center** to reset the frame. Arrow keys move the crop when the canvas has focus.
5. Click **Apply**, then **Save** (or Ctrl+S). The window closes immediately after a successful save and is hidden from the taskbar.

The editor remembers the last title, artwork, enable switch, a compressed uncropped copy of the imported image and the crop position. You can reopen it after the film finishes and change the crop without importing the image again. Uncheck **Use custom details in Stremio** and save to return to its original metadata.

The replacement applies only when Windows reports Stremio as the active media application (for example `stremio-shell-ng`). Spotify, Firefox and other sessions continue to use their own title and cover. If you watch through Stremio Web in a browser, Windows may report the browser instead, and the custom Stremio details will not take over that browser session.

## Application colors

| App | Accent |
|---|---|
| Spotify | Green `#1ED760` |
| Stremio | Purple `#AE85FF` |
| Firefox | Orange `#FF8B21` |
| Chrome / Chromium | Blue `#7AAFFF` |
| Edge | Teal `#39D5C9` |
| Brave | Orange `#FF8159` |
| Opera | Red-pink `#FF5874` |
| Vivaldi | Red `#FF6868` |
| Zen | Light blue `#A7C7F5` |
| Safari | Blue `#62B5FF` |
| YouTube / YouTube Music | Red `#FF5E65` |
| Apple Music | Pink-red `#FF6680` |
| Amazon Music | Cyan `#46D6E8` |
| Deezer | Purple `#AD7BFF` |
| TIDAL | Teal `#57E4E0` |
| SoundCloud | Orange `#FF8A36` |
| Netflix | Red `#FF5964` |
| Prime Video | Blue `#5DBBFF` |
| Disney+ | Cyan `#54D7EF` |
| Max | Lavender `#B0A5FF` |
| Twitch | Purple `#B59AFF` |
| Plex | Gold `#FFC552` |
| Jellyfin | Purple `#A58AFF` |
| VLC | Orange `#FFAB51` |
| Kodi | Cyan `#54C5EC` |

Also included are iTunes, MusicBee, foobar2000, AIMP, Winamp, PotPlayer, Media Player Classic, Windows Media Player and Discord. The full editable palette lives in [widget/now-playing.html](widget/now-playing.html).

PhoneBox uses the application name exposed by Windows. For example, a video opened in Firefox will normally have the Firefox label and its orange accent; an independent YouTube player can receive the red accent.

## Installation

### Requirements

- Windows (the included helper uses Windows Forms and .NET Framework 4.x).
- [PhoneBox Windows agent and phone panel](https://github.com/ersinkoc/phonebox), running and connected. Tested with **0.13.11 on Windows**. Other Windows agent versions are allowed with a compatibility warning as long as the settings API remains compatible.
- The HTML uses CSS compatible with Chromium 80-era WebViews. PhoneBox's own layout and scaling requirements still apply.
- PowerShell and the .NET Framework C# compiler, available on typical Windows 10/11 installations. Node.js is optional for the JavaScript tests.

Download the Windows ZIP from the [release](https://github.com/Smorwex/phonebox-now-playing/releases/latest), extract it, then open PowerShell in that folder and run `.\Install.ps1`. The ZIP includes the prebuilt helper. To build from source instead, clone the repository.

```powershell
git clone https://github.com/Smorwex/phonebox-now-playing.git
Set-Location phonebox-now-playing
.\Install.ps1
```

The installer builds the helper, stores it under `%LOCALAPPDATA%\PhoneBoxNowPlaying`, adds a dedicated **Now Playing** page and five shortcuts to the running agent, opens the local artwork relay, and creates the Stremio editor shortcut on the Windows desktop. It also creates a per-user Startup shortcut to relaunch the relay at sign-in. Existing PhoneBox pages and unrelated shortcuts are preserved.

If PowerShell prevents locally downloaded scripts from running, review the script and unblock the downloaded file with the file's Properties dialog or use your regular script-running workflow.

Optional switches:

```powershell
# Preview what the installer would do without writing changes
.\Install.ps1 -WhatIf

# Use the existing PhoneBox wallpaper with a dark translucent player
.\Install.ps1 -Transparent

# Also use early swipe detection for neighboring pages
.\Install.ps1 -Transparent -FastSwipe

# Use a non-default PhoneBox agent port and skip Windows autostart
.\Install.ps1 -Port 9876 -NoStartup
```

The swipe option uses explicit neighboring page IDs. Re-run the installer if you reorder the pages. Instant adjacent transitions also depend on PhoneBox's animation settings or Android's reduced-motion preference.

You can move or resize the HTML widget onto another PhoneBox page using its editor. If using the optional quick-swipe script on another page, update its previous/next IDs to match that page.

To update, pull the latest code and re-run the installer with your preferred options. Close the Stremio editor before installing an update. If you already use an earlier Stremio-PhoneBox artwork relay, stop that relay before installing this one; use a single artwork relay per agent.

To uninstall, keep the agent running and run `.\Uninstall.ps1`. Use the same `-Port` and `-InstallDir` you used to install, if you changed them. The script removes the add-on's widget, dedicated page if empty, shortcuts and helper. It preserves unrelated PhoneBox settings and your saved Stremio title, cover and crop. Add `-WhatIf` to preview the removal.

If PhoneBox has updated since installation, use the uninstaller from the latest add-on release. Version 1.0.2 permits removal on newer Windows agents and checks that the settings API still supports versioned configuration updates.

## How it works

The HTML widget subscribes to `phonebox.on('state')` for current media and `phonebox.on('push')` for artwork. It interpolates playback position locally between updates. The helper polls `/api/media`, retrieves available artwork from `/api/art?id=...`, compresses it to fit PhoneBox's push payload limit, and publishes it under `pbcover` with a four-minute TTL. The helper refreshes a healthy payload at least once a minute and keeps retrying after connection failures.

Controls are registered as local PhoneBox shortcuts and ultimately call the agent's media endpoints. See [docs/integration.md](docs/integration.md) for the interface, optional layout integration, and manual setup.

Film preferences are stored locally at `%LOCALAPPDATA%\PhoneBox-Stremio\film.json`. The chosen title and compressed cover are delivered through your own PhoneBox agent. A compressed, uncropped copy of the imported image and the crop settings remain in that local file for future editing. No API key, cloud account or third-party metadata scraping service is needed.

Artwork availability and media controls depend on the Windows media session of the active application. Unsupported players or live streams may have no seekable timeline. The editor supplies Stremio's custom title and image, but playback itself remains the responsibility of Stremio and PhoneBox.

## Development

```powershell
.\Build.ps1
.\Build.ps1 -Test
```

This compiles `dist/PhoneBoxNowPlaying.exe` and optionally runs tests for cover recovery, player isolation, long-video timestamps, the editor's save-and-close behavior, image cropping and removal after an agent version change. Tests use synthetic images, test data and a simulated agent.

Source:

- [widget/now-playing.html](widget/now-playing.html) — CSS, HTML, playback controls and app palette.
- [src/Player.cs](src/Player.cs) — local artwork relay and media commands.
- [src/Editor.cs](src/Editor.cs) — Windows editor, persistence, crop dialog and image encoding.
- [widget/fast-swipe.html](widget/fast-swipe.html) — optional quick swipe extension.

## Credits and license

This is an independent community add-on. PhoneBox is developed by [ersinkoc](https://github.com/ersinkoc/phonebox). The original PhoneBox application and its artwork are not redistributed here.

Project code is licensed under [MIT](LICENSE). Application names and logos belong to their respective owners. Use artwork you have permission to display.

[Change history](CHANGELOG.md) · [Contributing](CONTRIBUTING.md) · [Polska instrukcja](docs/README.pl.md)
