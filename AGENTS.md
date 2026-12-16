# Helio Atlas 개발 안내

- 이 프로젝트의 지식 문서는 `.ai/KNOWLEDGE.md`다. 변경 전 현재 프로젝트와 대조하고 동작이나 데이터 계약이 달라지면 함께 갱신한다.
- Unity 6000.0.85f2, URP 17.0.4, 새 Input System과 TextMesh Pro를 사용한다. C#과 HLSL은 Allman 형식으로 작성한다.
- 실행 중인 에디터에 저장하지 않은 변경이 있으면 유지한다. 배치 빌드는 같은 프로젝트를 두 번 열지 말고 별도 복사본에서 검증할 수 있다.
- 좌표와 시간 변경 시 `Helio Atlas → Verify simulation` 및 `Tools/Ephemeris/README.md`의 비교 검증을 실행한다. 화면은 Linux 플레이어에서 직접 점검하고 Windows 및 GTX 1050의 실측 여부를 명시한다.
- 외부 자료의 출처와 이용 조건은 `Tools` 아래 자료별 문서에 유지한다. 관측 자료와 추정 표현의 차이를 보존한다.
