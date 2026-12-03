# Assets

The sample copies `demo.rml` and any `font.ttf` in this folder to its build output. It registers the font as `sans-serif`, the family used by the demo. Without a bundled font, it uses Arial on Windows or looks for DejaVu Sans, Liberation Sans, or Noto Sans in common Linux system directories. To override the choice, place a TrueType font you have permission to use here as `font.ttf`.

Build the RmlUi 6.3 wrapper with the repository's build script for your platform. The sample project copies the library from `Native/build` on build.

The Raylib renderer supports textured geometry and rectangular clipping. The demo uses this subset. CSS transforms, clip masks, and layer effects such as box shadows require additional renderer support.
