@echo off
set NDK=E:\NDK\android-ndk-r29
echo Using NDK at: %NDK%
if not exist "%NDK%\build\ndk-build.cmd" (
  echo ERROR: ndk-build.cmd not found at %NDK%\build\ndk-build.cmd
  exit /b 1
)
call "%NDK%\build\ndk-build.cmd" NDK_PROJECT_PATH=. APP_BUILD_SCRIPT=Android.mk APP_PLATFORM=android-24 APP_ABI="arm64-v8a x86_64"
if errorlevel 1 (
  echo Build failed.
  exit /b 1
)
echo Build OK.
