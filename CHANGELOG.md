# Change history

## 1.0.2

- Accept newer Windows PhoneBox agents during installation and removal. Versions other than the tested 0.13.11 produce a compatibility warning.
- Validate the current page and shortcut structure and require a configuration version before writing settings.
- Test that an installation can be removed after the agent version changes while preserving unrelated settings.

## 1.0.1

- Keep prior artwork through a temporary missing ID, and discard it when the session reports a different image or album. An unreadable Stremio profile falls back to native artwork.
- Show elapsed time and a live label for streams without a known duration. Disable seeking for those streams and remove the minus sign from a zero countdown.
- Clear an in-progress seek when the player or track changes.
- Confirm the tested Windows PhoneBox version before setup or removal. Detect desktop and Startup shortcut collisions before changing the agent configuration.

## 1.0.0 — initial public release

Packages the original custom dashboard improvements and verifies installation, removal, and the media/artwork/push API with the PhoneBox 0.13.11 Windows agent.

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
- Replaced CSS inset and flex gap with explicit positioning and margins for older WebViews.
- Added Windows install and uninstall scripts, CI, a prebuilt Windows ZIP, preview media, contributor documentation and the MIT license.
