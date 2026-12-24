# 클라우드 세션(Claude Code 웹)에서 Unity 쓰는 법

클라우드 컨테이너에는 Unity가 없지만 **깔아서 쓸 수 있다.** 2026-12-23 세션에서 설치 · 로그인 · 촬영 · 윈도우 빌드까지 해 봤다.
"클라우드라서 Unity를 못 쓴다"고 답하지 말고 아래 순서대로 할 것. 사용자가 할 일은 **로그인 링크 한 번 열기와 약관 동의**뿐이다.

## 0. 먼저 확인할 것

- **환경**: 세션이 `11:59` 환경에서 돌아야 한다. Unity 주소가 이미 허용돼 있다. `Default` 환경이면 다운로드가 403으로 막힌다.
  - 막히면 아래 주소를 환경의 네트워크 허용 목록에 넣는다(환경 변경 도구가 있으면 제안, 없으면 사용자에게 요청).
  - 설치 `download.unity3d.com` `public-cdn.cloud.unity3d.com` `public-stevedore.unity3d.com`
  - 패키지 `packages.unity.com`
  - 로그인 · 라이선스 `hub.unity3d.com` `license.unity3d.com` `activation.unity3d.com` `core.cloud.unity3d.com` `services.api.unity.com` `api.unity.com` `services.unity.com`
  - `cdp.cloud` · `config.uca.cloud` · `api2.amplitude.com` · `download.packages.unity.com` 이 막혔다는 알림은 무시해도 됐다.
- **디스크**: 에디터 9GB(윈도우 지원 포함) + `Game/Library` 5GB. 프로젝트 사본은 하나에 7GB쯤 더 든다.
- GPU가 없다. 화면은 CPU로 그려서 느리다(1080p 녹화가 초당 2장쯤). 실제 프레임은 여기서 잴 수 없다.

## 1. 설치

```bash
bash docs/tools/cloud_unity/setup.sh
```

윈도우 빌드까지 하려면:

```bash
bash docs/tools/cloud_unity/setup.sh --windows
```

4.5GB를 받으니 백그라운드로 돌린다. 이미 깔린 것은 건너뛰므로 실패하면 다시 실행하면 된다.

## 2. 로그인 · 라이선스 (컨테이너마다 한 번)

라이선스는 컨테이너에 묶인다. 새 세션은 새 컨테이너라 **매번 다시** 해야 한다.

1. 로그인 명령을 **백그라운드로** 돌리고(링크를 열 때까지 기다리는 명령이다) 출력에서 `Sign-in URL`을 찾는다.

```bash
. docs/tools/cloud_unity/env.sh; unity auth login 2>&1 | cat
```

2. 그 링크를 **자르지 말고 그대로** 사용자에게 준다. 사용자가 자기 브라우저에서 로그인하면 명령이 저절로 끝난다. 비밀번호나 키를 채팅으로 받지 않는다.
3. Unity Personal 약관과 에디터 약관에 동의하는지 **사용자에게 물어본 뒤** 아래를 실행한다.

```bash
. docs/tools/cloud_unity/env.sh; unity license activate --personal --accept-eula; unity terms accept 6000.3.19f1 --yes; unity license status
```

`Unity Personal  Assigned`가 나오면 끝. 그 뒤로는 로그인이 풀려도 에디터가 돈다.

## 3. 작업하기

**창 없이 (기본 · 가장 안정적)** — 인자가 없으면 프로젝트를 열어 컴파일 오류만 확인한다. 첫 실행은 에셋을 모두 읽어 오래 걸리니 백그라운드로.

```bash
bash docs/tools/cloud_unity/batch.sh
```

에디터 메서드 실행(예: 윈도우 빌드):

```bash
bash docs/tools/cloud_unity/batch.sh CatTang.EditorTools.BuildMenu.BuildWindowsTo -buildTarget Win64 -buildOut /tmp/1159/1159.exe
```

화면을 찍는 메서드도 이 방식으로 된다. 가상 화면(Xvfb :99)이 있으므로 `-nographics`는 붙이지 않는다.

**에디터 띄우고 MCP로 조작** — `.mcp.json`의 `unityMCP`(localhost:8080)에 붙는다.

```bash
bash docs/tools/cloud_unity/editor.sh
```

세션이 시작될 때는 서버가 없어 `unityMCP` 연결 실패로 보이는 것이 정상이다. `MCP 연결됨`이 나온 뒤 도구 검색(ToolSearch)에서 `unityMCP`를 찾으면 다시 연결된다. 에셋을 읽는 동안은 "아직 연결 안 됨"이 나오니 같은 명령을 다시 실행해 기다린다.

`audio-studio` · `hyper3d` 연결 실패는 Unity와 관계없다.

## 4. 막혔을 때

| 증상 | 원인 · 해결 |
|---|---|
| `Can't reach the Unity licensing client` | `public-stevedore.unity3d.com`이 막혀 CLI용 라이선스 프로그램을 못 받은 것. 주소를 허용하고 다시. 에디터에 든 옛 프로그램을 PATH에 넣는 방법은 **안 통했다** |
| `Unity Personal`을 `.alf` / `.ulf` 수동 인증으로 하려 함 | Personal은 CLI 로그인으로 한다 |
| `gnome-keyring` 등 로그인 저장소 오류 | `env.sh`를 불러오지 않은 셸. 명령 앞에 `. docs/tools/cloud_unity/env.sh;`를 붙인다 |
| 에디터가 켜졌는데 로그가 안 늘어남 | 약관 창이나 root 경고 창이 떠 있는 것. `~/unity-logs/screen.png`로 확인. 약관은 2번의 `terms accept`, root 경고는 `editor.sh`가 눌러 넘긴다 |
| 화면(Xvfb)이 안 뜸 | 컨테이너가 다시 켜지며 `/tmp/.X99-lock`만 남은 것. `env.sh`가 지우고 다시 띄운다 |
| `another Unity instance is running` | 한 프로젝트는 한 번에 하나만 연다. 동시에 돌리려면 `Game`을 복사해 `UNITY_COPY=<폴더>`로 쓴다. 사본의 `Temp`와 `Library/*lock`은 지운다 |
| 끝날 때 `Segmentation fault`(139) | 할 일을 마치고 꺼지다 죽은 것. 로그에 `Batchmode quit successfully invoked`가 있으면 결과는 정상이고 `batch.sh`가 0으로 돌려준다 |
| 명령이 중간에 끊김 | 긴 작업은 백그라운드로 돌리고 `~/unity-logs/`의 로그를 본다 |

## 5. 끝낼 때

- Unity가 건드린 파일이 섞이지 않았는지 `git status`로 보고, 내가 바꾼 것만 커밋한다.
- 에디터를 끈 뒤(`pkill -x Unity`) `pgrep -x Unity`가 비었는지 보고 다음 실행을 한다. 끄면서 생긴 `Game/mono_crash.*` 파일은 지운다.
- 컨테이너는 쉬면 사라진다. 남길 것은 커밋 · 푸시하거나 사용자에게 파일로 보낸다. `Library`와 빌드 결과는 올리지 않는다.

## 두 개를 동시에 녹화할 때

- 프로젝트를 복사해 `UNITY_COPY=<복사본/Game>`으로 하나 더 돌릴 수 있다. 단 **`-fxOut` 폴더는 반드시 따로** 쓴다.
- `BossFxRecorder`는 `<fxOut>/_tmp`에 찍었다가 옮기므로, 같은 폴더를 쓰면 서로의 클립을 가져가 다른 보스가 찍힌 결과가 나온다 (2026-12-24에 29개를 다시 찍음).
