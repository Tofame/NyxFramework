# AGENTS.md — NyxGUIRender

This project provides the OpenGL painting implementation for the `NyxGUI` framework.

## Architecture & Responsibilities

- **INyxGuiPainter**: Implements the widget rendering contract via OpenGL commands, including anti-aliased rounded rects, vertical gradients, soft drop shadows, and checkmarks.
- **Batched Quads**: `GuiSpriteBatch` batches up to 16 distinct textures per draw call with packed RGBA8 vertices (24 bytes) and per-flush VBO orphaning. `GuiShader` auto-adapts `#version 330 core` to `#version 300 es` on OpenGL ES (Android/iOS).
- **Procedural Shape Cache**: `GuiShapeCache` rasterizes and caches small anti-aliased white Skia 9-slice masks (rounded fills, borders, shadows, checkmarks) batched through `NineSlice.DrawStretched`.
- **TTF Rendering**: Renders TrueType font glyphs dynamically via `SkiaSharp` into a shared atlas with span-based measurement caching.
- **9-Slice Styling**: Draws stretchable or tiled UI panels using 9-slice borders.

## Development Guidelines

- **AllowUnsafeBlocks**: Enabled for high-performance direct memory vertex buffer writing.
- **Decoupling**: Keep UI rendering pipeline separate from game-world entity shaders to prevent state leakage.
