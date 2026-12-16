# Helio Atlas

## 프로젝트

Unity 6000.0.85f2와 URP 17.0.4를 사용한다. `Assets/Scenes/HelioAtlas.unity`에 들어 있는 AtlasApp이 Play에서 천체·궤도·조명·UI를 만든다. 새 프로젝트의 SampleScene을 열어 둔 경우에도 에디터 Play에서 임시 진입점이 동작한다. 기본 씬의 원본 에셋은 수정하지 않는다.

## 데이터와 좌표

- 태양 0, 수성부터 해왕성 1~8, 명왕성부터 마케마케 9~13, 달부터 카론 14~30, 핼리 31, 67P 32이다. 순서는 Catalog와 바이너리 표, 지도·메시 파일 이름이 공유한다.
- `Assets/StreamingAssets/Ephemeris/horizons.bin`은 2020-01-01 UTC가 0일인 JPL Horizons 표다. 2036-01-01은 보간 경계로만 쓴다. 원본은 태양 중심 또는 모천체 중심 km와 km/s다. 월드 좌표는 J2000 황도면의 X, Z, Y 순서를 쓴다.
- Sky.True와 Ephemeris는 물리적 위치를 배정밀도로 보존한다. Sky.Chart는 반지름과 거리 간격을 바꾼 관측용 표시다. OrbitView가 시점 근처의 상대 좌표로 변환한다. 가림과 일식은 항상 실제 위치에서 계산한다.
- 시간 이동은 UTC, 기준 시각, 재생 속도만 바꾼다. 시작과 끝에서는 일시정지한다. 화면 궤도선은 해당 시각의 궤도 근사 타원이며 위치 계산에는 관여하지 않는다.
- 33개 천체의 관측 영상과 재구성 표면, 주요 위성·왜행성의 자전 및 형상 한계는 Tools/Maps, Tools/Catalog, Tools/Ephemeris에 기록한다.

## 화면과 빌드

- 카메라 중심은 화면 왼쪽에서 32%, 위에서 60%다. 기본 천체의 지름은 화면 높이의 75% 이내이며 고리와 불규칙 천체의 최대 치수를 별도로 반영한다.
- 태양 원반의 가려지는 면적, 링 밀도, 해양 반사와 대기 산란을 전용 셰이더로 근사한다. DXR은 사용하지 않는다. PC URP는 Forward 렌더링과 HDR 색 보정을 쓴다. 기본 SSAO, 불필요한 깊이·불투명 텍스처 복사를 끈다.
- 프로필은 GPU 메모리에 따라 처음에 선택하며 사용자가 바꿀 수 있다. 2K, 4K, 8K는 해상도 상한이다. 일부 천체는 원자료 해상도가 낮다.
- `Helio Atlas` 에디터 메뉴에서 Linux와 Windows를 빌드한다. 검증 전용 플레이어는 BuildAtlas.Review를 배치 실행한다. 출시본에는 화면 캡처·입력 검증용 코드가 포함되지 않는다.

## 운영 규칙

- 한글은 Pretendard 1.3.9의 Regular, Medium, SemiBold 세 파일에서 필요한 글리프를 TMP SDF 아틀라스에 추가한다. 사용자 입력은 Input System과 HudInput이 처리한다.
- 가까운 두 천체를 오갈 때는 실제 간격을 기준으로 중간 시점을 만든다. 먼 천체를 오갈 때도 출발지와 도착지로 정한 중간 시점을 거친다. 전체 보기의 회전과 배율은 별도로 기억한다. 감상 모드에서는 궤도선과 이름표를 숨기고 두 천체대는 유지한다.
- HYG v4.1에서 뽑은 별 25,791개는 별도 라이선스가 있는 데이터다. Assets/StreamingAssets/Stars/LICENSE.txt와 HYG.bin을 함께 배포한다. 천체 지도와 메시의 출처는 Tools/Maps/Credits.md와 Tools/Catalog/README.md에 있다. 수성·화성 표고, 허블 목성 지도, 토성 고리의 추가 규약은 Tools/Maps/Relief, Tools/Maps/Jupiter, Tools/Catalog/Rings에 있다.
- 포보스 b15와 데이모스 b16은 `Tools/Catalog/mars_moons.py`에서 기본 구로부터 생성한다. `build_shapes.py`, `check_shapes.py`, `bake_occlusion.py`에 `--mars-only`를 주면 외부 입력이 필요 없다. 편집용 `MarsMoons.blend`와 생성 결과를 함께 관리한다. Viking 표면 영상은 별도 자료다. 데이모스의 경도 눈금 보정은 Globe.shader에 있고 두 천체의 최대 반경 한도는 OrbitView에서 1.30이다.
- BuildAtlas는 실행판에 `LICENSE`, `Licenses`, `THIRD_PARTY_NOTICES.md`, `Credits`, `작업내용.md`와 안내 그림을 함께 복사한다. 출처 문서의 상대 링크를 바꾸면 실행판의 경로 변환과 오프라인 링크도 확인한다.
- 포보스, 데이모스, 핼리, 67P의 형상을 바꾸면 Tools/Catalog/bake_occlusion.py로 Tools/Catalog/Occlusion 아래 표를 다시 만든 뒤 OBJ를 다시 임포트한다. ShapeOcclusion이 정점 색에 가시율을 담는다. 형상과 표가 어긋나면 임포트에 실패한다.
- 검증용 플레이어는 --all, --fast, --perf, --tour를 지원한다. 출시 빌드에는 별도로 --benchmark 옵션만 있으며 기본 Performance, 추가로 --high 또는 --ultra를 받는다. CSV의 FPS는 렌더링 프레임 수와 경과 시간으로 계산한다. 프레임 시간 분포는 플레이어 루프의 간격이고 Texture 메모리는 프로세스 전체 GPU 점유량과 구별한다.
- 에디터에서 Helio Atlas 메뉴로 빌드하면 준비 검사, 출처, 작업 문서가 포함된다. 배포 시 Burst 디버그 폴더를 제외한다. 독립 실행판에서 에디터 MCP는 필요하지 않다.

