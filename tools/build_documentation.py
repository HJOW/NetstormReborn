#!/usr/bin/env python3
"""moddev의 Markdown 원문을 외부 의존성 없이 오프라인 HTML로 만든다."""
import argparse
import html
from pathlib import Path
import re
from urllib.parse import urlsplit, unquote
from html.parser import HTMLParser

ROOT = Path(__file__).resolve().parents[1]  # 저장소 밖 현재 디렉터리에 의존하지 않는 문서 루트다.
LANGUAGES = {"ko": "한국어", "en": "English", "ja": "日本語"}  # 같은 문서의 언어 이동 이름이다.


def inline(value):
    """문서가 사용하는 인라인 코드·강조·상대 링크만 HTML로 변환한다."""
    saved = []  # 코드 안의 강조 기호가 다시 해석되지 않도록 분리한다.

    def code(match):
        """인라인 코드의 HTML 특수문자를 보존한다."""
        saved.append("<code>" + html.escape(match[1]) + "</code>")
        return "\x00" + str(len(saved) - 1) + "\x00"

    value = re.sub(r"`([^`]+)`", code, value)
    value = html.escape(value, quote=False)

    def link(match):
        """로컬 Markdown 문서로 향하는 링크를 같은 HTML판으로 바꾼다."""
        target = match[2].replace(".md#", ".html#")
        if target.endswith(".md"):
            target = target[:-3] + ".html"
        if urlsplit(target).scheme not in ("", "https", "http"):
            raise ValueError("허용하지 않는 문서 링크: " + target)
        return '<a href="' + html.escape(target, quote=True) + '">' + match[1] + "</a>"

    value = re.sub(r"\[([^\]]+)\]\(([^)]+)\)", link, value)
    value = re.sub(r"\*\*(.+?)\*\*", r"<strong>\1</strong>", value)
    return re.sub(r"\x00(\d+)\x00", lambda m: saved[int(m[1])], value)


def render_markdown(source):
    """제목·문단·목록·표·코드·명시 앵커로 한정한 문서 문법을 렌더링한다."""
    output, paragraph, listing = [], [], None  # 블록 사이의 열린 문단/목록을 관리한다.
    lines = source.splitlines()
    index = 0  # 코드와 표가 여러 행을 소비하는 현재 행 번호다.

    def flush():
        """앞선 연속 문장을 한 문단으로 내보낸다."""
        if paragraph:
            output.append("<p>" + inline(" ".join(paragraph)) + "</p>")
            paragraph.clear()

    def close_list():
        """목록 종류가 바뀌거나 블록이 끝날 때 태그를 닫는다."""
        nonlocal listing
        if listing:
            output.append("</" + listing + ">")
            listing = None

    while index < len(lines):  # 모든 원문 행을 순서대로 처리하며 표와 코드는 내부에서 끝까지 읽는다.
        line = lines[index]
        index += 1
        if line.startswith("```"):
            flush()
            close_list()
            code_lines = []  # 코드 블록은 링크나 강조를 해석하지 않는다.
            # 닫는 울타리를 만날 때까지 코드 블록의 줄을 그대로 모은다.
            while index < len(lines) and not lines[index].startswith("```"):
                code_lines.append(lines[index])
                index += 1
            if index == len(lines):
                raise ValueError("닫히지 않은 코드 블록")
            index += 1
            output.append("<pre><code>" + html.escape("\n".join(code_lines)) + "</code></pre>")
        elif line.startswith("|"):
            flush()
            close_list()
            table = [line]
            # 세로줄로 시작하는 연속된 줄을 표의 행으로 모은다.
            while index < len(lines) and lines[index].startswith("|"):
                table.append(lines[index])
                index += 1
            output.append('<div class="table-scroll"><table>')
            for row_index, row in enumerate(table):  # 첫 행은 제목이며 구분선 행은 표시하지 않는다.
                cells = [cell.strip() for cell in row.strip().strip("|").split("|")]
                if all(re.fullmatch(r":?-+:?", cell) for cell in cells):
                    continue
                tag = "th" if row_index == 0 else "td"
                output.append("<tr>" + "".join("<" + tag + ">" + inline(cell) + "</" + tag + ">" for cell in cells) + "</tr>")
            output.append("</table></div>")
        elif re.fullmatch(r'<a id="[a-z0-9-]+"></a>', line):
            flush()
            close_list()
            output.append(line)
        elif match := re.match(r"^(#{1,6}) (.+)$", line):
            flush()
            close_list()
            level = str(len(match[1]))  # 원문의 제목 깊이를 그대로 유지한다.
            output.append("<h" + level + ">" + inline(match[2]) + "</h" + level + ">")
        elif match := re.match(r"^(?:- |(\d+)\. )(.+)$", line):
            flush()
            kind = "ol" if match[1] else "ul"  # 연속된 같은 종류의 목록만 한 태그로 묶는다.
            if kind != listing:
                close_list()
                output.append("<" + kind + ">")
                listing = kind
            output.append("<li>" + inline(match[2]) + "</li>")
        elif not line.strip():
            flush()
            close_list()
        else:
            close_list()
            paragraph.append(line)
    flush()
    close_list()
    return "\n".join(output)


