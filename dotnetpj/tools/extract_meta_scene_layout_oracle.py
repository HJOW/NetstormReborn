"""현재 cpppj의 메타 구역 배치 함수를 관측기에서 쓸 수 있게 추출한다."""

import argparse
from pathlib import Path


def main() -> None:
    """저장소의 두 원문 구간을 지정 디렉터리에 UTF-8로 복사한다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output_directory", type=Path)
    args = parser.parse_args()
    source = Path(__file__).resolve().parents[2] / "cpppj/src/client/NativeMetaScene.cpp"
    text = source.read_text(encoding="utf-8")
    arithmetic = text[text.index("std::int32_t Add("):text.index("// 원격존1..50")]
    layout = text[text.index("struct Rings {"):text.index("// 원문new실패")]
    args.output_directory.mkdir(parents=True, exist_ok=True)
    (args.output_directory / "layout_portion.inc").write_text(arithmetic + layout, encoding="utf-8", newline="\n")


if __name__ == "__main__":
    main()
