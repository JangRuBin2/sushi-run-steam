<div align="center">

# 🍣 스시런 (Sushi Run)

### 초밥이 되어 거대한 주방을 달려라

밥알 몸에 토핑을 얹은 초밥들이 설거지통, 라멘 국물, 우주 회전초밥집을 달리는 **물리 파티 레이스**.<br>
라운드마다 떨어지고, 마지막 한 접시만 남는다.

<img src="docs/media/play-sink.gif" width="720" alt="설거지통 레이스 플레이 화면">

**Unity 6.3 LTS · URP · Windows + Steam** &nbsp;|&nbsp; 지금은 **개발 중**(1단계 조작감 시제품)이고, 아직 스팀에 출시하지 않았다.

[게임 소개](#게임-소개) · [맵](#맵-15개) · [캐릭터](#캐릭터) · [개발 문서](#개발-문서)

</div>

---

## 게임 소개

<table>
<tr>
<td width="50%" valign="top">

### 한 판 = 레이스 → 생존 → 결승

레이스에서 늦으면 탈락하고, 생존 라운드에서 버티지 못하면 탈락한다. 결승에서 마지막까지 남은 한 명이 우승한다.
라운드마다 맵이 무작위로 바뀐다.

</td>
<td width="50%" valign="top">

### 쫀득쫀득한 초밥

달리면 몸이 늘어나고, 착지하면 납작해지고, 토핑은 한 박자 늦게 따라온다.
점프 · 다이브 · 밀치기 세 가지 동작으로 코스를 넘는다.

</td>
</tr>
<tr>
<td valign="top">

### 자기 토핑을 타고 파도타기

<img src="docs/media/play-surf.gif" width="100%" alt="파도타기 맵 플레이 화면">

파도타기 맵에서는 머리 위 생선이 서핑 보드가 된다. 밀려오는 파도를 넘고, 범고래와 청새치를 피해 고래 소용돌이를 지난다.

</td>
<td valign="top">

### 눈싸움인 줄 알았는데 전부 밥

<img src="docs/media/play-shari.gif" width="100%" alt="샤리싸움 맵 플레이 화면">

샤리싸움 맵에서는 몸에 붙은 밥풀을 떼어 던진다. 맞으면 뒤로 밀리고, 체력이 다하거나 떨어지면 탈락한다.
누가 될지 모르는 "왕 오니기리"가 판을 흔든다.

</td>
</tr>
</table>

### 스킬 모드

방을 만들 때 **일반 / 스킬 모드**를 고른다. 스킬 모드에서는 라운드가 시작될 때 모두에게 스킬 하나를 무작위로 나눠 준다.

| 간장 브레스 | 미사일 |
|:---:|:---:|
| <img src="docs/media/skill-soybreath.gif" width="400" alt="간장 브레스 스킬"> | <img src="docs/media/skill-missile.gif" width="400" alt="미사일 스킬"> |
| 앞쪽 부채꼴로 간장을 뿜어 상대를 밀어낸다 | 김말이 롤이 곧게 날아가 처음 닿은 상대를 넘어뜨린다 |

---

## 맵 15개

### 레이스 (9개) — 먼저 들어가면 통과

| | | |
|:---:|:---:|:---:|
| <img src="docs/media/map-sink.jpg" width="270" alt="설거지통"><br>**설거지통**<br>도는 접시 · 미는 스펀지 · 출렁이는 컵 | <img src="docs/media/map-space.jpg" width="270" alt="우주 회전초밥"><br>**우주 회전초밥**<br>도는 레일 · 운석 · 벨트 | <img src="docs/media/map-soy.jpg" width="270" alt="간장 늪과 와사비 산"><br>**간장 늪 & 와사비 산**<br>과자 징검다리 · 굴러오는 날치알 |
| <img src="docs/media/map-ramen.jpg" width="270" alt="라멘 국물 급류"><br>**라멘 국물 급류**<br>급류 · 미는 어묵 · 가라앉는 차슈 | <img src="docs/media/map-dessert.jpg" width="270" alt="디저트 냉장고"><br>**디저트 냉장고**<br>마카롱 징검다리 · 출렁이는 젤리 | <img src="docs/media/map-bouncy.jpg" width="270" alt="방방 미로"><br>**방방 미로**<br>벽 틈 찾기 · 튀는 발판 |
| <img src="docs/media/map-lantern.jpg" width="270" alt="등불 다리 건너기"><br>**등불 다리 건너기**<br>좁은 다리 · 미는 등불 · 빠진 널빤지 | <img src="docs/media/map-surf.jpg" width="270" alt="파도타기"><br>**파도타기**<br>파도 · 범고래 · 청새치 · 고래 소용돌이 | **회전 벨트**<br>도는 접시 · 벨트 · 젓가락<br>(회색 박스 단계) |

### 생존 (3개) — 끝까지 버티면 통과

| | | |
|:---:|:---:|:---:|
| <img src="docs/media/map-cooker.jpg" width="270" alt="밥솥"><br>**밥솥**<br>끓어오르는 밥물 · 증기구 | <img src="docs/media/map-fishmarket.jpg" width="270" alt="수산시장"><br>**수산시장**<br>미끄러지는 얼음 줄 · 떨어지는 거대 생선 | <img src="docs/media/map-shari.jpg" width="270" alt="샤리싸움"><br>**샤리싸움**<br>밥풀 던지기 · 왕 오니기리 |

### 결승 (3개) — 마지막 한 명

| | | |
|:---:|:---:|:---:|
| <img src="docs/media/map-garden.jpg" width="270" alt="찻잎 정원"><br>**찻잎 정원**<br>도는 찻잔 국자 · 무너지는 차밭 | <img src="docs/media/map-onsen.jpg" width="270" alt="온천탕"><br>**온천탕**<br>잠기는 발판 · 인형뽑기 집게 | **꼬치 쇼다운**<br>낮은 꼬치 · 높은 꼬치<br>(회색 박스 단계) |

---

## 캐릭터

<div align="center">
<img src="docs/media/hero-characters.jpg" width="720" alt="초밥 캐릭터 가까이">
<br><br>
<img src="docs/media/characters-lineup.jpg" width="720" alt="초밥 캐릭터 6종">
<br>
<sub>계란 · 연어 · 참치 · 고등어 · 새우 · 방어</sub>
</div>

- **스킨은 겉모습만 다르다.** 크기 · 판정 · 속도 · 공격 효과는 모두 같다.
- 수익은 스킨 판매로 하고, **유료 뽑기와 확률 상품은 넣지 않는다.**
- 밥 몸통과 고등어 토핑은 이미지→3D 모델이고, 나머지 토핑은 아직 임시 도형이다.

---

## 개발 문서

### 지금 어디까지 왔나

| 단계 | 내용 | 상태 |
|---|---|---|
| 0 | 제안서 · 결정 | 완료 |
| **1** | **조작감 시제품** — 혼자 플레이, 쫀득 모션, 맵 · 캐릭터 1차 아트 | **진행 중** |
| 2 | 네트워크 시제품 — 8명 스팀 친구 방, 넷코드 측정 | |
| 3 | 수직 슬라이스 — 최종 품질 맵 2~3개, 소리 · 메뉴, 스팀 상점 페이지 | |
| 4 | 데모 · Steam Next Fest | |
| 5 | 전용 서버 · 공개 매칭 (조건부) | |
| 6 | 정식 출시 · 운영 | |

- 지금은 혼자서 봇 5명과 플레이하는 시제품이다. 멀티플레이는 2단계에서 만든다.
- 스팀은 초기화까지만 붙어 있다(개발용 App ID 480). 스팀이 없으면 혼자 플레이로 넘어간다.
- 새 맵의 장애물 간격 · 세기 · 주기는 아직 사람이 직접 플레이해 맞추지 않았다.
- 위 화면은 모두 Unity를 창 없이 실행해 찍은 실제 게임 화면이다. 사람 입력이 없어 봇이 달리는 모습이다.

자세한 계획과 결정은 [`docs/PLAN.md`](docs/PLAN.md)에 있다.

### 실행하기

1. Git, Git LFS, Unity Hub를 설치하고 **Unity 6.3 LTS (6000.3.x)** 를 받는다.
2. 저장소를 받는다.
   ```bash
   git lfs install
   git clone https://github.com/JangRuBin2/sushi-run-steam.git
   ```
3. Unity Hub에서 폴더를 열고, 메뉴 **SushiRun → Create Feel Prototype Scene** 을 누른 뒤 ▶ Play.

처음 여는 방법은 [`docs/SETUP.md`](docs/SETUP.md)에 자세히 있다.

### 조작

| 동작 | 키보드 · 마우스 | 게임패드 |
|---|---|---|
| 이동 | WASD / 방향키 | 왼쪽 스틱 |
| 카메라 | 마우스 | 오른쪽 스틱 |
| 점프 | Space | A |
| 다이브 | Left Shift 또는 E | X |
| 공격 | F | LT 또는 Y |
| 스킬 (스킬 모드) | Q | RB |
| 체크포인트로 | R | — |

| 시제품 전용 키 | 동작 |
|---|---|
| 1 ~ 8, F1 ~ F7 | 맵 바꾸기 |
| M | 한 판 시작 (레이스 → 생존 → 결승) |
| K | 방 모드 바꾸기 (일반 / 스킬) |
| Tab | 튜닝 패널 |
| H | 도움말 |
| F12 | 스크린샷 |

### 폴더 구조

```
Assets/SushiRun/
  Core/      순수 C# 규칙 — Rules, Movement, Combat, Motion (UnityEngine 참조 없음)
  Runtime/   MonoBehaviour — Player, Camera, Level, Bots, Steam, Bootstrap
  Editor/    에디터 메뉴와 창 없는 캡처 도구 (MapShot, PlayShot, SkillShot, CharShot)
tests/SushiRun.Core.Tests/   xUnit — Core 규칙 테스트
docs/        계획, 스펙, 아트 기준, 콘셉트 시트
tools/       검증 스크립트, 캐릭터 3D 정리 스크립트
```

- 씬과 맵은 코드로 만든다. 단위는 미터, 앞은 +Z다.
- 판정은 `Core`의 순수 로직에서만 하고, 쫀득 모션 같은 연출은 판정에 영향을 주지 않는다.
- 로블록스판([`sushi-survival-race`](https://github.com/JangRuBin2/sushi-survival-race))과 같은 규칙은 테스트로 같은 답을 내도록 묶어 둔다.

### 테스트

```bash
bash tools/check.sh   # 순수 로직 테스트 (.NET 8 SDK), 마지막 줄 "Failed: 0" 확인
```

### 문서 목록

| 문서 | 내용 |
|---|---|
| [`docs/PLAN.md`](docs/PLAN.md) | 단계와 관문, 결정, 진행 기록 |
| [`docs/SETUP.md`](docs/SETUP.md) | 개발 환경 준비와 조작 |
| [`docs/ART-DIRECTION.md`](docs/ART-DIRECTION.md) | 아트 · 모션 품질 기준 |
| [`docs/ASSET-PIPELINE.md`](docs/ASSET-PIPELINE.md) | 그림 · 텍스처 · 캐릭터 3D 제작과 창 없는 캡처 |
| [`docs/specs/s1-01-feel-prototype.md`](docs/specs/s1-01-feel-prototype.md) | 조작감 시제품 스펙 |
| [`docs/specs/s1-02-skill-mode.md`](docs/specs/s1-02-skill-mode.md) | 스킬 모드 스펙 |
| [`docs/specs/s1-03-shari-fight.md`](docs/specs/s1-03-shari-fight.md) | 샤리싸움 맵 스펙 |
| [`docs/reference/`](docs/reference/) | 콘셉트 시트 |
