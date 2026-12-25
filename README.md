# 솜사탕 양 목장 (MVP)

Unity 6로 만든 양 목장 게임의 1단계 시제품입니다.

![목장](Docs/preview-farm.png)

![상점](Docs/preview-shop.png)

![씨앗 선택](Docs/preview-seeds.png)

*(위 그림은 Unity가 아니라 간이 실행기로 뽑은 미리보기라, 실제 화면과 조금 다를 수 있습니다.)*

## 처음 실행하기

1. **내려받기** — 이 페이지 위쪽의 초록색 `Code` 버튼 → `Download ZIP` → 압축 풀기.
2. **Unity Hub에 추가** — `Projects` → `Add` → `Add project from disk` → 압축을 푼 폴더 선택. (`Assets` 폴더가 바로 보이는 폴더여야 합니다.)
3. **버전 선택** — 프로젝트를 클릭했을 때 "버전이 없다"고 나오면 Unity `6000.3.21f1`을 설치하세요. 팀원 모두 같은 버전을 써야 합니다. 처음 열 때는 몇 분 걸립니다.
4. **씬 열기** — 아래쪽 Project 창에서 `Assets > Scenes > Main` 더블클릭.
5. **재생** — 위쪽 가운데 ▶ 버튼. 다시 누르면 멈춥니다.

재생 전에는 화면이 비어 있는 것이 정상입니다. 목장은 ▶를 누르는 순간 만들어집니다.

`Game` 탭 위쪽의 비율 메뉴는 `Free Aspect` 또는 `16:9`로 두세요.

## 조작법

- **땅 개간:** `상점` → `밭 1칸 개간` 가격 버튼 → 목장에서 땅 고르기 (황무지를 눌러도 상점이 열림)
- **작물 심기:** 빈 밭 누르기 → 씨앗 카드 누르기. 카드를 밭으로 끌고 가 훑으면 여러 칸에 한 번에 심기
- **작물 변경:** 자라는 밭 누르기 → `작물 변경` → 새 작물 고르기 (끌어서 여러 칸 변경 가능)
- **수확:** 반짝이는 밭 위를 누른 채로 쓱 훑기
- **카메라 이동:** 빈 땅을 누른 채로 끌기 (`목장` 탭을 누르면 원래 위치로)
- **양 옮기기:** 양을 길게 누르면 집어 올려짐 → 끌고 가서 손을 떼면 내려놓음 (그림자가 내려놓일 자리. 울타리 밖에 두면 그 근처에서 지냄)
- **확대/축소:** 두 손가락을 벌리거나 오므리기, PC는 마우스 휠 (`목장` 탭을 누르면 원래 크기로)
- **퀘스트 보상:** 배너가 초록색으로 반짝이면 누르기
- **보너스:** 20~30초마다 지나가는 열기구 누르기

## 양의 동작 보기

![양 동작](Docs/sheep-motions.gif)

1. Project 창에서 `Assets > Scenes > SheepMotion` 더블클릭 → ▶
2. 아래쪽 버튼으로 동작을 고르고, 왼쪽 위 `-` `+`로 재생 속도와 털의 느낌을 바꿔 봅니다. (여기서 바꾼 값은 저장되지 않습니다. 마음에 드는 숫자를 Claude에게 알려 주세요.)
3. 게임으로 돌아가려면 `Assets > Scenes > Main` 더블클릭.

**동작을 직접 고치려면:** ▶를 끈 상태에서 `Assets > Resources > Sheep` 프리팹을 더블클릭 → 메뉴 `Window > Animation > Animation` → Hierarchy에서 맨 위 `Sheep` 선택 → Animation 창 왼쪽 위에서 동작 선택(Idle, Walk, Run, Jump, Shake, Eat, Held).

**털의 느낌을 고치려면:** 같은 프리팹에서 `Body`를 선택하고 Inspector의 `Wool Mesh`에서 `Float Amount`(둥실거림), `Bounce`(출렁임)를 조절합니다.

## 직접 바꿔 보기

- **숫자(작물별 시간·해금 레벨, 땅 가격, 퀘스트 목표 등):** Project 창에서 `Assets > Resources > GameConfig`를 클릭하면 오른쪽 Inspector에서 고칠 수 있습니다. 작물은 `Crops` 목록에 있고, 줄을 추가하면 새 작물이 됩니다. 이름 위에 마우스를 올리면 설명이 나옵니다.
- **그림:** `Assets/Resources/Art`의 PNG를 **같은 이름, 같은 크기**의 파일로 덮어쓰면 됩니다. 원본 벡터 그림은 `ArtSource`에 있습니다. 양의 파츠 그림은 `Assets/Sheep/Parts`에 있습니다.
- **확대/축소 범위:** `GameConfig`의 `Zoom Min`(가장 멀리), `Zoom Max`(가장 가까이), `Zoom Wheel Step`(휠 한 칸의 세기).
- **수확 후 자동 다시 심기:** `GameConfig`의 `Auto Replant`를 끄면 매번 직접 심어야 합니다.
- **화면 배치:** `Assets/Scripts/World/Farm.cs` 위쪽의 숫자.

## 문제가 생기면

아래쪽 `Console` 창의 **빨간색 메시지**를 복사해서 Claude에게 붙여넣어 주세요.

## 아직 없는 것

저장(껐다 켜면 처음부터), 상점의 양·꾸미기, 도감·강화·건설, 공장·납품. 헛간과 가판대는 지금은 장식입니다.

글꼴: Jua (SIL Open Font License, `Assets/Resources/Fonts/Jua-OFL.txt`)
