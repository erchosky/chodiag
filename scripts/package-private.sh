#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
PROJECT="$ROOT_DIR/src/ChoskyDiag/ChoskyDiag.csproj"
DIST_DIR="$ROOT_DIR/dist"
PORTABLE_DIR="$DIST_DIR/Chodiag-portable"
ZIP_PATH="$DIST_DIR/Chodiag-portable-win-x64.zip"
PUBLISH_DIR="$ROOT_DIR/src/ChoskyDiag/bin/Release/net10.0-windows/win-x64/publish"
OLD_PRODUCT="Chosko""Scope"
DISK_TOOL_A="smart""ctl"
DISK_TOOL_B="smart""montools"

cleanup() {
  rm -rf "$PORTABLE_DIR"
}

fail() {
  echo "ERROR: $*" >&2
  exit 1
}

trap cleanup EXIT

echo "== Chodiag private package =="
echo "Root: $ROOT_DIR"

mkdir -p "$DIST_DIR"
find "$DIST_DIR" -mindepth 1 -maxdepth 1 -exec rm -rf {} + 2>/dev/null || true

dotnet publish "$PROJECT" \
  -c Release \
  -r win-x64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -p:EnableCompressionInSingleFile=true \
  -p:EnableWindowsTargeting=true

[[ -f "$PUBLISH_DIR/Chodiag.exe" ]] || fail "Chodiag.exe not found in publish output: $PUBLISH_DIR"

mkdir -p "$PORTABLE_DIR/reports" "$PORTABLE_DIR/logs" "$PORTABLE_DIR/assets"
touch "$PORTABLE_DIR/reports/.gitkeep" "$PORTABLE_DIR/logs/.gitkeep"

cp "$PUBLISH_DIR/Chodiag.exe" "$PORTABLE_DIR/Chodiag.exe"
for dll in MonoPosixHelper.dll libMonoPosixHelper.dll; do
  if [[ -f "$PUBLISH_DIR/$dll" ]]; then
    cp "$PUBLISH_DIR/$dll" "$PORTABLE_DIR/$dll"
  fi
done

cp "$ROOT_DIR/README.md" "$PORTABLE_DIR/README.txt"
cp "$ROOT_DIR/CHANGELOG.md" "$PORTABLE_DIR/CHANGELOG.md"
cp "$ROOT_DIR/LICENSE_NOTES.md" "$PORTABLE_DIR/LICENSE_NOTES.md"
cp "$ROOT_DIR/THIRD_PARTY_NOTICES.md" "$PORTABLE_DIR/THIRD_PARTY_NOTICES.md"
cp "$ROOT_DIR/docs/REFACTOR_PLAN.md" "$PORTABLE_DIR/REFACTOR_PLAN.md"

if [[ -f "$ROOT_DIR/assets/README_ASSETS.txt" ]]; then
  cp "$ROOT_DIR/assets/README_ASSETS.txt" "$PORTABLE_DIR/assets/README_ASSETS.txt"
fi
if [[ -f "$ROOT_DIR/assets/soundtrack.mp3" ]]; then
  cp "$ROOT_DIR/assets/soundtrack.mp3" "$PORTABLE_DIR/assets/soundtrack.mp3"
fi
if [[ -f "$ROOT_DIR/assets/soundtrack.wav" ]]; then
  cp "$ROOT_DIR/assets/soundtrack.wav" "$PORTABLE_DIR/assets/soundtrack.wav"
fi

if find "$PORTABLE_DIR" -type f \( \
  -name "*.pdb" -o \
  -iname "*.zip" -o \
  -iname "*${DISK_TOOL_A}*" -o \
  -iname "*${DISK_TOOL_B}*" -o \
  -iname "*.dmp" -o \
  -iname "*.mdmp" -o \
  -iname "*dxdiag*" -o \
  -iname "*msinfo*" -o \
  -iname "*powercfg*" -o \
  -iname "*battery-report*" -o \
  -iname "*.log" -o \
  -iname "${OLD_PRODUCT}*" \
\) | grep -q .; then
  find "$PORTABLE_DIR" -type f \( \
    -name "*.pdb" -o \
    -iname "*.zip" -o \
    -iname "*${DISK_TOOL_A}*" -o \
    -iname "*${DISK_TOOL_B}*" -o \
    -iname "*.dmp" -o \
    -iname "*.mdmp" -o \
    -iname "*dxdiag*" -o \
    -iname "*msinfo*" -o \
    -iname "*powercfg*" -o \
    -iname "*battery-report*" -o \
    -iname "*.log" -o \
    -iname "${OLD_PRODUCT}*" \
  \)
  fail "forbidden file found in portable folder"
fi

if find "$PORTABLE_DIR/reports" "$PORTABLE_DIR/logs" -type f ! -name ".gitkeep" | grep -q .; then
  find "$PORTABLE_DIR/reports" "$PORTABLE_DIR/logs" -type f ! -name ".gitkeep"
  fail "real reports/logs found in portable folder"
fi

MANIFEST_PATH_HITS="$(find "$PORTABLE_DIR" -type f -iname "*manifest*.json" -exec grep -EIHn "([A-Za-z]:\\\\Users\\\\|/Users/|$ROOT_DIR|$PORTABLE_DIR)" {} + 2>/dev/null || true)"
if [[ -n "$MANIFEST_PATH_HITS" ]]; then
  echo "$MANIFEST_PATH_HITS"
  fail "absolute local path found in portable manifest"
fi

(cd "$DIST_DIR" && zip -r -X "$(basename "$ZIP_PATH")" "$(basename "$PORTABLE_DIR")" >/dev/null)

ZIP_LIST="$(unzip -Z1 "$ZIP_PATH")"
echo "$ZIP_LIST"

FORBIDDEN_ZIP_PATTERN="(^|/)(\\.git|bin|obj)(/|$)|\\.pdb$|\\.zip$|${DISK_TOOL_A}|${DISK_TOOL_B}|\\.dmp$|\\.mdmp$|dxdiag|msinfo|powercfg|battery-report|\\.log$|${OLD_PRODUCT}"
if echo "$ZIP_LIST" | grep -Eiq "$FORBIDDEN_ZIP_PATTERN"; then
  echo "$ZIP_LIST" | grep -Ei "$FORBIDDEN_ZIP_PATTERN" || true
  fail "forbidden entry found in ZIP"
fi

if echo "$ZIP_LIST" | grep -E "^Chodiag-portable/(reports|logs)/" | grep -Ev "^Chodiag-portable/(reports|logs)/(\\.gitkeep)?$" | grep -q .; then
  echo "$ZIP_LIST" | grep -E "^Chodiag-portable/(reports|logs)/" | grep -Ev "^Chodiag-portable/(reports|logs)/(\\.gitkeep)?$" || true
  fail "real reports/logs found in ZIP"
fi

echo "ZIP: $ZIP_PATH"
if command -v stat >/dev/null 2>&1; then
  echo "SIZE_BYTES: $(stat -f%z "$ZIP_PATH" 2>/dev/null || stat -c%s "$ZIP_PATH")"
fi
echo "SHA256: $(shasum -a 256 "$ZIP_PATH" | awk '{print $1}')"

cleanup
trap - EXIT
