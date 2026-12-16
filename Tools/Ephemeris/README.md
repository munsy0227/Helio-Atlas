# Helio Atlas 천문 위치 자료

게임은 `Assets/StreamingAssets/Ephemeris/horizons.bin`을 한 번 읽는다. 인터넷 연결, Python 또는 별도 천문 라이브러리 없이 동작한다. 태양은 좌표 원점이며 나머지 32개 천체의 원본 위치와 속도는 [NASA/JPL Horizons](https://ssd.jpl.nasa.gov/horizons/)에서 가져왔다.

## 시각과 좌표

- 2020년 1월 1일 00시 UTC부터 2036년 1월 1일 00시 UTC까지 제공한다. 마지막 값은 2035년 끝까지 보간하는 데 쓴다.
- 기준면은 J2000.0 황도면이다. 단위는 위치 km, 속도 km/s다. 광행시간과 광행차를 적용하지 않은 같은 시각의 기하학적 위치다. 지상에서 보이는 겉보기 위치와 차이가 있다.
- 원본은 [Horizons 벡터 표](https://ssd-api.jpl.nasa.gov/doc/horizons.html)의 `TIME_TYPE=UT`, `VEC_CORR=NONE`, `VEC_TABLE=2` 결과다. 위성은 모행성 중심, 그 외의 천체는 태양 중심이다. 실행 시 위성의 위치에 모행성의 태양 중심 위치를 더한다.
- 태양계의 실제 미래 위치에는 궤도 해의 오차가 있다. 이후 천체 관측, 혜성의 분출, 윤초 확정 등으로 [Horizons 예측](https://ssd.jpl.nasa.gov/horizons/manual.html)이 달라질 수 있다. 검증 오차는 동일한 시기에 받은 Horizons 자료와의 보간 차이를 뜻한다.

## 저장 구조와 보간

헤더와 각 천체별 표를 리틀 엔디언으로 저장한다. 헤더는 8바이트 식별자 `HELIOV01`, 전체 일수, 천체 표 개수로 구성한다. 각 표에는 천체 ID, 모천체 ID, 표본 간격(시간), 표본 수를 기록한다. 정수는 32비트, 각 표본의 x y z vx vy vz는 64비트 부동소수점 수다. 천체별 간격과 궤도 해 버전, 파일의 SHA-256을 `sources.json`에서 확인할 수 있다.

각 구간의 양쪽 끝과 그 바깥의 두 점씩, 총 여섯 위치와 속도를 이용해 에르미트 보간을 한다. 시작 전과 끝 이후에 두 표본씩 더 저장해 양 끝에서도 같은 수식을 쓴다. 프레임 간 위치를 누적하지 않아 시간 배속과 재생 방향을 바꿔도 같은 시각의 위치는 같다.

## 검증

프로젝트 루트에서 Unity 6에 포함된 Mono로 실제 런타임 코드를 검증할 수 있다. 실행 중인 에디터에 영향을 주지 않는다.

```sh
U="$HOME/Unity/Hub/Editor/6000.0.85f2/Editor/Data"
M="$U/MonoBleedingEdge"
mkdir -p Temp
"$M/bin/mono" "$M/lib/mono/4.5/csc.exe" -nologo -optimize+ \
  -out:Temp/VerifyEphemeris.exe -r:"$U/Managed/UnityEngine/UnityEngine.CoreModule.dll" \
  Assets/HelioAtlas/Scripts/Ephemeris.cs Tools/Ephemeris/Verify.cs
MONO_PATH="$U/Managed/UnityEngine" "$M/bin/mono" Temp/VerifyEphemeris.exe \
  Assets/StreamingAssets/Ephemeris/horizons.bin Tools/Ephemeris/oracle.csv
```

`oracle.csv`는 태양 중심으로 다시 요청한 천체별 검증 자료다. 시작·종료 시각, 경계 근처 두 시각, 월식·일식 주변 세 시각, 난수 시드가 고정된 임의 시각 17개, 관측 기간에 걸쳐 분산된 257개 시각을 비교한다. 별도로 표본 시각의 위치 복원, 속도 일치, 시간 역재생, 범위 제한도 검사한다.

2026년 12월 16일에 받은 표는 33,248,880바이트다. 보간용 여분을 제외한 692,546개 표본의 위치와 5,451개 시점의 속도, 역재생 3,300회 및 범위 제한 66회를 확인했다. 태양 중심 좌표 8,992개 중 8,896개가 표본 사이의 시각이다. 전체 비교에서 위치 오차의 RMS는 1.068 m였고 가장 큰 차이는 유로파에서 11.229 m였다.

게임에서 그림자를 확인할 때는 실제 위치를 기준으로 다음 시각을 선택한다. 축과 중심 사이의 수직거리는 검증 자료의 태양·지구·달 중심 좌표에서 구했다.

| 시각(UTC) | 현상 | 그림자 중심축과 대상 천체 중심 사이 거리 |
|---|---|---:|
| 2022-11-08 10:59 | 달이 지구의 그림자에 들어가는 월식 | 1,644 km |
| 2024-04-08 18:17 | 달이 지구에 그림자를 드리우는 일식 | 2,193 km |
| 2026-08-12 17:46 | 달이 지구에 그림자를 드리우는 일식 | 5,723 km |

## 원본 갱신

Python 3.10 이상 표준 라이브러리로 재생성할 수 있다. 기존과 다른 궤도 해를 받을 수 있으므로 갱신할 때마다 검증을 반복한다. 원본 응답을 저장할 새 빈 디렉터리를 지정한다.

```sh
python3 Tools/Ephemeris/horizons.py --cache Temp/HorizonsCache
```

[JPL API 사용 규칙](https://ssd-api.jpl.nasa.gov/doc/index.php)에 따라 요청을 직렬로 보낸다. 중단된 갱신은 동일한 캐시를 지정하면 이어받는다. 완료되면 게임용 파일과 도구 폴더의 출처 및 비교용 좌표가 함께 교체된다. 운영 중인 플레이어를 종료한 뒤 갱신한다.
