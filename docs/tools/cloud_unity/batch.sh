#!/bin/bash
# 창 없이 Unity 메서드 실행. 인자가 없으면 열어서 컴파일만 확인하고 닫는다.
#   bash docs/tools/cloud_unity/batch.sh
#   bash docs/tools/cloud_unity/batch.sh CatTang.EditorTools.BuildMenu.BuildWindowsTo -buildTarget Win64 -buildOut /tmp/1159/1159.exe
# 메서드가 스스로 에디터를 끝내지 않으면 뒤에 -quit 을 붙인다. 다른 사본을 쓰려면 UNITY_COPY=<폴더>.
. "$(dirname "$0")/env.sh"
P=${UNITY_COPY:-$UNITY_PROJ}; L=$UNITY_LOGS/batch_$(date +%H%M%S).log
if [ -n "$1" ]; then M=$1; shift; A=(-executeMethod "$M" "$@"); else A=(-quit); fi
"$UNITY_BIN" -batchmode -projectPath "$P" "${A[@]}" -logFile "$L"; r=$?
# 할 일을 마치고 꺼지는 순간에만 죽는 일이 있다(139). 로그에 정상 종료 표시가 있으면 성공으로 본다.
if [ $r = 139 ] && grep -qE 'Batchmode quit successfully invoked|Exiting batchmode successfully' "$L"; then echo "작업은 끝남, 종료 중 충돌은 무시"; r=0; fi
echo "unity exit $r · 로그 $L"
grep -E 'error CS|Aborting batchmode|No valid Unity Editor license|another Unity instance|Scripts have compiler errors|^\[Build\]' "$L" | sort -u | head -20
exit $r
