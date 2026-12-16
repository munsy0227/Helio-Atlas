# 천체 정보와 입체 모형

게임에서 사용하는 이름과 설명, 크기, 자전과 공전에 관한 값은 `Assets/HelioAtlas/Scripts/Catalog.cs`에 있다. 33개 항목의 배열 순서와 ID가 JPL 위치 표의 ID와 일치한다. 전체 좌표는 JPL 표에서 얻는다. 아래의 평균 궤도값은 정보 표시와 궤도에 관한 시각적 안내에 쓴다.

## 수치의 기준

- 반지름은 부피가 같은 구의 반지름을 우선한다. 거리 단위는 km, 공전 주기는 지구의 일, 항성 자전 주기는 시간이다. 공전 주기는 양수로 표기한다. 회전 방향은 기준 극에 대한 자전 주기의 부호로 구분한다. [JPL 행성 물리량](https://ssd.jpl.nasa.gov/planets/phys_par.html)과 [위성 물리량](https://ssd.jpl.nasa.gov/sats/phys_par/)을 참고했다.
- 행성의 긴반지름과 이심률은 [JPL 평균 궤도 요소](https://ssd.jpl.nasa.gov/planets/approx_pos.html)와 [위성의 평균 궤도 요소](https://ssd.jpl.nasa.gov/sats/elem/)를 참고했다. 위성의 공전 주기는 자전과 동기화된 항성 주기를 근사값으로 쓴다. 원점이 태양인 천체는 태양에 대해, 위성은 모천체에 대해 공전한다.
- 세레스·에리스·하우메아·마케마케·두 혜성의 궤도 대표값과 위성의 황도 경사는 2026년 12월 15일 00시 UTC에 해당하는 [JPL Horizons](https://ssd.jpl.nasa.gov/horizons/)의 위치·속도로 계산했다. 궤도 경사는 J2000 황도면을 기준으로 한다. 특정 시각의 접촉 궤도로 구한 주기는 행성의 섭동과 혜성의 분출 등으로 실제 회귀 간격과 차이가 날 수 있다.
- 자세 계산에 [NASA/JPL NAIF PCK00011](https://naif.jpl.nasa.gov/pub/naif/generic_kernels/pck/pck00011.tpc)의 IAU 계수와 주기 보정항을 적용했다. `Orientation`의 출력은 ICRF 적경·적위와 본초자오선 각도이며 모두 도 단위다. 2020년 이후의 지구시와 UTC의 차이를 69.184초로 두고, 지구 자전에는 UT1 대신 UTC를 근사값으로 쓴다. 이 근사로 인한 작은 위상 오차가 있다.
- 명왕성과 카론은 역행을 음수로 표기하기 위해 IAU 기준 극의 대척점과 자오선 각도 `180° − W`를 사용한다. 자전축 기울기는 [뉴허라이즌스 연구진의 설명](https://science.nasa.gov/blogs/new-horizons/2015/10/23/a-planet-for-all-seasons/)을 참고했다. 태양과 가스 행성의 실제 대기는 위도·고도에 따라 회전 속도가 다르다. 카탈로그에는 경도 기준계의 대표 주기가 들어 있다.

### 관측값을 보완한 부분

- 에리스는 [별 가림 관측](https://www.nature.com/articles/nature10550)의 반지름 1,163 km를 사용하고, [디스노미아의 궤도 방향](https://doi.org/10.1016/j.icarus.2020.114130)과 [동기 자전 연구](https://doi.org/10.3847/PSJ/acdd5f)를 바탕으로 회전축을 추정했다.
- 하우메아는 [Ortiz 외의 별 가림 관측](https://www.nature.com/articles/nature24051)과 [해당 축 길이와 극 방향을 검토한 연구](https://arxiv.org/abs/1811.09476)에서 얻은 세 반축 1,161 × 852 × 513 km의 타원체다. 등가 반지름은 약 798 km다.
- 마케마케의 자전은 [광도 변화 연구](https://arxiv.org/abs/1904.03679)의 두 봉우리 해인 22.8266시간을 채택했다. [위성 궤도 방향](https://arxiv.org/abs/2509.05880)에도 불확실성이 있어 자전축은 표시용으로 황도 북극에 맞췄다. 이 모델의 기울기 29.02°는 관측으로 확정된 값이 아니다.
- 핼리는 [베가 탐사선의 약 53.5시간 주기](https://www.nature.com/articles/326573a0)와 [각운동량 방향 추정](https://academic.oup.com/pasj/article/41/4/897/8122128)으로 회전을 단순화했다. [실제 복잡한 세차운동](https://doi.org/10.1016/0019-1035%2891%2990208-B)까지 재현하지 않는다. 에리스, 하우메아, 마케마케, 핼리의 무늬는 J2000 자오선의 초기 위상을 임의로 0°에 맞췄다.
- 67P는 로제타의 근일점 통과 전 대표 주기 12.4041시간을 쓴다. 분출에 따른 실제 주기 변화가 누적되므로 날짜에 따른 핵의 방향은 근사치다. 중심 좌표는 다른 천체와 마찬가지로 JPL 위치 자료를 따른다.

## 모형 출처와 제작

| 파일 | 삼각형 수 | 형상 출처 |
|---|---:|---|
| b12 | 20,480 | 하우메아의 관측 기반 타원체 |
| b15 | 44,000 | 포보스 · Blender로 제작한 근사 모형. 스티크니 충돌구와 그 안의 림톡을 따로 조각했다. |
| b16 | 36,000 | 데이모스 · Blender로 제작한 근사 모형. 잔해가 쌓인 완만한 표면과 얕은 충돌구를 표현했다. |
| b31 | 30,000 | [핼리 핵의 탐사 기록](https://science.nasa.gov/solar-system/comets/1p-halley/)을 참고해 약 15 × 8 × 8 km 윤곽과 불규칙한 표면을 절차적으로 구성한 추정 모형 |
| b32 | 48,000 | [로제타 OSIRIS 기반 67P SHAP5](https://pdssbn.astro.umd.edu/holdings/ro-c-multi-5-67p-shape-v2.0/data/triplate/spc_lam_psi/shap5/cg_spc_shap5_199k_cart.wrl) |
| rock1, rock2 | 144, 112 | 천체대의 작은 입체 암석을 위한 고정 난수 모형 |

67P 자료의 원저자는 R. Gaskell, L. Jorda, C. Capanna, S. Hviid, P. Gutierrez다. 자료명은 *SPC SHAP5 Cartesian Plate Model for Comet 67P/C-G 199K Plates*, [RO-C-MULTI-5-67P-SHAPE-V2.0, CG_SPC_SHAP5_199K_CART](https://pdssbn.astro.umd.edu/holdings/ro-c-multi-5-67p-shape-v2.0/data/triplate/spc_lam_psi/shap5/cg_spc_shap5_199k_cart.lbl)이며 2017년 NASA Planetary Data System과 ESA Planetary Science Archive에 등록되었다. 원자료의 맞붙은 중복 삼각형 두 쌍과 쓰이지 않는 꼭짓점을 정리했다.

Blender 5.3.1에서 메시를 단순화하고 부피가 같은 구의 반지름이 1이 되게 맞췄다. Unity에서 +Y가 북극, +X가 경도 0°, +Z가 동경 90°다. UV는 본초자오선이 가운데인 등거리 원통도법이다. 67P처럼 두 덩어리가 연결된 몸체의 오목한 면에서는 경·위도에 대응하는 지점이 여러 개일 수 있다. 형상 자료의 정밀도와 표면 텍스처의 정밀도는 서로 다르다.

### 화성의 두 위성

`Tools/Catalog/MarsMoons.blend`에 두 천체를 각각 삼각형 327,680개로 편집할 수 있게 담았다. 게임용 OBJ는 같은 원형을 만드는 `mars_moons.py`와 내보내기 도구 `build_shapes.py`로 생성한다. Blender 장면에서 한 수동 편집은 스크립트로 다시 생성한 결과에 반영되지 않는다.

1. 정이십면체를 세분화한 구에서 출발했다. 세 반축의 기준값은 [JPL NAIF PCK00011](https://naif.jpl.nasa.gov/pub/naif/generic_kernels/pck/pck00011.tpc)의 `BODY401_RADII`(13.0 × 11.4 × 9.1 km)와 `BODY402_RADII`(7.8 × 6.0 × 5.1 km)다.
2. IAU·USGS 행성 지명록에 기록된 서경, 위도, 지름을 참고해 주요 충돌구를 배치했다. 포보스에는 [Stickney](https://planetarynames.wr.usgs.gov/Feature/5707), [Limtoc](https://planetarynames.wr.usgs.gov/Feature/14262), [Drunlo](https://planetarynames.wr.usgs.gov/Feature/14258), [Clustril](https://planetarynames.wr.usgs.gov/Feature/14257), [Hall](https://planetarynames.wr.usgs.gov/Feature/2328)을, 데이모스에는 [Voltaire](https://planetarynames.wr.usgs.gov/Feature/6431)와 [Swift](https://planetarynames.wr.usgs.gov/Feature/5789)를 표현했다.
3. 충돌구 깊이와 사면, 작은 구덩이, 평행한 홈과 바위의 굴곡은 시각화용으로 만들었다. 외부 3D 메시나 고도 파일을 불러오지 않는다. 좌표는 표면을 중심에서 방사형으로 투영해 근사하므로 정밀 지형 측정에는 사용할 수 없다.

직접 만든 두 메시와 주변광 차폐 표에는 GPL-3.0-only를 적용한다. Blender 파일에 내장한 사진과 게임의 표면 지도는 [Viking 모자이크](https://maps.jpl.nasa.gov/tmaps/mars.html)를 사용했다. Caltech/JPL/USGS, Courtesy NASA/JPL-Caltech. 사진에는 [JPL 이미지 이용 조건](https://www.jpl.nasa.gov/jpl-image-use-policy/)이 적용된다.

## 재현·검증

게임 구동에는 Blender나 Python이 필요 없다. 화성의 두 위성은 원본 자료를 내려받지 않고 프로젝트 루트에서 다음 명령으로 다시 만들 수 있다. Blender 5.3.1에 포함된 NumPy를 사용한다.

```sh
blender --background --factory-startup --disable-autoexec -noaudio -t 2 \
  --python-exit-code 2 --python Tools/Catalog/build_shapes.py -- --mars-only Temp/Shapes
python Tools/Catalog/check_shapes.py --mars-only Temp/Shapes
```

게임에 반영할 때는 검증한 `b15.obj`와 `b16.obj`를 `Assets/HelioAtlas/Resources/Atlas/Shapes`에 복사한다. 기존 `.meta`는 유지한다. Unity가 모델을 임포트하기 전에 아래 명령으로 두 천체의 주변광 차폐 표를 갱신한다.

```sh
blender --background --factory-startup --disable-autoexec -noaudio -t 2 \
  --python-exit-code 2 --python Tools/Catalog/bake_occlusion.py -- --mars-only
python Tools/Catalog/bake_occlusion.py --mars-only --check
```

7개 모형 전체를 다시 내보내려면 위 표의 67P 파일 하나를 `Temp/ModelSources/cg_spc_shap5_199k_cart.wrl`로 저장한다. 스크립트가 SHA-256으로 입력을 대조하며 결과는 `Temp/Shapes`에 생성한다.

```sh
env ALSOFT_DRIVERS=null SDL_AUDIODRIVER=dummy OPENBLAS_NUM_THREADS=1 \
  blender --background --factory-startup --disable-autoexec -noaudio -t 2 \
  --python-exit-code 2 --python Tools/Catalog/build_shapes.py -- Temp/ModelSources Temp/Shapes
python Tools/Catalog/check_shapes.py Temp/Shapes
python Tools/Catalog/check_shapes.py
```

다음은 Unity 6에 포함된 Mono로 실제 C# 카탈로그를 검증하는 명령이다.

```sh
M="$HOME/Unity/Hub/Editor/6000.0.85f2/Editor/Data/MonoBleedingEdge"
mkdir -p Temp
"$M/bin/mono" "$M/lib/mono/4.5/csc.exe" -nologo -optimize+ \
  -out:Temp/CheckCatalog.exe Tools/Catalog/CheckCatalog.cs Assets/HelioAtlas/Scripts/Catalog.cs
"$M/bin/mono" Temp/CheckCatalog.exe Tools/Ephemeris/oracle.csv
```

- 33개 천체의 범위 양끝 및 고정 난수로 뽑은 13,266개 회전 상태에서 방향·연속성과 시간 역행 후 복귀를 확인했다.
- 모천체와 위성의 Horizons 위치가 모두 있는 264개 시각에서 17개 위성의 경도 0° 방향과 모천체 방향을 대조했다. 4,488회 중 최대 각은 10.1662°다. 위성의 칭동 등으로 두 방향이 달라지는 각도이며 위치 보간 오차와는 구분된다.
- OBJ 7개에서 닫힌 표면, 맞물린 모서리, 부피, 법선 길이, 경·위도 UV와 이음매, 최대 반지름을 검사했다. 두 화성 위성은 세 축의 치수, 면과 법선 방향, 네 충돌구의 바닥과 가장자리 높이 차도 확인한다. 최대 반지름은 등가 반지름의 약 1.235배와 1.257배이며 카메라는 두 위성 모두 1.30배까지 고려한다.

## 불규칙한 천체의 주변광 차폐

`bake_occlusion.py`는 포보스·데이모스·핼리·67P의 OBJ에서 각 꼭짓점의 부드러운 법선을 따라 반구를 정한다. Blender의 BVHTree에 반구당 96개 방향의 광선을 쏘고, 표면에 수직으로 입사하는 빛일수록 큰 가중치를 준다. 다른 면에 막히지 않은 방향의 가중치 비율인 **가시율**을 저장한다. 1이면 주변광이 모두 도달하고 0이면 주변광이 완전히 가려진다. 광선 시작점은 자기 표면과의 오판정을 줄이기 위해 평균 반지름의 0.000025배만큼 바깥쪽으로 옮겼다. 이 값은 고정된 지형에 의한 주변광 차폐를 나타낸다. 태양 방향에 따른 일식이나 행성 간 그림자는 런타임에 계산한다.

| 천체 | 꼭짓점 | 최소 가시율 | 평균 가시율 |
|---|---:|---:|---:|
| 포보스 | 22,002 | 0.66309 | 0.98100 |
| 데이모스 | 18,002 | 0.72331 | 0.98938 |
| 핼리 | 15,002 | 0.53071 | 0.96960 |
| 67P | 24,002 | 0.10178 | 0.90080 |

`Tools/Catalog/Occlusion/b<ID>.bin`의 첫 4바이트는 리틀 엔디언 uint32 형식의 꼭짓점 수다. 각 레코드는 Unity 로컬 X, Y, Z와 가시율을 리틀 엔디언 float32 네 개로 저장한다. 원본 OBJ의 X만 부호를 바꾼 좌표라서 UV 경계에서 Unity가 꼭짓점을 나누거나 순서를 바꿔도 위치로 연결할 수 있다. 원본 OBJ의 위치나 법선이 달라지면 아래 순서로 새로 계산한 뒤 해당 모델을 Unity에서 다시 임포트한다. 생성 명령은 현재 네 개의 `.bin`을 갱신한다. 별도 위치에 출력하려면 명령 끝에 `--output Temp/Occlusion`을 붙인다.

```sh
env ALSOFT_DRIVERS=null SDL_AUDIODRIVER=dummy OPENBLAS_NUM_THREADS=1 \
  blender --background --factory-startup --disable-autoexec -noaudio -t 2 \
  --python-exit-code 2 --python Tools/Catalog/bake_occlusion.py --
python Tools/Catalog/bake_occlusion.py --check
```

검증은 총 79,008개 위치와 7,584,768개의 광선을 대상으로 했다. 같은 환경에서 두 번 생성한 네 파일의 바이트가 일치했다. 좌표에 10,000을 곱한 단정밀도 값을 가장 가까운 정수로 반올림했을 때 모델 안에서 겹치는 키가 없었고, 모든 가시율이 0~1 범위에 들었다.

## 관측 설명에 참고한 자료

짧은 한국어 설명은 NASA Science의 [태양](https://science.nasa.gov/sun/facts/), [행성](https://science.nasa.gov/solar-system/planets/), [왜행성](https://science.nasa.gov/dwarf-planets/), [달](https://science.nasa.gov/moon/facts/), [화성](https://science.nasa.gov/mars/moons/), [목성](https://science.nasa.gov/jupiter/jupiter-moons/), [토성](https://science.nasa.gov/saturn/moons/), [천왕성](https://science.nasa.gov/uranus/moons/), [해왕성](https://science.nasa.gov/neptune/moons/), [카론](https://science.nasa.gov/dwarf-planets/pluto/moons/charon/) 자료를 참고해 작성했다. 추가로 [칼리스토의 발할라](https://www.jpl.nasa.gov/images/pia01649-the-valhalla-multi-ring-structure-on-callisto/), [명왕성의 질소 얼음](https://www.nasa.gov/solar-system/plutos-heart-like-a-cosmic-lava-lamp/), [세레스의 밝은 물질](https://www.nasa.gov/missions/dawn/mystery-solved-bright-areas-on-ceres-come-from-salty-water-below/), [로제타의 67P 관측](https://www.esa.int/Science_Exploration/Space_Science/Rosetta) 기록을 활용했다.
