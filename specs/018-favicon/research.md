# Research: App icon

## R1. The design

- **Decision**: a white calendar with a notification dot on a magenta tile (`B`).
- **Rationale**: it shows what the app does. The shapes are aligned to a 4-unit grid in a 64-unit square, so their
  straight edges fall on whole pixels at 16 pixels.
- **Alternatives considered**: the K of the wordmark (says nothing about calendars), four blocks with one out of place
  (looks like an app menu), and a calendar with an i (the i blurs at 16 pixels).
- **Colours**: `--magenta-500` `#e20e80`, white, and `--grey-900` `#1d1d1b`. They are fixed values, because an icon file
  cannot read the app's tokens.

## R2. Which files

- **Decision**: three files in `frontend/static/`:

  | File | For |
  |---|---|
  | `favicon.svg` | browsers, sharp at every size |
  | `favicon.ico` (16, 32 and 48 pixels) | browsers without SVG icons, and pages without an icon link |
  | `apple-touch-icon.png` (180 pixels, no rounding, no transparency) | the Home Screen |

- **Rationale**: the server answers files in `static/` before `hooks.server.ts` runs, so the sign-in gate never sees them.
  The public pages of the API (`/n/…`) are on the same domain, and the proxy sends every other path to the web
  interface. Their browser asks for `/favicon.ico` there, so they need no change (FR-004).
- **Consequence**: the special `404` for `/favicon.ico` in `hooks.server.ts` goes away.
- **Alternatives considered**: a web app manifest with more sizes. Only installing the app needs it, and that is out of
  scope (constitution, principle I).

## R3. How the images are made

`favicon.svg` is the source. The other two are drawn from it once and committed, so the build needs no image tool.
After a change to the SVG: draw it at 16, 32 and 48 pixels and combine those into the ICO file, and draw it at 180
pixels with `rx="0"` on the tile for the Home Screen.
