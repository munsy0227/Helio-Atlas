# Helio Atlas 제3자 자료 고지

Helio Atlas에서 직접 작성한 코드와 직접 제작한 포보스·데이모스 3D 메시 및 주변광 차폐 표에는 [GNU GPL 버전 3](LICENSE)만 적용합니다(`GPL-3.0-only`). Unity 제공 파일, 외부 데이터와 글꼴, 관측 영상 및 모형에는 아래의 개별 이용 조건이 적용됩니다.

## 천체 지도와 게임 화면

[게임 화면](Tools/Guide/)과 [천체 목록 이미지](Assets/HelioAtlas/Resources/Atlas/UI/Portraits.png)는 아래 자료를 게임 안에서 렌더링한 결과입니다. 화면을 인용하거나 공유할 때에도 해당 원자료의 출처와 변경 내역을 함께 표시하세요.

**목성 · ESA/Hubble** — [전체 보기](Tools/Guide/Orbits.png)와 [천체 목록](Tools/Guide/Catalog.png)의 목성에도 다음 크레디트가 적용됩니다.

**NASA, ESA, A. Simon (Goddard Space Flight Center), and M.H. Wong (University of California, Berkeley)**

[2019년 허블 OPAL 목성 지도 heic1914b](https://esahubble.org/images/heic1914b/) · [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). 원본을 sRGB로 변환하고 경도와 위도를 재투영한 뒤 극지의 빈 영역을 보간했습니다. [ESA/Hubble 이용 조건](https://esahubble.org/copyright/)에 따라 위 크레디트 전문을 이미지와 연결된 곳에 읽기 쉽게 유지하세요. [지도 제작 기록](Tools/Maps/Jupiter/README.md)

| 자료 | 출처와 처리 내역 |
| --- | --- |
| 태양, 수성, 금성 대기, 지구, 화성, 토성, 천왕성, 해왕성, 왜행성 3개, 은하수 | [Solar System Scope / INOVE](https://www.solarsystemscope.com/textures/) · [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). 지구의 낮·밤·구름 지도를 사용하고 법선 지도의 형식을 변환해 바다 마스크와 함께 적용했습니다. 에리스·하우메아·마케마케는 가상 지형입니다. [적용 대상과 변경 내역](Tools/Maps/Credits.md) |
| 달, 위성, 명왕성, 세레스 | [NASA’s Scientific Visualization Studio, CGI Moon Kit](https://svs.gsfc.nasa.gov/4720/), NASA/JPL-Caltech, USGS 및 탐사 연구진. 관측 지도의 크기와 색을 조정하고 미관측 영역 일부를 보완했습니다. [천체별 원저자와 원본](Tools/Maps/Credits.md) |
| 수성·화성 표고 | USGS Astrogeology Science Center와 MESSENGER 연구진, David E. Smith·Madison N. Hughes와 NASA MOLA 연구진. 표고를 16비트 격자로 변환했습니다. [출처와 기준면](Tools/Maps/Relief/Credits.md) |
| 토성 고리 | [NASA/JPL/Space Science Institute, Cassini PIA11142](https://science.nasa.gov/photojournal/a-full-sweep-of-saturns-rings/)의 색과 [NASA PDS, Ring-Moon Systems Node, Voyager 2 PPS](https://pds-rings.seti.org/voyager/pps/profiles.html)의 광학 깊이를 고리 반경에 맞춰 결합했습니다. [처리 내역](Tools/Catalog/Rings/README.md) |
| 대한해협 일출의 야간 조명 | [NASA Earth Observatory, Black Marble 2016](https://science.nasa.gov/earth/earth-observatory/earth-at-night/maps/). NASA’s Goddard Space Flight Center, Joshua Stevens, Miguel Román. Suomi NPP VIIRS 합성 영상에서 한반도와 일본 일대를 잘라 발광 마스크로 변환했습니다. [자료 고지](Tools/Maps/Night/Credits.md) |

Courtesy NASA/JPL-Caltech. 각 기관과 원저작자가 이 프로젝트를 후원하거나 보증하지 않습니다. 다른 목적으로 재사용할 때에는 원자료별 조건과 [NASA 미디어 이용 안내](https://www.nasa.gov/nasa-brand-center/images-and-media/), [JPL 이미지 이용 정책](https://www.jpl.nasa.gov/jpl-image-use-policy/), [USGS 저작권·출처 안내](https://www.usgs.gov/information-policies-and-instructions/copyrights-and-credits)를 확인하세요.

## 별과 천체 위치

- [HYG Stellar Database v4.1](https://github.com/astronexus/HYG-Database) · David Nash / Astronexus. 태양과 7.5등급보다 어두운 별을 제외한 25,791개의 좌표를 황도 좌표로 바꾸고 밝기·색지수와 함께 저장했습니다. 변환한 `HYG.bin`에도 [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/)을 적용합니다. 재배포할 때 [저작자·변경·이용 조건 고지](Assets/StreamingAssets/Stars/LICENSE.txt)를 함께 제공하세요.
- [NASA/JPL Horizons](https://ssd.jpl.nasa.gov/horizons/)의 위치·속도 표를 오프라인 보간용으로 변환했습니다. [천체 위치 자료와 검증](Tools/Ephemeris/README.md), [JPL·NAIF 및 연구진의 물리량·자전 자료](Tools/Catalog/README.md)에 원자료와 계산 방법이 있습니다.

## 형상 자료

- **포보스와 데이모스** — Blender의 기본 구에서 출발해 두 메시를 직접 제작했습니다. 세 반축과 주요 충돌구는 [JPL NAIF의 PCK00011](https://naif.jpl.nasa.gov/pub/naif/generic_kernels/pck/pck00011.tpc)과 [IAU·USGS 행성 지명록](https://planetarynames.wr.usgs.gov/)을 참고했습니다. [제작 방법과 관측값의 범위](Tools/Catalog/README.md)를 확인하세요. 게임과 편집용 Blender 파일에 사용한 [Viking 표면 사진](https://maps.jpl.nasa.gov/tmaps/mars.html)은 Caltech/JPL/USGS 자료입니다. Courtesy NASA/JPL-Caltech. 사진에는 [JPL 이미지 이용 조건](https://www.jpl.nasa.gov/jpl-image-use-policy/)이 적용됩니다.
- **67P 혜성** — R. Gaskell, L. Jorda, C. Capanna, S. Hviid, P. Gutierrez. T. Barnes, T. Farnham, L. Jorda, M. Barthelemy, D. Fraga 편, [Shape Models of 67P/Churyumov-Gerasimenko V2.0](https://doi.org/10.26007/34vg-8s07), NASA Planetary Data System 및 ESA Planetary Science Archive, 2017. [SPC SHAP5 Cartesian Plate Model, CG_SPC_SHAP5_199K_CART](https://pdssbn.astro.umd.edu/holdings/ro-c-multi-5-67p-shape-v2.0/data/triplate/spc_lam_psi/shap5/cg_spc_shap5_199k_cart.lbl)의 중복 삼각형과 미사용 꼭짓점을 정리하고 메시를 단순화했습니다. [NASA Open Data의 자료 등록 정보](https://data.nasa.gov/dataset/shape-models-of-67p-churyumov-gerasimenko-v2-0)는 이 데이터 세트에 미국 공공 영역 표식을 명시합니다. [모형별 원자료와 제작 방법](Tools/Catalog/README.md)

## 글꼴과 개발 환경

- [Pretendard 1.3.9](https://github.com/orioncactus/pretendard) Regular·Medium·SemiBold. Copyright (c) 2021, Kil Hyung-jin. 예약 글꼴 이름은 Pretendard입니다. 글꼴을 재배포할 때 [SIL Open Font License 1.1 및 저작권 표시](Assets/HelioAtlas/Resources/Atlas/Fonts/LICENSE.txt)를 유지하세요.
- **Unity 3D URP 템플릿 17.0.12** — `com.unity.template.urp-blank` copyright © 2021 Unity Technologies ApS. 기본 씬, 렌더링 설정과 `Assets/TutorialInfo`의 안내 자료와 스크립트 등에는 [템플릿 고지](Licenses/Unity-Template.md)와 [Unity Companion License](Licenses/Unity-Companion.txt)가 적용됩니다.
- **Unity UI와 TextMesh Pro** — Unity UI Copyright © 2015-2020 Unity Technologies ApS. 글자 렌더링 리소스(`Assets/HelioAtlas/Resources/Atlas/Typesetting`)는 `com.unity.ugui` 2.0.0의 TMP Essential Resources에서 가져온 셰이더, 줄바꿈 규칙, 스타일 파일 등입니다. 같은 패키지의 `Assets/HelioAtlas/Resources/TMP Settings.asset`에서 기본 글꼴과 스프라이트 참조를 비우고 한글 줄바꿈을 설정했습니다. [Unity UI 고지](Licenses/Unity-UI.md)와 [Unity Companion License](Licenses/Unity-Companion.txt)를 함께 확인하세요.
- 나머지 [Unity 패키지](Packages/manifest.json)는 Package Manager에서 설치하며 각 패키지의 라이선스와 제3자 고지가 적용됩니다.
- [Unity용 .gitattributes](https://github.com/gitattributes/gitattributes/blob/master/Unity.gitattributes)는 [MIT 라이선스](Licenses/Gitattributes-MIT.txt), [Unity용 .gitignore](https://github.com/github/gitignore/blob/main/Unity.gitignore)는 [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)으로 제공됩니다.
