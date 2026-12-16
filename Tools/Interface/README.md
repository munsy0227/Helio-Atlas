# 천체 목록 이미지

게임의 관측용 카메라로 33개 천체를 차례로 촬영해 목록에 사용한다. 정적 UI에서는 별도 3D 카메라를 구동하지 않는다. 지도의 저작자와 이용 조건은 [표면 자료](../Maps/Credits.md) 및 [목성 자료](../Maps/Jupiter/README.md)에 있다.

1. 프로젝트의 `HelioAtlas.Editor.BuildAtlas.Review`를 배치 실행해 검증판을 만든다.
2. 1920×1080 창에서 `--portraits` 인수로 검증판을 실행한다. 2026년 12월 16일 12시 UTC에 시각을 고정하고 다른 천체와 인터페이스를 끈 다음 각 천체의 렌더를 축소한다.
3. 실행 폴더의 `ReviewFrames/Portraits.png`를 확인한 뒤 `Assets/HelioAtlas/Resources/Atlas/UI/Portraits.png`에 반영한다. 기존 meta를 유지한다.

아래쪽 왼쪽부터 ID 순서로 한 행에 6개씩 배치한다. 전체 768×768, 각 칸 128×128이다. 작은 혜성 두 개는 어두워서 목록 이미지에서 밝기를 1.46배로 조정한다. 다른 조작 기호는 `icons.py`에 들어 있는 독자 도형을 librsvg로 래스터화한다.