## 광원, 색 보정과 메뉴

- 태양의 코로나·광선은 Corona.shader에만 있다. Halo.shader는 대기 있는 천체의 타원체 접선과 태양 방향만 계산한다. 두 효과는 별도 머티리얼과 프로퍼티를 사용한다. 태양 이외의 천체에 광선이나 원형 발광을 추가하지 않는다.
- Observatory.asset은 URP Volume Profile이다. Optics에서 복제해 노출과 Bloom을 장면별로 조절한다. 전체 보기와 태양 확대를 따로 검증한다. 검증용 플레이어의 --optics는 같은 날짜·시점에서 Bloom, 색 보정 전후를 비교할 수 있다.
- 기본 메뉴는 무채색 검정, 설명 패널 85%, 조작 막대 76%, 대화창 93.5%이다. 글자·아이콘은 고정하고 각 패널 배경만 변경한다. 설정에서 Bloom 4단계와 메뉴 불투명도 65~100%를 바꿀 수 있다.

## 저궤도 일출과 달 관측

- 시작할 때 `DawnFlight`가 8.9초 동안 대한해협 상공 일출과 지구에서 멀어지는 장면을 재생한다. 마우스 클릭, Esc, Space로 즉시 전체 보기로 간다. 일반 관측 중 I로 다시 볼 수 있다. 오프닝의 2026-07-15 18:51 UTC는 연출용이며 종료와 건너뛰기 모두 원래 시각을 복원한다. 궤도 고도 420km와 카메라 방향은 연출한 값이다.
- `EarthAir.hlsl`은 구면을 지나는 광선에서 분자와 에어로졸 밀도를 구하고, `EarthWeather.hlsl`은 근거리에서 구름층을 적분한다. `Weather.bytes`는 128³ RG8이다. `nightKorea.png`는 NASA Black Marble 2016의 동경 115~155도, 북위 24~49도 영역이다. R8 선형 4096×2560으로 가져온다. 관련 생성 절차와 출처는 Tools/Weather와 Tools/Maps/Night에 둔다.
- `C` 목록의 33개 천체 이미지는 검증용 플레이어의 `--portraits`로 현재 재질을 렌더링해 만든다. 카탈로그 순서에 맞춰 6×6 배열로 쌓는다. 표면을 교체할 때 Tools/Interface/README.md도 확인한다.
- 달을 선택하면 자유 관측이 기본이다. M 또는 패널 버튼은 관측 원점을 지구 중심으로 바꾸고 달을 추적한다. 휠은 망원경 배율을, 드래그는 자유 관측을 제어한다. 지구 기준 위상은 두 방향의 내적으로 구한 햇빛 쪽 원반 비율이다. 식으로 줄어든 광량과 구분한다. 날짜 적용은 시각을 고정하며 취소는 이전 재생 상태를 복원한다.
- 검증 전용 `--intro`는 30fps 기준으로 일출 전후를 채집한다. `--all`과 `--fast`는 위상 세 시각, 재생 중 일시 입력, 오프닝 건너뛰기도 검사한다. 출시판의 `--benchmark`는 일출, 전체, 지구, 토성, 태양, 소행성대, 천체 간 이동을 따로 측정한다.
