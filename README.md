[![지구 저궤도 420km에서 본 대한해협의 일출과 한반도의 도시 불빛](Tools/Guide/Dawn.png)](Tools/Guide/Dawn.png)

<h1 align="center">HELIO ATLAS</h1>

<p align="center">
  <strong>태양에서 명왕성 너머까지, 시간의 흐름을 따라 태양계를 탐험하세요.</strong><br>
  NASA JPL의 천문 데이터를 바탕으로 33개 천체의 움직임을 실시간 3D로 재현합니다.<br>
  <strong>GPT-6.3 Astra</strong>를 활용해 만든 태양계 공전 시뮬레이션 과제입니다.
</p>

<p align="center">
  <img src="Tools/Guide/Unity.svg" alt="Unity 6000.0.85f2" height="22">
  <img src="Tools/Guide/URP.svg" alt="URP 17.0.4" height="22">
  <a href="LICENSE"><img src="Tools/Guide/GPL.svg" alt="코드 라이선스 GPL-3.0-only" height="22"></a>
</p>

<p align="center">
  <strong><a href="https://github.com/munsy0227/Helio-Atlas/releases/latest">실행판 다운로드</a></strong>　·　<a href="#시작하기">시작하기</a>　·　<a href="#조작법">조작법</a>　·　<a href="#기술과-성능">기술과 성능</a>　·　<a href="작업내용.md">작업 기록</a>
</p>

[![지구 확대 관측 화면. 왼쪽의 지구에서는 낮과 밤의 경계가 보이고 오른쪽에는 크기와 공전 주기가 표시된다.](Tools/Guide/Earth.png)](Tools/Guide/Earth.png)

<p align="center"><em>지구를 클릭하면 구름 아래로 낮과 밤의 경계가 드러납니다. 드래그해 반대편의 도시 불빛도 찾아보세요.</em></p>

<table>
  <tr>
    <td width="50%" align="center">
      <a href="Tools/Guide/Orbits.png"><img src="Tools/Guide/Orbits.png" alt="태양을 중심으로 펼쳐진 행성의 궤도와 이름표" width="100%"></a><br>
      <strong>태양계 전체 보기</strong><br><sub>한눈에 보는 행성의 위치와 공전 궤도</sub>
    </td>
    <td width="50%" align="center">
      <a href="Tools/Guide/Saturn.png"><img src="Tools/Guide/Saturn.png" alt="토성의 고리와 행성이 서로에게 드리운 그림자" width="100%"></a><br>
      <strong>토성의 고리</strong><br><sub>고리 사이의 틈과 행성에 드리운 그림자</sub>
    </td>
  </tr>
  <tr>
    <td width="50%" align="center">
      <a href="Tools/Guide/Quarter.png"><img src="Tools/Guide/Quarter.png" alt="지구 중심에서 바라본 상현달과 위상 정보" width="100%"></a><br>
      <strong>달의 위상</strong><br><sub>지구에서 바라본 상현달의 밝은 면과 어두운 면</sub>
    </td>
    <td width="50%" align="center">
      <a href="Tools/Guide/Catalog.png"><img src="Tools/Guide/Catalog.png" alt="실제 게임에서 렌더링한 천체 이미지로 구성된 선택 목록" width="100%"></a><br>
      <strong>천체 목록</strong><br><sub>태양과 행성부터 위성, 왜행성, 혜성까지</sub>
    </td>
  </tr>
</table>

<sub>전체 보기와 목록에 사용한 <a href="https://esahubble.org/images/heic1914b/">목성 영상</a> · NASA, ESA, A. Simon (Goddard Space Flight Center), and M.H. Wong (University of California, Berkeley) · <a href="https://creativecommons.org/licenses/by/4.0/">CC BY 4.0</a> · 재투영, 극지 보간 및 색 공간 변환. <a href="THIRD_PARTY_NOTICES.md">화면에 사용한 자료와 제작자</a></sub>

## 무엇을 관측할 수 있나요?

