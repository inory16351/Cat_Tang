#!/bin/bash
# Test build: verify this app, remove only its download quarantine, and open it.
# Does not disable Gatekeeper or change any system-wide security setting.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")" && pwd -P)"
APP="$ROOT/1159.app"
LOG="$HOME/Library/Logs/1159-first-launch.log"
mkdir -p "$(dirname "$LOG")"
exec > >(tee -a "$LOG") 2>&1
fail() {
    echo ""
    echo "Launch preparation failed. Log: $LOG"
    echo "Please send the log to the developer."
    read -r -p "Press Enter to close... " || true
}
trap fail ERR
echo "11:59 / first launch / $(date)"
echo "macOS: $(sw_vers -productVersion) / CPU: $(uname -m)"
if [ ! -d "$APP" ]; then
    echo "1159.app must remain in the same folder as START_HERE.command."
    exit 1
fi
MAJOR="$(sw_vers -productVersion | cut -d. -f1)"
if [ "$MAJOR" -lt 12 ]; then
    echo "This build requires macOS 12 or newer."
    exit 1
fi
EXECUTABLE="$(/usr/libexec/PlistBuddy -c 'Print :CFBundleExecutable' "$APP/Contents/Info.plist")"
echo "Verifying complete app signature..."
/usr/bin/codesign --verify --deep --strict --verbose=2 "$APP"
echo "Signature verified. Preparing this test app only..."
/bin/chmod +x "$APP/Contents/MacOS/$EXECUTABLE"
if /usr/bin/xattr -p com.apple.quarantine "$APP" >/dev/null 2>&1; then
    /usr/bin/xattr -dr com.apple.quarantine "$APP"
fi
echo "Opening 1159.app..."
/usr/bin/open "$APP"
echo "Launch requested. Next time, open 1159.app normally."
echo "Log: $LOG"
