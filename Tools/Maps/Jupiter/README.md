# 목성 대기 지도

## 원본과 크레디트

**NASA, ESA, A. Simon (Goddard Space Flight Center), and M.H. Wong (University of California, Berkeley)**

[A Close-Up Look at Jupiter’s Dynamic Atmosphere, heic1914b](https://esahubble.org/images/heic1914b/) · [ESA/Hubble 이용 조건](https://esahubble.org/copyright/) · [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)

목성 설명 화면에도 위의 크레디트 전문을 표시한다. Helio Atlas에서는 원본 색상 프로필을 sRGB로 변환하고 경도 원점과 위도 투영을 게임의 회전타원체에 맞췄다. 관측되지 않은 양쪽 극은 인접한 대기 색으로 보간했다. 원본에는 [NASA의 2019년 목성 전역 지도](https://science.nasa.gov/asset/hubble/jupiter-global-map-2019/)와 같은 시기의 구름이 담겨 있다. 다른 날짜에서도 이 구름 무늬를 사용하므로 개별 소용돌이의 이동은 관측 시계열과 다를 수 있다.

## 자료와 투영

허블 우주망원경 WFC3의 OPAL 프로그램은 2019년 6월 26~27일 목성을 관측했다. ESA/Hubble이 배포한 7,200×3,196픽셀 TIFF에는 ProPhoto RGB 프로필이 내장되어 있다. 관측 자료의 원래 지도 간격은 0.1°다. 이 배포본의 픽셀 수가 센서의 실제 분해능을 나타내지는 않는다.

- [STScI OPAL Cycle 26 관측 자료](https://archive.stsci.edu/hlsp/opal/opal-jupiter-cycle-26)와 [좌표 및 필터 설명](https://archive.stsci.edu/hlsps/opal/cycle26/jupiter/hlsp_opal_hst_wfc3-uvis_jupiter-2019_all_v2_readme.txt)을 참조했다. [B 회전 컬러 지도](https://archive.stsci.edu/hlsps/opal/cycle26/jupiter/hlsp_opal_hst_wfc3-uvis_jupiter-2019b_f395n-f502n-f631n_v1_globalmap.tif)와 비교해 방위가 일치하는지 확인했다.
- 북쪽이 위다. 원본 왼쪽은 System III 서경 360°이고 오른쪽으로 갈수록 서경이 감소한다. 가로로 반 바퀴 이동하면 중앙이 경도 0°, 왼쪽이 서경 180°, 오른쪽이 동경 180°가 된다. 동서 반전은 하지 않는다. 대적점은 Unity UV에서 대략 (0.70, 0.38)에 위치한다.
- `Geometry.cs`의 구를 `Orrery.cs`에서 편평한 타원체로 만든다. 구의 위도 β에 대응하는 행성면 위도 φ는 `atan2(71492 sin β, 66854 cos β)`로 구한다. 두 반지름의 단위는 km다.
- 행성면 위도 ±79.8° 안에서는 선형광에서 두 행을 보간한다. 관측 범위 밖에서는 극에 접근할수록 경도 방향으로 넓게 평균을 내고, 각 반구의 경계에서 가까운 1.6° 띠의 평균색에 수렴시킨다. 극지의 실제 구름 구조를 추정하는 모델은 아니다.

## 재생성

프로젝트 루트에서 C++17 컴파일러, libvips-cpp와 Little CMS, curl을 사용한다. 기존 파일을 덮어쓰지 않도록 새 임시 폴더에서 생성한다. 다른 주요 지도를 일괄 생성했다면 마지막으로 이 결과를 목성 리소스에 적용한다.

```sh
scratch=$(mktemp -d)
curl --fail --location --output "$scratch/heic1914b.tif" \
  https://esahubble.org/media/archives/images/original/heic1914b.tif
echo "45634892484048a48922182fd685f72d36c796702c94cec844a4f4e82ea2c72d  $scratch/heic1914b.tif" | sha256sum -c -
c++ -O3 -std=c++17 Tools/Maps/Jupiter/project.cpp -o "$scratch/project" \
  $(pkg-config --cflags --libs vips-cpp)
"$scratch/project" "$scratch/heic1914b.tif" "$scratch/b5.jpg"
vipsheader "$scratch/b5.jpg"
```

결과는 북쪽이 위인 7,200×3,600픽셀 sRGB JPEG다. 실행 시 Unity의 텍스처 크기 제한은 화질 설정에 따른다. libvips 8.19.0에서 생성한 결과의 SHA-256은 `179695d7b840ea96cfc1ea7a101f81417f1d909af762def08e65ef1337187c83`이다.
