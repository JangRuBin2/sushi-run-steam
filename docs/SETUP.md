# 개발 환경 준비 (사용자 PC, Windows)

1단계(조작감 시제품)를 에디터에서 직접 해 보려면 아래를 한 번 해요. 30~60분 정도 걸려요(다운로드 포함).

## 1. 설치
1. **Git + Git LFS**: [git-scm.com](https://git-scm.com) 설치 → 터미널에서 `git lfs install` 한 번.
2. **Unity Hub**: [unity.com/download](https://unity.com/download) → 로그인 → **Personal 라이선스** 활성화(최근 12개월 매출·투자 $200,000 미만이면 무료).
3. Unity Hub → Installs → **Unity 6.3 LTS (6000.3.x 최신)** 설치. 모듈:
   - **Windows Build Support (IL2CPP)** (스팀 빌드용)
   - Microsoft Visual Studio Community (코드 편집기 — 없으면 같이)
4. (선택) **.NET 8 SDK** — 순수 로직 테스트(`dotnet test`)를 직접 돌려 보고 싶을 때만. 평소에는 Claude가 클라우드에서 돌려요.

## 2. 프로젝트 처음 열기 (한 번만)
저장소에는 우리 코드(`Assets/SushiRun/`)만 있고, Unity가 만드는 설정 파일은 아직 없어요. 공식 템플릿에서 가져와 한 번 합쳐요.

1. 저장소 받기: `git clone https://github.com/JangRuBin2/sushi-run-steam.git`
2. Unity Hub → **New project** → 템플릿 **Universal 3D** (6000.3) → 이름 `sushi-run-template`(아무 폴더) → 만들기 → 에디터가 열리면 **바로 닫기**.
3. 만들어진 `sushi-run-template` 폴더에서 아래 3개를 저장소 폴더(`sushi-run-steam`)로 **복사**:
   - `Packages/` 폴더 통째로
   - `ProjectSettings/` 폴더 통째로
   - `Assets/Settings/` 폴더 + `Assets/Settings.meta` (URP 설정 파일들)
4. Unity Hub → **Add → Add project from disk** → `sushi-run-steam` 폴더 → 열기 (처음엔 몇 분 걸려요).
5. 열리면 상단 메뉴 **SushiRun → Create Feel Prototype Scene** → `Assets/SushiRun/Scenes/FeelPrototype.unity`가 만들어지고 열려요.
6. ▶ **Play**.
7. 복사한 설정 파일들을 커밋해 주세요(또는 Claude에게 "설정 파일 올렸어"라고 알려 주세요):
   ```bash
   git add Packages ProjectSettings Assets/Settings Assets/Settings.meta Assets/SushiRun
   git commit -m "Add Unity project settings from Universal 3D template"
   git push
   ```
   `Assets/SushiRun/` 안에 Unity가 만든 `.meta` 파일도 같이 올라가야 해요(지우면 연결이 끊겨요).

> 에디터가 "Input System 패키지를 켜고 다시 시작할까요?"라고 물으면 **Yes**.
> 콘솔(Console 창)에 빨간 오류가 있으면 **오류 줄을 그대로 복사해서** Claude에게 보내 주세요. 클라우드에서는 Unity를 돌릴 수 없어서 이 단계는 사용자 확인이 필요해요.

## 3. 조작 (시제품)
| 동작 | 키보드·마우스 | 게임패드 |
|---|---|---|
| 이동 | WASD / 방향키 | 왼쪽 스틱 |
| 카메라 | 마우스 | 오른쪽 스틱 |
| 점프 | Space | A (아래 버튼) |
| 다이브 | Left Shift 또는 E | X (왼쪽 버튼) |
| 공격 | F | LT 또는 Y |
| 맵 바꾸기 | 1~8, F1~F7 (목록은 H 도움말) · 창이 열려 있으면 안 바뀜 | — |
| 체크포인트로 | R | — |
| 튜닝 패널 (개발용) | Tab (슬라이더로 실행 중 바로 바뀜, FPS·속도, 콘솔 출력·프로필 저장 버튼) | Select |
| 도움말 (전체 조작 · 맵 목록) | H | — |
| 한 판 (라운드 3개) | M | — |
| 친구와 플레이 패널 | N | — |
| 설정 | O (화면 모드·해상도·작은 창·FPS·그래픽·시야각·감도·상하 반전·음량·글씨 크기). 바꾸면 바로 자동 저장, "저장하고 닫기" | — |
| 스크린샷 | F12 (에디터: 프로젝트 폴더 `Screenshots/`, 빌드: `persistentDataPath/Screenshots/`) | — |
| 창 닫기 · 마우스 풀기 / 잠그기 | Esc (열린 창이 있으면 닫기, 없으면 마우스 풀기) / 게임 화면 클릭 | — |

창(설정·친구와 플레이·튜닝·도움말)은 한 번에 하나만 열려요. 열려 있는 동안 캐릭터 조작과 게임 단축키는 꺼져요.

## 3-1. 친구와 플레이 (개발 빌드)
1. Unity `File → Build Profiles → Windows → Build` → 나온 폴더를 통째로 zip → 친구에게.
2. 둘 다 **스팀을 켜고** 빌드 실행 (친구도 먼저 켜 두기 — 개발용 App 480이라 게임이 꺼져 있으면 스팀이 다른 게임을 실행하려 해요).
3. 나: 시작 화면 **친구와 하기** → **방 만들기** → **친구 초대 (스팀 친구 목록 열기)**. 친구: 스팀 초대 수락, 또는 **친구와 하기** → 내 이름 옆 **참가**.
4. 방장이 방 화면에서 맵을 고르고 **이 맵으로 게임 시작** → 모두 같은 맵에서 출발. 게임 중에는 `Esc` 메뉴(방 · 친구 초대, 맵 고르기, 설정, 메인 화면으로)나 오른쪽 위 **친구와 플레이** 버튼.
- 혼자 시험: 빌드를 두 번 실행 → 둘 다 **친구와 하기** → **▸ 테스트용** 열기 → 하나는 로컬 방 만들기, 다른 하나는 로컬 접속(127.0.0.1). 스팀은 같은 PC에서 자기에게 접속이 안 돼요.
- 단축키(`N` 방 화면 · `O` 설정 · `H` 도움말 · 숫자·F 맵)는 그대로 있어요.
- 스팀 오버레이는 에디터에서 안 떠요. 자세한 범위·한계: [`specs/s2-01-friend-play.md`](specs/s2-01-friend-play.md).

## 4. 순수 로직 테스트 (선택)
```bash
dotnet test tests/SushiRun.Core.Tests
```
마지막 줄 `Passed! - Failed: 0`을 확인해요.
`dotnet: command not found`가 나오면 .NET 8 SDK가 없는 거예요 (`tools/check.sh`도 같은 이유로 실패해요).

## 5. AI 플레이테스트 (선택)
Autopilot으로 AI가 게임을 플레이하며 확인하고 화면을 녹화해요. 설정·사용법은 [AUTOPILOT.md](AUTOPILOT.md)를 봐요.
