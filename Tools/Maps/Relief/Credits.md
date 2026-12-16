# Helio Atlas 수성·화성 표고 자료

관측 지형에 맞춰 태양광의 입사각과 표면의 음영을 계산하기 위한 자료입니다. 표고 1m가 저장 단위입니다. 실제 관측 정밀도는 천체와 지역, 원자료의 해상도에 따라 다릅니다.

## 수성

[Mercury MESSENGER Global DEM 665m](https://astrogeology.usgs.gov/search/map/mercury_messenger_global_dem_665m) · USGS Astrogeology Science Center, Kris Becker, NASA, Arizona State University, Johns Hopkins Applied Physics Laboratory, Carnegie Institution for Science. 2016년 10월판 MSGR_DEM_USG_SC_I_V02.

MESSENGER 탐사선의 MDIS 관측 영상으로 제작한 표고 모형을 사용했습니다. 원자료는 경위도 1도마다 64개 지점을 표본으로 삼고 반지름 2,439.4km를 기준으로 높이를 나타냅니다. [Becker 외, First Global Digital Elevation Model of Mercury](https://www.hou.usra.edu/meetings/lpsc2016/pdf/2959.pdf)에서 제작 과정을 확인할 수 있습니다.

## 화성

[Mars Global Surveyor MOLA, Mission Experiment Gridded Data Records](https://pds-geosciences.wustl.edu/missions/mgs/megdr.html) · David E. Smith, Madison N. Hughes, Goddard Space Flight Center MOLA Team, Washington University in St. Louis, NASA Planetary Data System. [자료 묶음 DOI 10.17189/1z1b-kv84](https://doi.org/10.17189/1z1b-kv84).

레이저 고도계 관측에서 화성의 등중력 퍼텐셜 기준면인 아레오이드의 반지름을 뺀 높이입니다. [제품 설명서](https://pds-geosciences.wustl.edu/mgs/urn-nasa-pds-mgs_mola_topography_derived/meg032/megt90n000fb.xml)의 도당 32표본 지형 자료를 사용했습니다.

## 처리와 이용 범위

두 격자를 8,192 × 4,096으로 축소하고 중앙 경도를 0도로 옮겨 부호 없는 16비트 PNG로 저장했습니다. 영상의 음영은 시각화를 위해 조절할 수 있습니다. 원자료가 포함하지 않는 지형을 실측한 것처럼 해석하지 마세요.

[USGS 저작권·출처 정책](https://www.usgs.gov/information-policies-and-instructions/copyrights-and-credits)과 [NASA 미디어 이용 안내](https://www.nasa.gov/nasa-brand-center/images-and-media/)에 따라 원자료의 기관과 저작자를 표시합니다. NASA와 USGS는 이 프로젝트를 후원하거나 보증하지 않습니다.
