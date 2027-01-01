# Change history

## 1.0.0 — initial public release

Collected the improvements made during the original custom PhoneBox desk-panel build.

- Created a responsive media tile in place of the basic Now Playing card and added it to the Home and Games layouts.
- Added playback controls, seek-by-drag, elapsed/remaining/total time, and live playback progress.
- Added application-specific labels and accents, originally Spotify green, Firefox orange and Stremio purple. Expanded the palette to popular browsers, music players, streaming services and media players for the public release.
- Built a local Windows artwork relay using PhoneBox's media and artwork APIs.
- Fixed delayed and missing browser thumbnails, including the zero-artwork-ID case, retrying after failures and preventing artwork from being applied to the wrong application or track.
- Added optional transparent styling over PhoneBox wallpaper. The original personalized desk used an animated WebP background.
- Added a standalone Stremio title-and-cover editor with clipboard/file input, persisted values and Stremio-only replacement.
- Changed artwork in the main editor and Stremio widget to square cover cropping. Added a manual crop editor with pan, zoom, center, and persistence of the original image and selected crop for future adjustments.
- Made the Stremio editor open from the application label or a desktop shortcut, removed the pencil indicator, hidden the editor from the taskbar, and made it close after successful saves.
- Added hour-aware movie time formatting and a two-line title with overflow ellipsis.
- Included optional early-swipe navigation and instructions for using the same widget in mixed dashboard layouts.
- Packaged the code with dependency-light Windows build and install scripts, test fixtures, integration documentation and MIT license.
