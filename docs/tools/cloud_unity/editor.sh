#!/bin/bash
# 에디터를 가상 화면에 띄우고 MCP 서버(localhost:8080)에 붙인다. 저장소의 .mcp.json 이 이 주소를 쓴다.
. "$(dirname "$0")/env.sh"
curl -sf --noproxy '*' localhost:8080/health >/dev/null || { setsid nohup mcp-for-unity --transport http --http-url http://127.0.0.1:8080 >"$UNITY_LOGS/mcp.log" 2>&1 & sleep 5; }
python3 - <<'P'
import os,xml.etree.ElementTree as E
p=os.path.expanduser('~/.local/share/unity3d/prefs')
if os.path.exists(p): t=E.parse(p)
else: os.makedirs(os.path.dirname(p),exist_ok=True); t=E.ElementTree(E.Element('unity_prefs',version_major='1',version_minor='1'))
r=t.getroot()
for k in('AutoStartOnLoad','HttpServerLaunchConfirmed','SetupCompleted','UseHttpTransport','TelemetryDisabled'):
    n='MCPForUnity.'+k
    for e in r.findall('pref'):
        if e.get('name')==n: r.remove(e)
    E.SubElement(r,'pref',name=n,type='int').text='1'
t.write(p)
P
pgrep -f "Editor/Unity -projectPath $UNITY_PROJ" >/dev/null || { setsid nohup "$UNITY_BIN" -projectPath "$UNITY_PROJ" -logFile "$UNITY_LOGS/editor.log" >/dev/null 2>&1 & }
for i in $(seq ${1:-90}); do
  curl -s --noproxy '*' localhost:8080/api/instances | grep -q '"instances":\[{' && { echo "MCP 연결됨"; exit 0; }
  # root 로 켜면 뜨는 경고 창(에디터가 멈춘 것처럼 보임)을 눌러 넘긴다
  [ $((i%10)) = 0 ] && xdotool search --name '.' >/dev/null 2>&1 && ! grep -q 'Refresh completed\|Initialize mono' "$UNITY_LOGS/editor.log" 2>/dev/null && xdotool mousemove 280 100 click 1
  sleep 1
done
import -window root "$UNITY_LOGS/screen.png"; echo "아직 연결 안 됨. 에셋을 읽는 중이면 화면이 까맣고 로그가 계속 늘어납니다 → 같은 명령을 다시 실행해 기다리세요."
echo "창이 떠서 멈춘 것이면 $UNITY_LOGS/screen.png 에 보입니다. 로그 끝:"; tail -1 "$UNITY_LOGS/editor.log" | cut -c1-160; exit 1
