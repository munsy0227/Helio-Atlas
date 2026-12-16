# Helio Atlas 천체 지도 출처

이 자료는 천체 관측을 돕는 교육용 시뮬레이션에 사용했습니다. 여러 시기에 촬영한 영상, 고도 자료, 색을 조정한 모자이크를 합성해 천체를 표현합니다. 시뮬레이션 날짜의 기상·표면 상태나 실제 밝기를 재현하는 관측 기록으로 사용할 수 없습니다.

## Solar System Scope

[Solar System Scope · Solar Textures](https://www.solarsystemscope.com/textures/) — INOVE. [Creative Commons Attribution 4.0 International](https://creativecommons.org/licenses/by/4.0/). 원본은 NASA 등에서 공개한 지형 및 관측 자료를 바탕으로 하며, 관측이 부족한 곳은 제작자가 보완했습니다.

- 태양, 수성, 금성 대기, 지구의 낮·밤·구름, 화성, 토성, 천왕성, 해왕성, 은하수 지도의 JPEG 원본을 사용했습니다.
- 에리스, 하우메아, 마케마케는 제작자가 **가상 표면**으로 명시한 자료입니다.
- 지구의 법선 지도는 TIFF를 PNG로 변환했습니다. 정반사 지도에서 바다 마스크 한 채널을 추출했습니다.
- 게임에서 확대 수준에 따라 크기를 조절하고, 조명과 대기 등을 더해 화면에 표시합니다. 원저작자가 이 프로젝트를 보증한다는 뜻은 없습니다.

## NASA 및 USGS 관측 기반 지도

Courtesy NASA/JPL-Caltech. 지형에 따라 파장과 해상도가 다른 관측을 결합했습니다. 좌우 경계와 극지방은 구면 투영에 맞게 처리했고, 흑백 자료에 시각화용 색을 입혔습니다.

| 대상 | 원자료와 제작 기관 |
| --- | --- |
| 달 | [CGI Moon Kit](https://svs.gsfc.nasa.gov/4720/) · NASA's Scientific Visualization Studio, Ernie Wright, Noah Petro, LRO LROC/LOLA 팀. 2019년판 8K 색 지도와 도당 16표본 고도 자료 |
| 명왕성 | [Pluto Global Color Map](https://science.nasa.gov/resource/pluto-global-color-map/) · NASA/JHUAPL/SwRI, New Horizons |
| 세레스 | [Dawn FC Global Mosaic](https://astrogeology.usgs.gov/search/map/ceres_dawn_fc_global_mosaic_400m) · NASA/JPL-Caltech/UCLA/MPS/DLR/IDA, USGS Astrogeology Science Center |
| 포보스와 데이모스 | [Viking 모자이크](https://maps.jpl.nasa.gov/tmaps/mars.html) · Caltech/JPL/USGS |
| 이오 | [Galileo SSI 및 Voyager 색 합성](https://astrogeology.usgs.gov/search/map/io_galileo_ssi_voyager_color_merged_global_mosaic_1km) · USGS Astrogeology Science Center, Planetary Data System |
| 유로파 | [Voyager 및 Galileo SSI 모자이크](https://astrogeology.usgs.gov/search/map/europa_voyager_galileo_ssi_global_mosaic_500m) · Tammy Becker, B. Archinal, T. Colvin, M. Davies, A. Gitlin, R. Kirk, L. Weller, USGS |
| 가니메데 | [Voyager 및 Galileo SSI 색 모자이크](https://astrogeology.usgs.gov/search/map/ganymede_voyager_galileo_ssi_color_global_mosaic_1_4km) · USGS Astrogeology Science Center |
| 칼리스토 | [Galileo 및 Voyager 모자이크](https://astrogeology.usgs.gov/search/map/callisto_galileo_voyager_global_mosaic_1km) · USGS Astrogeology Science Center |
| 타이탄 | [Cassini ISS Global Mosaic, PIA19658](https://astrogeology.usgs.gov/search/map/titan_cassini_iss_global_mosaic_4005m) · Cassini ISS Team, NASA/JPL-Caltech/SSI, USGS |
| 엔셀라두스 | [Cassini Global Mosaic 100m](https://astrogeology.usgs.gov/search/map/enceladus-cassini-global-mosaic-100m-schenk) · Paul M. Schenk, William B. McKinnon, Lunar and Planetary Institute/USRA, NASA Planetary Data System |
| 레아 | [Cassini Color Maps of Rhea, PIA18438](https://science.nasa.gov/photojournal/color-maps-of-rhea-2014/) · NASA/JPL-Caltech/Space Science Institute/Lunar and Planetary Institute, Paul Schenk |
| 미란다, 아리엘, 움브리엘, 티타니아, 오베론 | [Voyager 2 모자이크](https://maps.jpl.nasa.gov/tmaps/uranus.html) · Caltech/JPL/USGS, Tammy Becker |
| 트리톤 | [Voyager 2 Global Color Mosaic, PIA18668](https://astrogeology.usgs.gov/search/map/triton_voyager_2_global_color_mosaic_600m) · NASA, Jet Propulsion Laboratory, Paul Schenk, Lunar and Planetary Institute |
| 카론 | [New Horizons LORRI/MVIC Global Mosaic](https://astrogeology.usgs.gov/search/map/charon_new_horizons_lorri_mvic_global_mosaic_300m) · New Horizons Team, NASA/JHUAPL/SwRI/Lunar and Planetary Institute, USGS |

## 관측이 부족한 영역

- 명왕성과 카론의 남쪽, 천왕성 위성의 북반구 대부분, 트리톤의 일부와 관측 공백에는 절차적으로 생성한 지형이 포함됩니다. 유로파의 균열 색, 타이탄의 주황색 안개와 카론 극지의 붉은색은 관측 특징을 설명하기 위한 표현입니다.
- 포보스와 데이모스의 표면 사진은 위의 Viking 영상이다. 두 위성의 입체 지형은 별도로 제작했다. 데이모스 지도의 경도 180° 가장자리에는 눈금이 있어 게임의 표면 셰이더에서 인접한 화소를 보간했다.
- 핼리 혜성과 67P의 **표면색과 미세 질감**은 절차적으로 생성했습니다. 입체 모형의 출처는 별도입니다.
- 표면의 기준 경도는 시각화에 맞췄습니다. 촬영 시기와 좌표계가 서로 달라 특정 지형의 방향은 실제 천문 관측과 다를 수 있습니다.

## 자료 이용 안내

원본별 출처와 저작자 표시를 유지해 주세요. 사용 기관의 로고나 보증 표시는 포함하지 않았습니다. 상업적 홍보나 별도 상품 등 다른 용도로 재사용할 때에는 [NASA 미디어 이용 안내](https://www.nasa.gov/nasa-brand-center/images-and-media/), [JPL 이미지 이용 정책](https://www.jpl.nasa.gov/jpl-image-use-policy/), [USGS 저작권 및 출처 안내](https://www.usgs.gov/information-policies-and-instructions/copyrights-and-credits)와 각 데이터셋의 사용 조건을 확인하세요.

## 표고와 목성·토성의 관측 자료

수성의 MESSENGER 표고와 화성 MOLA 자료는 Relief 문서에 명시했습니다. 목성은 ESA/Hubble OPAL 2019의 지도입니다. NASA, ESA, A. Simon (Goddard Space Flight Center), and M.H. Wong (University of California, Berkeley). [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). 경도·위도 재투영, 극지 보간, sRGB 변환을 적용했습니다. 토성 고리는 NASA/JPL/Space Science Institute의 카시니 PIA11142 사진과 보이저 2호 PPS 자료를 결합했습니다. 세부 출처와 처리 절차는 프로젝트의 Tools/Maps/Relief, Tools/Maps/Jupiter, Tools/Catalog/Rings에 있고, 배포판의 Credits에 해당 문서를 함께 수록했습니다.
