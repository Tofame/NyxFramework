# AGENTS.md — NyxRender

This project is the GPU sprite rendering engine based on Silk.NET OpenGL.

## Architecture & Responsibilities

- **SpriteRenderer**: Batches drawing commands and compiles them into a unified rendering pipeline. Manages active OpenGL textures and shaders.
- **LRU Sprite Cache**: Keeps frequently used sprites in VRAM using a least-recently-used paging and caching strategy, avoiding reloading textures every frame.
- **Multi-Atlas Batching**: `SpriteBatch` samples up to 16 bound atlas texture units in a single draw call with packed RGBA8 vertices (24 bytes) and per-flush VBO orphaning. `EffectDrawBatch` pools outfit/effect draw groups across frames.
- **OpenGL ES 3.0 Support**: `Shader` automatically detects OpenGL ES contexts at runtime and rewrites `#version 330 core` shaders to `#version 300 es` with `precision highp float/int` for Android/iOS.

## Key APIs & Models

- `SpriteRenderer.Begin()`: Prepares the state and shaders for drawing.
- `SpriteRenderer.TryDraw(int spriteId, ReadOnlySpan<byte> rgbaPixels, ...)`: Draw/cache sprite pixels.
- `SpriteRenderer.End()`: Flushes batches and renders to the screen.

## Development Guidelines

- **AllowUnsafeBlocks**: Enabled for high-performance direct buffer management.
- **Decoupling**: Keep OpenGL logic separated from game state and UI layouts. Callers supply raw sprite pixels; `NyxRender` only manages GPU resources and coordinates.
