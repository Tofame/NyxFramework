# AGENTS.md — NyxMobile

Android OpenGL ES 3.0 mobile host (`net10.0-android`) for NyxFramework, running the real Sandbox world (`NyxAssets`, `NyxDrawer`, `NyxGameCore`, `NyxGameMap`, `NyxRender`) behind a Flutter-style `NyxGUI` + `NyxGUIRender` touch HUD.

## Build & Run (Android)

1. Ensure the `adb` server is running and the device is authorized:
   ```powershell
   & "C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe" start-server
   & "C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe" devices
   ```
2. Build, install, and launch:
   ```powershell
   dotnet build NyxMobile/NyxMobile.csproj -t:Run
   ```
3. Push Sandbox assets (`assets/`, `sectors/`, `shaders/`) into the app's internal storage (required on Android 14+ to avoid `shell`-owned scoped-storage permission errors):
   ```powershell
   $adb = 'C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe'
   & $adb shell "mkdir -p /data/local/tmp/nyx_data"
   & $adb push Sandbox/resources/assets /data/local/tmp/nyx_data/
   & $adb push Sandbox/resources/sectors /data/local/tmp/nyx_data/
   & $adb push Sandbox/shaders /data/local/tmp/nyx_data/
   & $adb shell "chmod -R a+rX /data/local/tmp/nyx_data && run-as com.nyxframework.mobile cp -r /data/local/tmp/nyx_data/assets /data/local/tmp/nyx_data/sectors /data/local/tmp/nyx_data/shaders files/ && rm -rf /data/local/tmp/nyx_data"
   ```

## Architecture

- **`Platforms/Android/MainActivity.cs`**: `GLSurfaceView` (OpenGL ES 3.0) binding Silk.NET via `eglGetProcAddress`, forwarding multi-touch `MotionEvent` -> `NyxMobileHost.FeedTouch`, `WindowInsets` -> `FeedDisplayMetrics`, soft-keyboard `KeyEvent` -> `FeedSoftKey`, and `ClipboardManager` -> `NyxClipboard`.
- **`NyxMobileApp.cs`**: Platform-agnostic Flutter-style HUD (`NyxSafeAreaContainer` -> `NyxScaffold` with `TransparentBody = true`, `NyxBottomNavBar`, `NyxVirtualJoystick`, `NyxTouchButton`s, chat `NyxTextBox` + Send, `NyxSnackbar`) scaled via `NyxDisplayMetrics.DpToPx`.
- **`NyxMobileWorld.cs`**: Loads `things.json`, `Nyx.assets` (16-page cache), map sectors, and GLSL shaders (auto-adapted to `#version 300 es` by `NyxRender.Shader`) and renders the zoomed pixel-art map, player outfit/mount, and magic effects.
