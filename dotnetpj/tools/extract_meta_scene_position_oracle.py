"""현재 cpppj 메타 구역 슬롯 좌표 식을 관측기에서 쓸 수 있게 추출한다."""

import argparse
from pathlib import Path


def main() -> None:
    """원본 좌표 식을 지정 디렉터리에 UTF-8로 복사한다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output_directory", type=Path)
    args = parser.parse_args()
    source = Path(__file__).resolve().parents[2] / "cpppj/src/client/NativeMetaScene.cpp"
    text = source.read_text(encoding="utf-8")
    start = text.index("constexpr double fullCircle=")
    end = text.index("Put(record,0x88", start)
    args.output_directory.mkdir(parents=True, exist_ok=True)
    (args.output_directory / "position_portion.inc").write_text(text[start:end], encoding="utf-8", newline="\n")


if __name__ == "__main__":
    main()
