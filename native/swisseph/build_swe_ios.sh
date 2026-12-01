#!/bin/bash
# Builds Swiss Ephemeris as a static library for iOS (device + simulator)
# and packs it into libs/ios/libswe.xcframework.
# Same source list and defines as Android.mk.
set -euo pipefail
cd "$(dirname "$0")"

SRC_FILES=(
    src/swecl.c
    src/swehel.c
    src/swehouse.c
    src/swemmoon.c
    src/swemplan.c
    src/sweph.c
    src/swephlib.c
    src/swedate.c
)

CFLAGS="-O2 -fPIC -DNO_JPL -DDO_OCCULTATION=1 -fvisibility=default -w"
MIN_IOS=15.0
OUT=libs/ios
WORK=obj/ios

rm -rf "$OUT" "$WORK"
mkdir -p "$OUT"

# build <name> <sdk> <arch> <target triple>
build() {
    local name=$1 sdk=$2 arch=$3 target=$4
    local dir="$WORK/$name"
    mkdir -p "$dir"
    local sysroot cc
    sysroot=$(xcrun --sdk "$sdk" --show-sdk-path)
    cc=$(xcrun --sdk "$sdk" --find clang)
    echo "== $name ($target)"
    for f in "${SRC_FILES[@]}"; do
        "$cc" -c "$f" -o "$dir/$(basename "${f%.c}").o" \
            -arch "$arch" -target "$target" -isysroot "$sysroot" $CFLAGS
    done
    xcrun ar rcs "$dir/libswe.a" "$dir"/*.o
}

build device       iphoneos        arm64  "arm64-apple-ios$MIN_IOS"
build sim-arm64    iphonesimulator arm64  "arm64-apple-ios$MIN_IOS-simulator"
build sim-x86_64   iphonesimulator x86_64 "x86_64-apple-ios$MIN_IOS-simulator"

mkdir -p "$WORK/sim"
xcrun lipo -create "$WORK/sim-arm64/libswe.a" "$WORK/sim-x86_64/libswe.a" -output "$WORK/sim/libswe.a"

xcrun xcodebuild -create-xcframework \
    -library "$WORK/device/libswe.a" \
    -library "$WORK/sim/libswe.a" \
    -output "$OUT/libswe.xcframework"

echo "Build OK: $OUT/libswe.xcframework"
