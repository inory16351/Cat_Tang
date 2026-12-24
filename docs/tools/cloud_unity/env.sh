# 클라우드 세션에서 Unity를 쓸 때 먼저 불러오는 설정:  . docs/tools/cloud_unity/env.sh
# 로그인 정보는 이 컨테이너의 암호화 저장소(gnome-keyring)에만 둔다. 저장소에 올리지 않는다.
export UNITY_VER=6000.3.19f1 UNITY_REV=7689f4515d75
export UNITY_DIR=/opt/unity/$UNITY_VER UNITY_BIN=/opt/unity/$UNITY_VER/Editor/Unity
export UNITY_PROJ="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../../Game" && pwd)"
export UNITY_LOGS=${UNITY_LOGS:-$HOME/unity-logs}; mkdir -p "$UNITY_LOGS"
export PATH=$PATH:$HOME/.local/bin DISPLAY=:99 DISABLE_TELEMETRY=true
_a=$HOME/.unity-dbus; [ -s "$_a" ] && . "$_a"
if command -v dbus-launch >/dev/null && ! dbus-send --session --dest=org.freedesktop.DBus --print-reply / org.freedesktop.DBus.ListNames >/dev/null 2>&1; then
  (umask 077; dbus-launch --sh-syntax > "$_a"); . "$_a"
  printf '\n' | gnome-keyring-daemon --unlock --components=secrets --daemonize >/dev/null 2>&1
fi
# 가상 화면. 컨테이너가 다시 켜지면 잠금 파일만 남아 있을 수 있어 지우고 띄운다.
if command -v Xvfb >/dev/null && ! pgrep -x Xvfb >/dev/null; then
  rm -f /tmp/.X99-lock; setsid Xvfb :99 -screen 0 1920x1080x24 +extension GLX >/dev/null 2>&1 & sleep 2
fi
