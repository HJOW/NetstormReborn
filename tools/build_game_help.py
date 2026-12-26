#!/usr/bin/env python3
"""기존 도움말 설명과 원본 그림에서 세 언어 게임 도움말 HTML을 만든다."""
import argparse
import hashlib
import html
from html.parser import HTMLParser
import json
from pathlib import Path
import re
import subprocess

from build_documentation import check_links, render_markdown

ROOT = Path(__file__).resolve().parents[1]  # 도움말과 자료의 상대 경로 기준이다.
LANGUAGES = {"ko": "한국어", "en": "English", "ja": "日本語"}  # 언어 이동의 표시명이다.
SPELL_NAMES = {  # 기존 xlat에 없는 주문 이름은 영문 발음을 각 언어로 표시한다.
    "ko": {"Whirlwind": "훨윈드", "Twister": "트위스터", "Vortex": "볼텍스", "Graviton": "그래비톤", "Bombardment": "봄바드먼트", "Hydra": "하이드라", "Hydra Wave": "하이드라 웨이브", "Hydra Flood": "하이드라 플러드", "Thunder Strike": "썬더 스트라이크", "Thunderstorm": "썬더스톰"},
    "ja": {"Whirlwind": "ワールウィンド", "Twister": "ツイスター", "Vortex": "ヴォルテックス", "Graviton": "グラビトン", "Bombardment": "ボンバードメント", "Hydra": "ヒドラ", "Hydra Wave": "ヒドラウェーブ", "Hydra Flood": "ヒドラフラッド", "Thunder Strike": "サンダーストライク", "Thunderstorm": "サンダーストーム"},
}
LABELS = {  # 일반 사용자에게 표시할 카테고리와 입력 레이블이다.
    "ko": dict(title="유닛·건물·주문 도감", guide="플레이 안내", units="그림 도감", search="이름이나 설명 검색", categories=["사제와 주요 건물", "에너지와 수송", "사격", "공중 공격", "방어", "다리와 환경", "주문"], cost="비용", hp="최대 HP", range="사거리", note="표의 값은 11.01 기본 자료입니다. 미션·기술·현재 상태에 따라 생산 허용과 실제 값이 달라질 수 있습니다. 그림을 클릭하지 않아도 설명을 모두 읽을 수 있습니다. 주문은 일반 생산 유닛과 다릅니다.", source="설명은 기존 게임 도움말과 프로젝트 번역에서 가져왔습니다. 그림은 제공된 게임 자산의 도움말 프레임입니다.", top="맨 위로"),
    "en": dict(title="Illustrated units, structures and spells", guide="Playing guide", units="Illustrated reference", search="Search names or descriptions", categories=["Priest and key structures", "Energy and transport", "Ranged attack", "Air attack", "Defense", "Bridges and environment", "Spells"], cost="Cost", hp="Max HP", range="Range", note="Values are base 11.01 data. Missions, knowledge and current state can change availability and effective values. All descriptions are readable without clicking pictures. Spells are distinct from normal production units.", source="Descriptions use the existing game help and project translations. Pictures are help frames from the supplied game assets.", top="Back to top"),
    "ja": dict(title="ユニット・建物・呪文図鑑", guide="プレイガイド", units="図入りリファレンス", search="名前や説明で検索", categories=["司祭と主要建物", "エネルギーと輸送", "射撃", "空中攻撃", "防御", "橋と環境", "呪文"], cost="費用", hp="最大HP", range="射程", note="数値は11.01の基本資料です。ミッション・知識・現在の状態によって生産許可と実際の値は変わる場合があります。画像をクリックせずに説明を読めます。呪文は通常の生産ユニットとは異なります。", source="説明は既存ゲームのヘルプとプロジェクトの翻訳を利用しています。画像は提供されたゲーム資料のヘルプフレームです。", top="先頭へ"),
}


class Plain(HTMLParser):
    """게임의 HTML풍 본문에서 문단을 가진 일반 문자열을 얻는다."""

    def __init__(self):
        """참조를 일반 문자열로 바꾸는 출력 영역을 준비한다."""
        super().__init__(convert_charrefs=True)
        self.parts = []  # 태그를 재사용하지 않고 본문만 보유한다.

    def handle_starttag(self, tag, attrs):
        """문단 경계를 보존하고 게임 UI 전용 태그는 버린다."""
        if tag in ("p", "h2", "h3", "br"):
            self.parts.append("\n\n" if tag != "br" else "\n")

    def handle_data(self, data):
        """HTML 이스케이프하여 출력할 원문 데이터만 모은다."""
        self.parts.append(data)