def page(language, title, body, kind):
    """언어·본문 종류·상대 경로를 갖춘 독립 HTML 페이지를 만든다."""
    nav = ' · '.join('<a href="' + kind + '.' + lang + '.html" lang="' + lang + '">' + name + '</a>' for lang, name in LANGUAGES.items())
    labels = {"ko": ("튜토리얼", "API"), "en": ("Tutorial", "API"), "ja": ("チュートリアル", "API")}[language]  # 이동 버튼은 현재 언어로 표시한다.
    return '<!doctype html>\n<html lang="' + language + '"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>' + html.escape(title) + '</title><link rel="stylesheet" href="style.css"></head><body><header><a href="index.html">NetStorm 11.01</a><nav aria-label="Language">' + nav + '</nav><nav><a href="tutorial.' + language + '.html">' + labels[0] + '</a> · <a href="api.' + language + '.html">' + labels[1] + '</a></nav></header><main>' + body + '</main><footer>API 0.1.0 · 2026-12-26</footer></body></html>\n'


class Links(HTMLParser):
    """로컬 문서의 링크·그림·명시 앵커를 실제 파일과 대조한다."""

    def __init__(self):
        """페이지별 경로와 앵커를 빈 목록으로 시작한다."""
        super().__init__()
        self.targets = []  # href/src 속성의 상대 경로다.
        self.ids = set()  # 같은 페이지와 다른 페이지의 fragment 검사에 사용한다.

    def handle_starttag(self, tag, attrs):
        """HTML의 경로 속성과 id만 수집한다."""
        values = dict(attrs)  # 중복 id는 문서 작성 오류로 보고 즉시 거절한다.
        if "id" in values:
            if values["id"] in self.ids:
                raise ValueError("중복 앵커: " + values["id"])
            self.ids.add(values["id"])
        self.targets.extend(value for key, value in attrs if key in ("href", "src"))


def check_links(directory):
    """문서 세트 안의 모든 HTML 링크와 앵커를 오프라인 기준으로 확인한다."""
    pages = {}  # fragment를 가진 목적 HTML도 한 번만 파싱한다.
    for file in directory.rglob("*.html"):  # 하위 디렉터리의 HTML도 누락 없이 검사한다.
        parser = Links()
        parser.feed(file.read_text(encoding="utf8"))
        pages[file.resolve()] = parser
    count = 0  # 실제 존재를 검사한 로컬 참조 수다.
    for file, parser in pages.items():  # 외부 링크는 내려받지 않으며 로컬 자산만 확인한다.
        # 페이지의 링크 대상 중 로컬 참조의 실제 존재를 확인한다.
        for target in parser.targets:
            url = urlsplit(target)
            if url.scheme:
                continue
            path = (file.parent / unquote(url.path)).resolve() if url.path else file
            if not path.is_file():
                raise ValueError(str(file) + ": 없는 링크 " + target)
            if url.fragment and (path not in pages or unquote(url.fragment) not in pages[path].ids):
                raise ValueError(str(file) + ": 없는 앵커 " + target)
            count += 1
    return {"pages": len(pages), "localReferences": count}


def main():
    """현행 Markdown과 HTML의 재현 일치 또는 재생성을 수행한다."""
    parser = argparse.ArgumentParser(description=__doc__)  # 기본 동작은 작성된 HTML의 일치 검사다.
    parser.add_argument("--write", action="store_true")
    args = parser.parse_args()
    for source in sorted((ROOT / "moddev").glob("*.md")):  # 읽기 안내 README는 별도 색인이므로 변환하지 않는다.
        if source.name == "README.md":
            continue
        kind, language, _ = source.name.split(".")
        text = source.read_text(encoding="utf8")
        result = page(language, text.splitlines()[0].removeprefix("# "), render_markdown(text), kind)
        target = source.with_suffix(".html")
        if args.write:
            target.write_text(result, encoding="utf8", newline="\n")
        elif not target.exists() or target.read_text(encoding="utf8") != result:
            raise ValueError("HTML 재생성 필요: " + str(target))
    print(check_links(ROOT / "moddev"))
    if (ROOT / "helps").exists():
        print(check_links(ROOT / "helps"))


if __name__ == "__main__":
    main()
