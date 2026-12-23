# UI — UI/UX 코드 (최민준)

게임 화면은 **레거시 UI**(Canvas + Image + Text + Button)로 만들어요.

- `GameUIController.cs` — 나무 수·코인, 퀵슬롯(1~8), 인벤토리·설정 창, 캐릭터 상자의 무기 aseprite 애니메이션, 베기 이펙트
- `ShopUI.cs` — 상점 창 (물건 6칸, 고르기·사기) + 상인 대사 창 (한 글자씩 나옴)
- `LoadingScreen.cs` — 씬을 옮길 때 로딩 화면. `LoadingScreen.Load("Farm")` 로 옮겨요 (나무가 통통, 점이 하나씩)
- `UITester.cs` — UI 실험 씬(`Assets/Scenes/UITest.unity`)의 시험 버튼 상자 (F1 숨기기)

## 화면 만들기
메뉴 **Tree → Build Legacy UI (모든 씬)** 을 누르면:
- `GameUI.unity`, `UITest.unity` 를 새로 만들고
- `Farm.unity` 의 UI 를 새 UI 로 바꿔요 (안내 문구, 시작 무기, 플레이어 연결은 그대로).

만든 뒤에는 Hierarchy 의 `GameUI` (Canvas) 아래 부품을 직접 옮기고 고쳐도 돼요.
메뉴를 다시 누르면 처음 배치로 돌아가니 주의하세요.

| 부품 | 위치 |
|---|---|
| `HUD` | 오른쪽 위: 나무 수 · 코인 · 설정 버튼 |
| `Hint` | 왼쪽 아래: 조작 안내 |
| `Hotbar` | 아래 가운데: 장착 칸 + 퀵슬롯 8칸 |
| `InventoryWindow` | Tab: 인벤토리 4×4 · 캐릭터 · 장비. 아이템에 마우스를 올리면 설명 창 (`ItemTooltip.cs`, 설명 글은 Weapons 의 `description`) |
| `SettingsWindow` | Esc / 설정 버튼: 탭 5개(조작 키 / 나무 단계 / 무기 단계 / 소리 / 그래픽)와 게임 종료. 처음 플레이할 때는 2초 뒤에 나무 단계, 5초 뒤에 무기 단계 탭으로 넘어감 (`SettingsTabs.cs`). 조작 키 탭 아래에서 게임 켤 때 설명 창을 끌 수 있음 (`GuideSettings.cs`, 기기에 저장). 그래픽 탭은 전체 화면·창 모드·창 크기 (`ScreenSettings.cs`). 메인 로비의 설정 버튼도 같은 창 (메뉴 Tree → Add Lobby Settings) |
| `Shop/ShopWindow` | 상인 앞에서 F 또는 `ShopUI.Open()`: 상점 판 + 상인 대사 창 |

버튼 클릭은 코드(`GameUIController.Bind`)에서 연결해요. Button 의 On Click 칸은 비워 둬도 돼요.

## 상점
- 그림: `Assets/Art/UI/shop.aseprite` (상점 판), `shop_text.aseprite` (상인 대사 창).
  게임에서는 `Assets/Art/UI/Shop/` 의 조각 PNG 를 써요. 그림을 고쳤으면 다시 잘라 주세요:
  `/Applications/Aseprite.app/Contents/MacOS/aseprite -b Assets/Art/UI/shop.aseprite --script-param out=Assets/Art/UI/Shop --script Tools/shop_cut.lua`
  (가격 숫자는 그림에서 지우고 글자로 써요)
- 칸을 누르면 고르고(노란 테두리), 같은 칸을 한 번 더 누르면 사요. 코인이 모자라면 상인이 알려 줘요.
- 파는 물건·가격·상인 대사는 Inspector 의 `ShopUI` 에서 바꿔요. `weapon` 에 번호(1부터)를 넣으면 산 무기가 인벤토리에 들어가요. 물건이 없는 칸은 잠긴 칸(`shop_x.aseprite` → `Shop/shop_locked.png`)으로 보여요.
- 처음 가격: 나무 1그루에 초록 5·노랑 15·검정 30코인(`Assets/Data/Trees` 의 `coins`), 도끼 무료, 큰 도끼 25, 전기톱 145.
- 대사 창을 누르면 나오던 대사가 바로 끝까지 보여요.

## 글꼴
모든 글자는 쿠키런체(`Assets/Fonts/CookieRun-Regular.otf`, 제목·가격은 `CookieRun-Bold.otf`)를 써요.

## 로딩 화면
- 그림: `Assets/Art/UI/loading.aseprite` → 조각 PNG `Assets/Art/UI/Loading/Resources/Loading/` (나무·글자·점 3개·풀밭)
  그림을 고쳤으면: `/Applications/Aseprite.app/Contents/MacOS/aseprite -b Assets/Art/UI/loading.aseprite --script-param out=Assets/Art/UI/Loading/Resources/Loading --script Tools/loading_cut.lua`
- 씬에 둘 필요 없어요. `SceneManager.LoadScene(...)` 대신 `LoadingScreen.Load("씬 이름")` 을 쓰면 돼요.
- 옮길 씬은 File > Build Profiles 씬 목록에 있어야 해요 (지금은 Farm, SampleScene).