def paragraphs(source):
    """허구 인용과 게임 내부 그림 명령을 제외하고 설명 문단만 추출한다."""
    source = re.sub(r"<q>.*?</q>", "", source, flags=re.I | re.S)
    source = re.sub(r"<![^>]*>|~\[[^]]*\]", "", source)
    reader = Plain()
    reader.feed(source)
    return [re.sub(r"\s+", " ", value).strip() for value in "".join(reader.parts).split("\n\n") if value.strip()]


def topics(source):
    """본문 앞의 빈 별칭 앵커를 같은 설명에 연결한다."""
    anchors = list(re.finditer(r'<a\s+name="([^"]+)"\s*>', source, flags=re.I))
    result, pending = {}, []  # 이름별 첫 유효 설명과 연속 별칭이다.
    for index, anchor in enumerate(anchors):  # 설명 앞의 빈 앵커도 다음 본문으로 이어 준다.
        pending.append(anchor[1].lower())
        end = anchors[index + 1].start() if index + 1 < len(anchors) else len(source)
        text = paragraphs(source[anchor.end():end])
        if text:
            for key in pending:  # 뒤쪽 중복 앵커가 첫 설명을 덮지 않게 한다.
                result.setdefault(key, text)
            pending.clear()
    return result


def translations(path):
    """기존 xlat 파일의 표시 이름을 원문 키에 연결한다."""
    source = path.read_text(encoding="utf-8-sig")
    return {key.strip().lower(): value.strip() for key, value in re.findall(r"^\*\*\*\s*\n(.*?)\n---\s*\n(.*?)\n===", source, flags=re.M | re.S)}


def page(language, kind, body):
    """독립 배포 가능한 언어별 도움말 외곽 HTML을 만든다."""
    labels = LABELS[language]  # 게임 구현 정보 대신 사용자가 읽을 제목을 쓴다.
    title = labels["guide"] if kind == "guide" else labels["title"]
    nav = " · ".join(f'<a href="{kind}.{lang}.html" lang="{lang}">{name}</a>' for lang, name in LANGUAGES.items())
    script = '<script src="search.js" defer></script>' if kind == "units" else ""
    return f'<!doctype html>\n<html lang="{language}"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>NetStorm 11.01 — {title}</title><link rel="stylesheet" href="style.css">{script}</head><body><header id="top"><a href="index.html">NetStorm 11.01</a><nav aria-label="Language">{nav}</nav><nav><a href="guide.{language}.html">{labels["guide"]}</a><a href="units.{language}.html">{labels["units"]}</a></nav></header><main>{body}</main><footer>{html.escape(labels["source"])} <a href="sources.json">Sources</a></footer></body></html>\n'


def unit_page(language, units):
    """각 대상의 그림·원문 설명·기본값을 검색 가능한 카드로 만든다."""
    labels = LABELS[language]
    groups = list(dict.fromkeys(unit["group"] for unit in units))  # 그림 추출 때의 카테고리 순서다.
    navigation = '<nav class="categories">' + "".join(f'<a href="#group-{group}">{labels["categories"][index]}</a>' for index, group in enumerate(groups)) + '</nav>'
    output = [f'<h1>{labels["title"]}</h1><p>{labels["note"]}</p>', navigation,
              f'<label class="search" for="unit-search">{labels["search"]}<br><input type="search" id="unit-search" autocomplete="off"></label><p id="result-count" role="status" aria-live="polite"></p>']
    for index, group in enumerate(groups):  # 세 언어에서 같은 그룹과 TYPE을 보여 준다.
        output.append(f'<section><h2 id="group-{group}">{labels["categories"][index]}</h2><div class="units">')
        for unit in units:  # 선택한 그룹의 모든 항목을 원문 순서대로 출력한다.
            if unit["group"] != group:
                continue
            name, image = unit["names"][language], unit["image"]  # 그림은 언어와 무관하게 같은 파일을 쓴다.
            stats = []
            for key in ("cost", "hp", "range"):  # 값 없는 항목과 주문 비용을 임의의0으로 보충하지 않는다.
                value = unit[key]
                if (key == "range" and group != "attack") or (key == "cost" and group in ("world", "spells")):
                    continue  # 영향 범위를 사격 거리로, 환경 객체의 값을 생산 비용으로 표시하지 않는다.
                if value is not None and value > 0 and (group != "spells" or key == "range"):
                    stats.append(labels[key] + ": " + str(value) + (" SP" if key == "cost" else ""))
            english = f'<p class="english">{html.escape(unit["name"])}</p>' if language != "en" else ""
            text = "".join("<p>" + html.escape(paragraph) + "</p>" for paragraph in unit["descriptions"][language])
            output.append(f'<article class="unit" id="{unit["key"].lower()}"><h3>{html.escape(name)}</h3>{english}<figure><img src="{image["file"]}" width="{image["width"]}" height="{image["height"]}" alt="{html.escape(name, quote=True)}" loading="lazy"></figure><p class="stats">{" · ".join(stats)}</p>{text}<a href="#top">{labels["top"]}</a></article>')
        output.append("</div></section>")
    return page(language, "units", "\n".join(output))