- **33개 천체와 두 천체대**를 탐색하세요. 태양과 8개 행성, 명왕성을 포함한 5개 왜행성, 달을 비롯한 17개 위성, 핼리와 67P 혜성을 선택할 수 있습니다. 소행성대와 카이퍼대는 입자로 분포를 표현했습니다.
- **2020년부터 2035년까지** 날짜와 시각을 고르세요. [NASA JPL Horizons](https://ssd.jpl.nasa.gov/horizons/)의 위치·속도 표를 게임에 담아 오프라인에서도 시간을 앞뒤로 돌릴 수 있습니다.
- **거리와 크기를 비교**해 보세요. 전체 보기에서 `R`을 누르면 천체를 쉽게 찾을 수 있는 관측용 축척과 실제 비율을 오갑니다. 두 모드 모두 실제 좌표로 일식과 월식을 계산합니다.

### 일식과 월식 다시 보기

`T`를 눌러 날짜 창을 열고 일식이나 월식 버튼을 선택하세요. 해당 시각에 멈춘 장면에서 배속을 **1분 / 초**로 맞춘 뒤 `Space`를 누르면 1초에 1분씩 그림자의 이동을 따라갈 수 있습니다.

| 관측 시각 · UTC | 관측 대상 | 눈여겨볼 장면 |
|---|---|---|
| 2024년 4월 8일 18시 17분 | 지구 · 일식 | 달의 작은 그림자가 북아메리카를 가로지릅니다. |
| 2022년 11월 8일 10시 59분 | 달 · 월식 | 달이 지구의 그림자 속으로 들어갑니다. |

## 시작하기

**바로 관측하려면** [최신 릴리스](https://github.com/munsy0227/Helio-Atlas/releases/latest)에서 운영체제에 맞는 파일을 받아 압축을 모두 푸세요. Windows에서는 `HelioAtlas.exe`를, Linux에서는 `./HelioAtlas.x86_64`를 실행하세요. Unity 설치 없이 오프라인으로 관측할 수 있습니다.

### Unity에서 프로젝트 열기

Unity Hub에서 **Unity 6000.0.85f2**를 설치하세요. 지도, 글꼴, 3D 모형은 [Git LFS](https://git-lfs.com/)로 관리합니다. Git과 Git LFS를 설치한 뒤 아래 명령으로 프로젝트를 복제하세요.

```bash
git lfs install
git clone https://github.com/munsy0227/Helio-Atlas.git HelioAtlas
cd HelioAtlas
git lfs pull
```

에셋이 포함된 `HelioAtlas_Source.zip`을 이미 받았다면 복제 과정은 건너뛰세요. 압축을 푼 뒤 `Assets`, `Packages`, `ProjectSettings`가 있는 폴더를 사용하면 됩니다.

1. Unity Hub에서 프로젝트 폴더를 기존 프로젝트로 추가합니다.
2. 패키지 설치와 임포트가 끝나면 **Helio Atlas → Open simulation**을 선택하고 **Play**를 누릅니다. 시작 씬은 [HelioAtlas.unity](Assets/Scenes/HelioAtlas.unity)입니다.
3. 일출을 감상하거나 클릭으로 건너뜁니다. 전체 보기에서 지구를 클릭하거나 `C`로 목록을 여세요.

**빌드**하려면 Unity Hub에서 대상 플랫폼의 빌드 지원 모듈을 설치하고 **Helio Atlas → Build Linux** 또는 **Build Windows**를 선택합니다. 완성된 x86-64 실행판은 `Builds`에 생성됩니다. 실행 중 네트워크 연결과 Blender는 필요하지 않습니다.

<details>
<summary>복제 후 지도나 폰트가 보이지 않을 때</summary>

Unity를 닫고 프로젝트 루트에서 아래 명령으로 LFS 파일을 다시 받은 뒤 무결성을 확인하세요.

```bash
git lfs pull
git lfs fsck
```

천문 데이터는 [Assets/StreamingAssets](Assets/StreamingAssets)에 들어 있습니다. **Helio Atlas → Verify simulation**으로 시뮬레이션을 검사할 수 있습니다.

</details>

## 조작법

| 하고 싶은 일 | 조작 |
|---|---|
| 천체 선택과 시점 이동 | 천체 또는 이름표 클릭 · `C` 목록 · 왼쪽 드래그로 회전 · 휠로 확대와 축소 |
| 시간 제어 | `Space` 재생과 정지 · `↑` `↓` 배속 · 하단 화살표로 재생 방향 선택 |
| 날짜와 시각 설정 | `T` 시간 창 · 예를 들어 `20240408181700` 입력 후 `Enter` |
| 달의 위상 관측 | 달을 선택하고 `M`으로 지구 중심 시점 전환 |
| 화면 정리 | `R` 축척 · `O` 궤도선 · `L` 이름표 · `F` 감상 모드 |
| 다시 보기와 도움말 | `I` 일출 재생 · `H` 안내 · `Esc` 창 닫기 또는 전체 보기 복귀 |

## 기술과 성능

Unity 6와 URP에서 지구의 대기와 구름을 통과하는 빛, 바다의 반사, 토성과 고리가 서로 드리우는 그림자를 셰이더로 계산합니다. 태양 원반이 가려지는 비율에 따라 반그림자가 달라집니다. 하드웨어 레이트레이싱은 필요하지 않습니다.

**설계 목표**는 각 프리셋의 대상 장치에서 초당 60프레임 이상입니다. 표의 측정값은 모두 **Linux · Vulkan · RTX 4070**에서 얻었습니다.

| 프리셋 | 목표 장치 | 해상도 | 표면 지도 상한 | RTX 4070 실측 P95 |
|---|---|---:|---:|---:|
| Performance | GTX 1050 2GB | 1920 × 1080 | 2K | 1.278 ms |
| High | GTX 1660 | 1920 × 1080 | 4K | 1.923 ms |
| Ultra | RTX 4070 | 2560 × 1440 | 8K | 3.074 ms |

이 표는 화성 위성 모형을 교체하기 전 Linux 빌드에서 측정한 기록입니다. 프레임 제한을 해제한 뒤 일출 등 7개 장면에서 프레임 간격의 95백분위를 구하고 그중 가장 큰 값을 적었습니다. **GTX 1050과 GTX 1660은 실측 전입니다.** Windows 빌드는 Linux의 Wine과 Direct3D 11로 실행을 확인했습니다. 실제 Windows PC에서의 성능은 아직 측정하지 않았습니다.

## 작업 기록

[**작업내용.md**](작업내용.md)에서 천체 목록, 일출 연출, 좌표 보간 오차, 플랫폼별 검증과 벤치마크 재현 절차를 확인할 수 있습니다.

[천문 데이터](Tools/Ephemeris/README.md) · [천체 모형](Tools/Catalog/README.md) · [표면 지도](Tools/Maps/README.md) · [대기와 구름](Tools/Weather/README.md)

### 포보스와 데이모스

[Blender 원본](Tools/Catalog/MarsMoons.blend)에서 두 위성의 지형을 편집할 수 있습니다. [생성 코드](Tools/Catalog/mars_moons.py)는 JPL의 세 반축과 IAU·USGS의 주요 충돌구 위치와 지름을 바탕으로 지형을 만듭니다. 충돌구의 깊이와 작은 굴곡은 관측을 돕기 위해 추정했습니다.

## 라이선스

Helio Atlas에서 직접 작성한 게임 코드, 셰이더, 제작 도구와 직접 제작한 포보스·데이모스 메시 및 주변광 차폐 표에는 **GNU General Public License 버전 3**만 적용됩니다. SPDX 식별자는 [`GPL-3.0-only`](LICENSE)입니다.

Unity 템플릿과 TextMesh Pro 리소스, Pretendard, HYG 별 자료 및 외부 천체 지도와 모형은 각 출처의 조건을 따릅니다. [제3자 저작권 및 이용 조건](THIRD_PARTY_NOTICES.md)에서 원자료와 가공 내역, 재배포 조건을 확인하세요.
