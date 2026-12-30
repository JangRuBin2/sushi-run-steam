# s2-04 메뉴·시작 화면 새 디자인

- 배경: 사용자 "메뉴나 시작화면 UI가 너무 끔찍하다" (2026-12-30).
- 기준: [`concept-draw-ui.png`](../reference/concept-draw-ui.png) — 흰 둥근 패널, 남색 글씨, 아래 턱이 있는 노란 버튼, 게임 위 표시는 짙은 남색 카드.

## 정한 것
- 스타일은 모두 `Runtime/UI/UiKit.cs` 한곳에. 화면 코드에서 색을 직접 쓰지 않고 `UiKit`의 스타일·태그 색을 써요.
- 글꼴: Pretendard SemiBold·ExtraBold (OFL, 사용자 결정). `Resources/Fonts/`, 라이선스 파일 포함.
- 리니어 색 공간에서 IMGUI가 **글씨 색만** 한 번 더 어둡게 바꿔요 → `UiKit`에서 미리 보정.
- 맵 사진: `Resources/MapThumbs/<LevelKind>.jpg` (480×270, `MapShot.Ads` 캡처를 줄인 것). 맵 모양이 크게 바뀌면 다시 찍어요.
- 아직 OnGUI예요. 게임패드로 메뉴 고르기(N-2)와 진짜 UI로 옮기기(N-3)는 그대로 남아 있어요.

## 확인 방법 (빌드에서 자동 캡처)
- `SushiRun.exe -ui-shot <폴더>`: 시작 화면·친구와 플레이·맵·설정·도움말·메뉴·튜닝·HUD·방 화면을 찍고 꺼요.
- `SushiRun.exe ... -ui-shot-at <폴더> 8,14,24`: 켜고 나서 그 초의 화면 (한 판 도중 확인용).
