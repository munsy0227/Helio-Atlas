# 토성 고리의 색과 투과율

토성의 그림자와 고리 자체의 표현이 일치하도록 색과 불투명도를 같은 반지름 기준에 맞췄다. 생성물 `ring_cassini.png`는 8,192 × 4 픽셀의 RGBA 표다. 네 행이 같으며 안쪽부터 바깥쪽으로 읽는다. U 좌표는 `(토성 중심으로부터의 거리 km − 69,300) / 71,700`이다. 따라서 U=1은 141,000 km에 해당하고 한 칸은 약 8.75 km다. Unity에서는 RGB에 sRGB 변환을 적용하고 A는 선형 값으로 유지한다.

## 출처와 측정 방법

- **RGB** — [NASA/JPL/Space Science Institute, PIA11142, A Full Sweep of Saturn’s Rings](https://science.nasa.gov/photojournal/a-full-sweep-of-saturns-rings/). 카시니가 2008년 11월 26일 고리면 아래 10°, 위상각 28°에서 햇빛을 받는 쪽을 촬영한 자연색 모자이크다. [원본 TIFF](https://assets.science.nasa.gov/content/dam/science/psd/photojournal/pia/pia11/pia11142/PIA11142.tif) 가운데 718~722행에서 각 열의 RGB 중앙값을 구했다. 카시니 간극, 엔케 간극, 킬러 간극 등 16개 기준 지점을 맞춘 다음 선형 색 공간에서 거리별로 적분했다. 값에는 촬영 당시 조명과 입자의 산란이 포함된다. 절대 반사율로 간주하지 않는다. 원본 크레딧을 유지하고 [JPL 이미지 이용 지침](https://www.jpl.nasa.gov/jpl-image-use-policy/)을 참고한다.
- **A** — [NASA Planetary Data System, Ring-Moon Systems Node, Voyager 2 PPS](https://pds-rings.seti.org/voyager/pps/profiles.html). 보이저 2호가 1981년 전갈자리 델타별이 토성 고리에 가려지는 동안 0.264 μm 파장에서 측정한 자료다. `VG_2801/EASYDATA/KM001/PS1P0107.TAB`부터 `PS1P0114.TAB`까지 8개 표에서 반지름과 고리면에 수직인 광학 깊이 τ를 읽었다. [표의 열 정의](https://pds-rings.seti.org/holdings/volumes/VG_28xx/VG_2801/EASYDATA/KM001/PS1P0107.LBL)에 따라 99는 불투명으로 처리했다. 1 km 간격별 `1 − exp(−τ)`를 출력 칸과 겹치는 길이로 가중 평균한 뒤 0~1로 제한했다.
- 두 탐사선의 관측 시기와 파장이 달라 미세 구조와 F 고리의 위치에는 차이가 있다. D 고리처럼 희미한 부분에서 측정 잡음이 밝은 띠처럼 나타나지 않도록 74,490~136,790 km 및 F 고리의 140,320~140,430 km만 남겼다. 자외선에서 측정한 수직 투과율은 가시광 고리의 근삿값으로 사용한다.

## 확인 결과

| 구간 | sRGB 중앙값 (8비트) | 선형 불투명도 중앙값 |
|---|---|---:|
| C 고리 | 73, 62, 58 | 0.082 |
| B 고리 | 216, 185, 150 | 0.820 |
| 카시니 간극 | 92, 82, 76 | 0.090 |
| A 고리 | 150, 131, 109 | 0.388 |
| 엔케 간극 내부 | 2, 2, 2 | 0.008 |

전체 불투명도의 최솟값과 최댓값은 각각 0과 1이다. 출력 칸의 경계에 맞춘 가중 평균과 별도로 125 m 간격에서 재표본화한 검산값의 전체 평균은 0.38831이었고, 출력 PNG에서 읽은 평균은 0.38833이었다. 생성기는 B 고리, 카시니 간극, A 고리, 엔케·킬러 간극, F 고리의 여섯 지점을 검사한다.

## 재생성

프로젝트 루트에서 실행한다. C++17과 libvips 개발 환경이 필요하다. 약 56 MB를 내려받으며 결과를 `Temp/Rings`에 기록한다.

```sh
set -e
src="$PWD/Tools/Catalog/Rings"
mkdir -p Temp/Rings
cd Temp/Rings
curl -fLsS -O https://assets.science.nasa.gov/content/dam/science/psd/photojournal/pia/pia11/pia11142/PIA11142.tif
for part in 07 08 09 10 11 12 13 14
do
    curl -fLsS -O "https://pds-rings.seti.org/holdings/volumes/VG_28xx/VG_2801/EASYDATA/KM001/PS1P01${part}.TAB"
done
sha256sum -c "$src/sources.sha256"
c++ -std=c++17 -O2 "$src/radial.cpp" -o radial $(pkg-config --cflags --libs vips-cpp)
./radial
```
