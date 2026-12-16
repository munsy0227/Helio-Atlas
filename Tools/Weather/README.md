# 저궤도 구름의 입체 질감

인트로용 구름의 내부와 가장자리에 사용할 3차원 합성 자료입니다. 외부 이미지나 관측 영상을 사용하지 않습니다. C++17 표준 라이브러리만으로 생성합니다.

```bash
stage="$(mktemp -d)"
c++ -std=c++17 -O3 -ffp-contract=off Tools/Weather/bake.cpp -o "$stage/bake"
"$stage/bake" "$stage/cloud128.rg8"
sha256sum "$stage/cloud128.rg8"
```

출력은 헤더 없이 128 × 128 × 128 복셀, 4,194,304바이트입니다. X, Y, Z 순으로 좌표가 증가하고 복셀마다 R과 G가 한 바이트씩 들어갑니다. Unity `Texture3D`에 선형 `TextureFormat.RG16`으로 읽어 세 축 모두 반복하고 선형 보간합니다. 180~300km 주기에서 220km를 시작값으로 잡으면 복셀 간격은 약 1.72km입니다.

| 채널 | 구성 | 평균 | 표준 편차 |
| --- | --- | --- | --- |
| R | 3·6·12·24·48주기의 Perlin에 6·12·24주기의 역거리 Worley를 결합한 구름 덩어리 | 0.518 | 0.189 |
| G | 9·18·36주기의 역거리 Worley를 겹친 가장자리 세부 구조 | 0.526 | 0.178 |

아래는 구름층 아래부터 위까지의 상대 높이 `h`와 기상 지도 피복률 `coverage`가 0~1일 때의 예시입니다. 작은 구름을 강조할 때 G만 약 2.7배 높은 주파수에서 한 번 더 읽을 수 있습니다.

```hlsl
float shape = saturate((rg.r - .82 + .62 * coverage - .18 * (1 - rg.g)) * 3.4);
float profile = smoothstep(.015, .16, h) * (1 - smoothstep(.48, 1, h));
float density = shape * profile * smoothstep(.02, .14, coverage);
```

생성 중에 좌표를 정수 주기만큼 옮긴 512쌍의 일치 여부를 검사합니다. 복셀 중심을 사용하므로 이음선 양쪽은 한 복셀만큼 떨어져 있습니다. 경계에서 측정한 평균 변화량은 내부 변화량의 1.02~1.11배입니다. GCC와 Clang으로 생성한 두 파일이 일치했습니다.

SHA-256 `26d301faa9149095392aca2d6d760cfcadfaa59af02e38a06a0e06d21f65c519`
