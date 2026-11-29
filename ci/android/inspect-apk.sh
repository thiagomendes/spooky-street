#!/usr/bin/env bash
# Runs inside the pinned Unity Android editor image (no licence needed) after the build: verifies the APK's
# signature with apksigner and checks what it declares against the family-test contract (docs/android.md).
# Uses the SDK build-tools and JDK that ship inside the image, so the runner needs no Android SDK of its own.
#
# Usage: ci/android/inspect-apk.sh <apk> <expected versionCode> <expected package> <out dir>
set -euo pipefail

if [[ $# -ne 4 ]]; then
  echo "usage: $0 <apk> <versionCode> <package> <out dir>" >&2
  exit 64
fi
apk=$1
expected_code=$2
expected_package=$3
out=$4
min_sdk=29
target_floor=35

player=$(find /opt/unity -maxdepth 6 -type d -name AndroidPlayer -path '*PlaybackEngines*' | head -n 1)
if [[ -z "$player" ]]; then
  echo "::error::AndroidPlayer module not found in this image"
  exit 1
fi
JAVA_HOME="$player/OpenJDK"
export JAVA_HOME
export PATH="$JAVA_HOME/bin:$PATH"
build_tools=$(find "$player/SDK/build-tools" -mindepth 1 -maxdepth 1 -type d | sort -V | tail -n 1)
echo "Android tools from the image: $(basename "$build_tools") build-tools, $("$JAVA_HOME/bin/java" -version 2>&1 | head -n 1)"
echo "SDK platforms in the image: $(find "$player/SDK/platforms" -mindepth 1 -maxdepth 1 -printf '%f ' 2>/dev/null)"

mkdir -p "$out"
"$build_tools/apksigner" verify --verbose --print-certs "$apk" > "$out/apksigner.txt"
cat "$out/apksigner.txt"
grep -q '^Verified using v2 scheme (APK Signature Scheme v2): true' "$out/apksigner.txt" \
  || { echo "::error::APK is not signed with APK Signature Scheme v2"; exit 1; }

"$build_tools/aapt2" dump badging "$apk" > "$out/badging.txt"
grep -E "^(package|sdkVersion|minSdkVersion|targetSdkVersion|native-code|launchable-activity|uses-permission)" "$out/badging.txt" || true

package=$(sed -n "s/^package: name='\([^']*\)'.*/\1/p" "$out/badging.txt")
code=$(sed -n "s/^package: .*versionCode='\([0-9]*\)'.*/\1/p" "$out/badging.txt")
# aapt2 36 prints "minSdkVersion:'29'"; older ones "sdkVersion:'29'". Fall back to the manifest's uses-sdk element.
min=$(sed -n -E "s/^(min)?[sS]dkVersion:'([0-9]+)'/\2/p" "$out/badging.txt" | head -n 1)
if [[ -z "$min" ]]; then
  "$build_tools/aapt2" dump xmltree "$apk" --file AndroidManifest.xml > "$out/manifest-tree.txt"
  min=$(sed -n -E 's/.*android:minSdkVersion\([^)]*\)=([0-9]+).*/\1/p' "$out/manifest-tree.txt" | head -n 1)
fi
target=$(sed -n "s/^targetSdkVersion:'\([0-9]*\)'/\1/p" "$out/badging.txt")
abis=$(sed -n "s/^native-code: //p" "$out/badging.txt")

status=0
fail() { echo "::error title=APK contract::$1"; status=1; }
[[ "$package" == "$expected_package" ]] || fail "package is '$package', expected '$expected_package'"
[[ "$code" == "$expected_code" ]] || fail "versionCode is '$code', expected '$expected_code' (the run number)"
[[ "$min" == "$min_sdk" ]] || fail "minSdkVersion is '$min', expected $min_sdk"
[[ -n "$target" && "$target" -ge "$target_floor" ]] || fail "targetSdkVersion is '$target', expected at least $target_floor"
[[ "$abis" == "'arm64-v8a'" ]] || fail "native code is $abis, expected arm64-v8a only"

{
  echo "package=$package"
  echo "version_code=$code"
  echo "min_sdk=$min"
  echo "target_sdk=$target"
  echo "abis=$abis"
  echo "cert_sha256=$(sed -n 's/^Signer #1 certificate SHA-256 digest: //p' "$out/apksigner.txt")"
} > "$out/apk-facts.txt"
exit "$status"
