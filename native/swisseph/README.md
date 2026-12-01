# Swiss Ephemeris native builds

Source code of [Swiss Ephemeris](https://www.astro.com/swisseph/) **2.10.03** (AGPL, see `src/LICENSE`)
and the scripts used to build the native libraries consumed by PADMA.

Only the files required by the library are included (no test programs, Windows GUI or data files).
All platforms use the same source list and defines: `-O2 -DNO_JPL -DDO_OCCULTATION=1`.

| Platform | Script | Output | Copied to |
|---|---|---|---|
| Android | `build_swe.bat` (NDK r29, `Android.mk` / `Application.mk`) | `libs/<abi>/libswe.so` (arm64-v8a, x86_64) | `PADMA/Platforms/Android/libs/<abi>/` |
| iOS | `build_swe_ios.sh` (Xcode clang, macOS only) | `libs/ios/libswe.xcframework` (device arm64, simulator arm64 + x86_64) | `PADMA/Platforms/iOS/` |

iOS does not allow loading custom dynamic libraries, so the iOS build is a static library
linked into the app; P/Invoke uses `__Internal` (see `PADMA/Core/Native/NativeLibrary.cs`).

Build outputs (`obj/`, `libs/`) are not committed here; the resulting libraries are committed
in `PADMA/Platforms/...` so the app can be built without rebuilding the native code.
