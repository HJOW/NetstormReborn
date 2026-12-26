# NetStorm 11.01 모드 개발 문서

브라우저에서 [index.html](index.html)을 열면 오프라인으로 읽을 수 있습니다. API 버전은 **0.1.0**, 패키지 형식은 **1**입니다. 게임 버전 11.01과 다릅니다.

| 언어 | 튜토리얼 | API |
| --- | --- | --- |
| 한국어 | [Markdown](tutorial.ko.md) / [HTML](tutorial.ko.html) | [Markdown](api.ko.md) / [HTML](api.ko.html) |
| English | [Markdown](tutorial.en.md) / [HTML](tutorial.en.html) | [Markdown](api.en.md) / [HTML](api.en.html) |
| 日本語 | [Markdown](tutorial.ja.md) / [HTML](tutorial.ja.html) | [Markdown](api.ja.md) / [HTML](api.ja.html) |

`examples/`의 패키지는 그대로 가져올 수 있으며, `source/`에는 같은 JavaScript 원문이 있습니다. `reference/`는 공개 계약과 manifest 스키마의 사본입니다. 문서 사이의 링크는 이 디렉터리 전체를 복사해도 유지됩니다. Node.js나 웹 서버는 문서를 읽거나 게임에서 모드를 실행하는 데 필요하지 않습니다.

수정할 때는 md판을 먼저 고치고 저장소 루트에서 `python tools/build_documentation.py --write`로 html판을 갱신합니다. 인자 없이 실행하면 재현 일치와 링크를 검사합니다. 이 도구는 제한된 Markdown 문법을 사용합니다(제목, 문단, 목록, 표, 코드, 명시 앵커, 인라인 강조와 링크).
