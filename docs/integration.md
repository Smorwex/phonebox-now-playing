# Integration with PhoneBox

## Shortcut interface

The widget expects these shortcut IDs. In manual setup, point each shortcut at the compiled `PhoneBoxNowPlaying.exe` and configure the arguments below.

| ID | Arguments | Purpose |
|---|---|---|
| `pbnp-prev` | `prev` | Previous track |
| `pbnp-playpause` | `playpause` | Toggle playback |
| `pbnp-next` | `next` | Next track |
| `pbnp-seek` | `seek {value}` | Seek in milliseconds |
| `pbnp-editor` | none | Open Stremio editor |

The seek shortcut needs a numeric value range from 0 to 86400000 with a step of 1. Add a Custom HTML widget and paste `widget/now-playing.html`; enable the widget's normal sideways-swipe option if desired. Then run the helper with `--watch` to deliver artwork.

| Local API endpoint | Use |
|---|---|
| `GET /api/media` | Active media snapshot |
| `GET /api/art?id=<id>` | Session artwork |
| `POST /api/push/pbcover?ttl=240` | Encoded current cover, app and track identity |
| `POST /api/media/prev` | Previous |
| `POST /api/media/playpause` | Toggle play/pause |
| `POST /api/media/next` | Next |
| `POST /api/media/seek?ms=<position>` | Seek |

The local helper defaults to port 8765. The installer writes an `agent-port.txt` file next to the executable if a different local port is required.

## Layout extensions

The original desk setup used a large Now Playing tile on a home dashboard with clock, weather and public-transport widgets, and a compact copy alongside a game-status tile.

- Set `transparent: true` in the Custom HTML widget options and append the following to the HTML to let the global PhoneBox wallpaper show through:

```html
<style>
body { background: rgba(6,9,15,.31); }
#back, .shade { display: none !important; }
</style>
```

- To request a page turn early, append `widget/fast-swipe.html`, replacing `PREV_ID` and `NEXT_ID` with JSON-quoted IDs of adjacent pages. The script triggers once per horizontal gesture and excludes input controls and the playback slider. Actual transition animations are controlled by PhoneBox.
- The gaming dashboard in the original setup used the separate [phonebox-games-tab](https://github.com/lucasaz/phonebox-games-tab) collector. Its local integration sent a page-change command on the first recognized game, and another on closing the last game, returning to Home. That integration lives in the game collector and PhoneBox configuration; the standalone Now Playing package does not install a game detector.

The widget's core works with any PhoneBox page arrangement. The animated wallpaper, extra dashboard widgets and local game history are not bundled.
