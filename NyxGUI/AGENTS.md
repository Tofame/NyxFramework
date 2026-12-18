# AGENTS.md — NyxGUI

This project is a standalone, decoupled widget tree and layout system (decoupled from direct OpenGL rendering).

## Architecture & Responsibilities

- **Widget Tree**: Controls like panels, cards, tabs, buttons, toggle switches, badges, scroll areas, and mini-windows are managed via `NyxElement` trees.
- **Declarative Parser**: Can initialize widget layouts from `.nyxui` definition templates.
- **Layout & Anchoring**: Anchors use absolute screen coordinates, resolved in correct topological order when using sibling constraints.
- **Modern Theme & Primitives**: `NyxGuiTheme` defines dark-slate surface/accent/semantic colors and radius tokens; `INyxGuiPainter` exposes default-implemented `FillRoundedRect`, `DrawRoundedRect`, `FillRectGradient`, `DrawShadow`, and `DrawCheckmark` primitives.
- **Modal Focus Isolation**: Register modal popups via `NyxGuiRootStack.Add(root, isVisible, isModal: true)`. While visible, `HasActiveModal` and `CapturesGlobalShortcuts()` return `true` so host shortcuts, chat toggles, and game movement are blocked.
- **Mobile & Multi-Touch**: `NyxGuiRootStack.ProcessTouch(ReadOnlySpan<NyxTouchPoint>)` routes simultaneous multi-finger input with per-pointer capture (`OnTouchDown`/`Move`/`Up`/`Cancel` on `NyxElement`, bridging to mouse handlers by default). `NyxDisplayMetrics` (with Flutter-style `NyxBreakpoint` Compact/Medium/Expanded) + `NyxSafeAreaContainer` + `NyxMobileHost`/`INyxMobilePlatform` handle DPI scaling, safe-area insets, soft keyboards, and orientation; mobile controls include `NyxVirtualJoystick`, `NyxTouchButton`, `NyxDPad`, `NyxScaffold`, `NyxBottomNavBar`, and `NyxSnackbar`. `NyxClipboard` and `NyxFileDialog` guard Android/iOS and expose host hooks (`CustomSetText`/`CustomGetText`, `CustomShowAsync`).

## Key Conventions & Guidelines

- **No OpenGL dependency**: Widgets paint abstractly through `INyxGuiPainter`.
- **Absolute Coordinates**: Store coordinates in screen-absolute values. Coordinate offsets are computed by moving children when parent bounds shift.
- **Topological Layout Resolution**: Sibling-dependent programmatic widgets require `NyxLayoutResolver.RelayoutContainer` to guarantee correct anchor computation order.
- Refer to [.agent/skills/nyxgui_anchoring.skill](file:///d:/ReposCSharp/NyxFramework/.agent/skills/nyxgui_anchoring.skill) for detailed programmatic layout constraints and pitfalls.
