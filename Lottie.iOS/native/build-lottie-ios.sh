#!/usr/bin/env bash
# Builds Lottie.xcframework (lottie-ios 2.5.3, the last Objective-C release) as static libraries:
#   ios-arm64                   devices
#   ios-arm64_x86_64-simulator  simulators on Apple silicon and Intel Macs
# No bitcode (Apple removed it in Xcode 14). Run on macOS with Xcode:
#   Lottie.iOS/native/build-lottie-ios.sh <output-dir>
set -euo pipefail

TAG="2.5.3"
MIN_IOS="15.0"
OUT="$(cd "${1:-.}" && pwd)"
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT

git clone --quiet --depth 1 --branch "$TAG" https://github.com/airbnb/lottie-ios.git "$WORK/src"
echo "lottie-ios $TAG at $(git -C "$WORK/src" rev-parse HEAD)"

CLASSES="$WORK/src/lottie-ios/Classes"
# Same file set as the 2.5.3 podspec for iOS: everything under Classes except the macOS shims.
SOURCES=()
while IFS= read -r f; do SOURCES+=("$f"); done < <(find "$CLASSES" -name '*.m' -not -path '*/MacCompatibility/*' | sort)
# Headers: every folder under lottie-ios, MacCompatibility included (LOTPlatformCompat.h lives there
# and maps the UIKit types on iOS).
INCLUDES=()
while IFS= read -r d; do INCLUDES+=("-I$d"); done < <(find "$WORK/src/lottie-ios" -type d | sort)
echo "${#SOURCES[@]} source files; LOTPlatformCompat.h: $(find "$WORK/src" -name LOTPlatformCompat.h | sed "s|$WORK/src/||")"

build_slice() { # sdk target name
  local sdk="$1" target="$2" name="$3"
  local sysroot objdir
  sysroot="$(xcrun --sdk "$sdk" --show-sdk-path)"
  objdir="$WORK/obj/$name"
  mkdir -p "$objdir"
  for src in "${SOURCES[@]}"; do
    xcrun --sdk "$sdk" clang -c "$src" -o "$objdir/$(basename "${src%.m}").o" \
      -target "$target" -isysroot "$sysroot" \
      -fobjc-arc -fmodules -O2 -DNDEBUG \
      -Wno-everything \
      "${INCLUDES[@]}"
  done
  xcrun --sdk "$sdk" libtool -static -no_warning_for_no_symbols -o "$WORK/$name.a" "$objdir"/*.o
}

build_slice iphoneos        "arm64-apple-ios$MIN_IOS"             device
build_slice iphonesimulator "arm64-apple-ios$MIN_IOS-simulator"   sim-arm64
build_slice iphonesimulator "x86_64-apple-ios$MIN_IOS-simulator"  sim-x86_64

mkdir -p "$WORK/lib/device" "$WORK/lib/simulator"
cp "$WORK/device.a" "$WORK/lib/device/libLottie.a"
xcrun lipo -create "$WORK/sim-arm64.a" "$WORK/sim-x86_64.a" -output "$WORK/lib/simulator/libLottie.a"

rm -rf "$OUT/Lottie.xcframework"
xcodebuild -create-xcframework \
  -library "$WORK/lib/device/libLottie.a" \
  -library "$WORK/lib/simulator/libLottie.a" \
  -output "$OUT/Lottie.xcframework"

for lib in "$OUT"/Lottie.xcframework/*/libLottie.a; do
  echo "$lib: $(xcrun lipo -archs "$lib")"
  if otool -l "$lib" | grep -q __LLVM; then echo "error: bitcode found in $lib" >&2; exit 1; fi
done
nm -gU "$OUT/Lottie.xcframework/ios-arm64/libLottie.a" | grep -c 'OBJC_CLASS_\$_LOT' | sed 's/^/LOT classes exported: /'
