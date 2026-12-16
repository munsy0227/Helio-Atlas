# 천체 지도 재생성

게임은 `Assets/HelioAtlas/Resources/Atlas/Maps`의 완성된 지도 42개를 사용합니다. 게임 실행·빌드 시 원본을 내려받을 필요가 없습니다. 지도를 재생성하려면 Linux에서 C++17 컴파일러, pkg-config, libvips 개발 파일과 CLI, Bash, curl, sha256sum을 준비합니다. 검증한 libvips는 8.19.0입니다.

기본 지도 38개 외에 네 개는 별도 작업이 필요합니다. [수성·화성 표고](Relief/README.md), [허블 목성](Jupiter/README.md), [토성 고리](../Catalog/Rings/README.md)의 재현 절차를 따릅니다. 고리는 생성한 `ring_cassini.png`를 `ring.png`로 저장합니다. 각 지도의 최종 경로는 `Assets/HelioAtlas/Resources/Atlas/Maps`입니다.

프로젝트 루트에서 다음 명령을 실행합니다. 임시 디렉터리에 원본 약 1.7GiB와 중간 파일을 보관합니다. 재생성은 해당 지도를 덮어쓰므로 커스텀 지도를 수정한 경우 먼저 백업하세요.

```bash
stage="$(mktemp -d)"
tools=Tools/Maps
output=Assets/HelioAtlas/Resources/Atlas/Maps
bash "$tools/fetch.sh" "$stage"
bash "$tools/pack_major.sh" "$stage"
c++ -std=c++17 -O3 "$tools/bake_surfaces.cpp" -o "$stage/bake" $(pkg-config --cflags --libs vips-cpp)
"$stage/bake" "$stage/sources" "$output"
bash "$tools/verify.sh"
```

`sources.tsv`는 재현에 필요한 기본 지도용 원본 36개와 각 SHA-256을 담고 있습니다. 원본이 바뀌면 내려받기를 중단하고 게시 기관의 버전과 라이선스를 다시 확인합니다. 원저작자와 처리 방식은 [Credits.md](Credits.md)에 기록했습니다.

## 렌더링 규약

| 지도 | 해석 |
| --- | --- |
| `b0.jpg`~`b32.jpg` | sRGB. 2:1 경위도 투영, 북쪽 V=1. 경도는 U가 커질수록 동쪽으로 증가. U 반복, V 고정 |
| `night.jpg`, `stars.jpg` | sRGB. 지구 야간과 은하수 |
| `clouds.jpg`, `ocean.png` | 선형 R. 지구 구름 농도와 수면 마스크. 밝을수록 농도가 높거나 수면에 가까움 |
| `normal.png` | 지구 접선 공간 법선. Unity Normal Map으로 가져오기 |
| `height14.png` | 선형 R. 달의 반지름 1,737.4 km에서 상대 높이. 16비트 원 표본은 `(R × 65535 − 32768) / 2000` km |
| `height1.png`, `height4.png` | 선형 R16. 수성과 화성의 고도를 `(R × 65535 − 32768) / 1000` km로 복원. 표면과 맞추기 위해 표고 표본 위치의 U에서 각각 2/8192, 1/8192를 뺌 |
| `ring.png` | sRGB 색과 선형 알파. U=0~1은 토성 중심에서 69,300~141,000 km. V=0.5 |

달의 지도 보간은 봉우리·골짜기의 최댓값과 최솟값을 원본과 조금 다르게 만들 수 있습니다. 토성에서는 행성의 편평률을 고려해 적도 반지름 단위의 메시 좌표를 평균 반지름 단위로 환산합니다.
