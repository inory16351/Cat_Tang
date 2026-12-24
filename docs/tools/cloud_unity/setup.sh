#!/bin/bash
# 클라우드 컨테이너에 Unity 에디터 · Unity CLI · MCP 서버를 깐다. 이미 있는 것은 건너뛴다.
#   bash docs/tools/cloud_unity/setup.sh            에디터까지
#   bash docs/tools/cloud_unity/setup.sh --windows  윈도우 빌드 지원도
set -eo pipefail
D="$(cd "$(dirname "$0")" && pwd)"
export DEBIAN_FRONTEND=noninteractive
echo "[1] 시스템 라이브러리"
apt-get update -qq || true
apt-get install -y -qq --no-install-recommends xvfb xz-utils libgtk-3-0t64 libnss3 libasound2t64 libgbm1 libxss1 \
  libglu1-mesa libxtst6 libsecret-1-0 libarchive13t64 libvulkan1 mesa-vulkan-drivers zenity ffmpeg xdotool imagemagick \
  gnome-keyring libsecret-tools dbus-x11 p7zip-full cpio >/dev/null
. "$D/env.sh"
B=https://download.unity3d.com/download_unity/$UNITY_REV
W=$(mktemp -d); trap 'rm -rf "$W"' EXIT
sum(){ curl -fsS "$B/unity-$UNITY_VER-linux.ini" | tr -d '\r' | awk -F= -v s="[$1]" '$0==s{f=1;next} /^\[/{f=0} f&&$1=="md5"{print $2}'; }

echo "[2] 에디터 $UNITY_VER"
if [ ! -x "$UNITY_BIN" ]; then
  U=$B/LinuxEditorInstaller/Unity.tar.xz
  T=$(curl -fsSI "$U" | tr -d '\r' | awk 'tolower($1)=="content-length:"{n=$2} END{print n}'); N=8; C=$(( (T+N-1)/N )); p=()
  for i in $(seq 0 $((N-1))); do s=$((i*C)); e=$((s+C-1)); [ $e -ge $T ] && e=$((T-1))
    curl -fsS --retry 4 -r $s-$e -o "$W/part$i" "$U" & p+=($!); done
  for x in "${p[@]}"; do wait $x; done
  [ "$(cat "$W"/part? | md5sum | cut -d' ' -f1)" = "$(sum Unity)" ] || { echo "받은 파일이 원본과 다름"; exit 1; }
  mkdir -p "$UNITY_DIR"; cat "$W"/part? | tar -xJ --no-same-owner -C "$UNITY_DIR" -f -; rm -f "$W"/part?
fi

echo "[3] Unity CLI (로그인 · 라이선스)"
if ! command -v unity >/dev/null; then
  curl -fsS https://public-cdn.cloud.unity3d.com/hub/prod/cli/install.sh -o "$W/install.sh"; bash "$W/install.sh"
fi
unity editors add "$UNITY_BIN" >/dev/null 2>&1 || true

echo "[4] MCP 서버"
command -v mcp-for-unity >/dev/null || uv tool install -q mcpforunityserver==10.3.0

if [ "$1" = --windows ]; then
  echo "[5] 윈도우 빌드 지원"
  E=$UNITY_DIR/Editor/Data/PlaybackEngines/WindowsStandaloneSupport
  if [ ! -e "$E" ]; then
    curl -fsS --retry 4 -o "$W/w.pkg" "$B/MacEditorTargetInstaller/UnitySetup-Windows-Mono-Support-for-Editor-$UNITY_VER.pkg"
    7z x -o"$W/x" "$W/w.pkg" >/dev/null; mkdir "$W/p"; (cd "$W/p" && cpio -id --quiet < "$W/x/Payload~")
    mv "$W/p" "$E"; chmod -R a+rX "$E"
  fi
fi
echo "끝. 다음: 로그인 · 라이선스 (README 2번)"; unity license status 2>&1 | head -5 || true