def main():
    """아카이브와 현행 번역을 대조해 HTML·그림·출처를 재생성한다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--write", action="store_true")  # 기본은 기존 산출물의 일치 검사다.
    args = parser.parse_args()
    if args.write:
        subprocess.run(["node", str(ROOT / "tools/export_help_assets.mjs")], cwd=ROOT, check=True)
    assets = json.loads((ROOT / "extracted/help-1583-assets.json").read_text(encoding="utf8"))
    files = {"ko": ROOT / "assets/lang/korean/d/help.korean", "ja": ROOT / "assets/lang/japanese/d/help.japanese"}  # 기존 번역의 단어와 설명을 유지한다.
    localized = {lang: file.read_text(encoding="utf-8-sig") for lang, file in files.items()}
    localized["en"] = assets["english"]
    descriptions = {lang: topics(text) for lang, text in localized.items()}  # 같은 원문 앵커를 세 언어에 대응한다.
    korean = {key.lower(): value for key, value in json.loads((ROOT / "assets/unit-names.korean.json").read_text(encoding="utf8")).items()}
    dictionaries = {"ko": translations(ROOT / "assets/lang/korean/xlat.korean"), "ja": translations(ROOT / "assets/lang/japanese/xlat.japanese")}  # 현재 게임 표시 이름을 따른다.
    units = assets["units"]
    for unit in units:  # 설명 누락을 영어 대체로 숨기지 않는다.
        key = unit["key"].lower() + "type"
        unit["descriptions"] = {lang: descriptions[lang][key] for lang in LANGUAGES}
        unit["names"] = {"en": unit["name"], "ko": korean.get(unit["name"].lower(), dictionaries["ko"].get(unit["name"].lower(), unit["name"])), "ja": dictionaries["ja"].get(unit["name"].lower(), unit["name"])}
        for language in ("ko", "ja"):  # 영문 이름도 카드의 보조 줄에 함께 표시해 게임 원문과 찾기 쉽게 한다.
            if unit["names"][language] == unit["name"]:
                unit["names"][language] = SPELL_NAMES[language].get(unit["name"], unit["name"])
        if unit["key"] == "growingRainBlocker":
            unit["names"]["ko"] = "아이스 타워(재생 중)"
    sources = {key: value for key, value in assets.items() if key not in ("english", "units")}  # 원본 영어 전문과 중간 픽셀은 Git에 더 복사하지 않는다.
    sources["localizedHelp"] = [{"file": str(path.relative_to(ROOT)).replace("\\", "/"), "sha256": hashlib.sha256(path.read_bytes()).hexdigest()} for path in files.values()]
    sources["images"] = [{"typeId": unit["typeId"], "key": unit["key"], **unit["image"]} for unit in units]
    outputs = {"sources.json": json.dumps(sources, ensure_ascii=False, indent=2) + "\n", "catalogue.json": json.dumps(units, ensure_ascii=False, indent=2) + "\n"}
    for language in LANGUAGES:  # 세 언어의 안내와 도감을 모두 만든다.
        guide = (ROOT / f"helps/guide.{language}.md").read_text(encoding="utf8")
        outputs[f"guide.{language}.html"] = page(language, "guide", render_markdown(guide))
        outputs[f"units.{language}.html"] = unit_page(language, units)
    for name, value in outputs.items():  # 생성 파일은 현재 원문에서만 갱신한다.
        target = ROOT / "helps" / name
        if args.write:
            target.write_text(value, encoding="utf8", newline="\n")
        elif not target.exists() or target.read_text(encoding="utf8") != value:
            raise ValueError("도움말 재생성 필요: " + str(target))
    print({"units": len(units), "languages": list(LANGUAGES), **check_links(ROOT / "helps")})


if __name__ == "__main__":
    main()
