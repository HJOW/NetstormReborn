#!/usr/bin/env python3
"""격리된 실제 CPP 창에서 여섯 언어 팁·기술 지원·F1 도움말을 확인한다."""
import argparse
import json
import os
from pathlib import Path
import subprocess

# 제품과 자산을 찾는 저장소 루트이며 결과는 extracted에만 저장한다.
ROOT = Path(__file__).resolve().parents[1]


def main():
    """유한 프레임의 실제 표시 보고와 캡처를 남기고 자기 자식의 종료를 확인한다."""
    parser = argparse.ArgumentParser(description=__doc__)  # 명시 실행 파일/자산과 새 결과 경로다.
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--exe', type=Path, default=ROOT/'cpppj/build/bin/Release/Netstorm.exe')
    parser.add_argument('--game', type=Path, default=ROOT/'assets/game-data')
    args = parser.parse_args()  # 배포 사본도 같은 경계로 시험할 수 있다.
    output = args.output.resolve()  # 이전 결과와 실사용 저장 폴더를 덮지 않는다.
    if not output.is_relative_to(ROOT/'extracted') or output.exists():
        parser.error('존재하지 않는 extracted 하위 경로가 필요합니다')
    output.mkdir(parents=True)
    results = {}  # 실제 종료와 세 표시의 관측 결과다.
    for language in ('english', 'korean', 'japanese', 'german', 'french', 'spanish'):  # 언어마다 별도 사용자 폴더와 프로세스를 쓴다.
        folder = output/language; folder.mkdir()  # 사용자 설정/캡처는 이 폴더에만 남긴다.
        steps = [(20, 'script-command', 'Tell,Tips'), (40, 'report', 'tip'),
                 (41, 'snapshot', str(folder/'tip.bmp')), (60, 'script-command', 'Tell,Blank'),
                 (80, 'script-command', 'Tell,TechSupport'), (100, 'report', 'support'),
                 (101, 'snapshot', str(folder/'support.bmp')), (120, 'script-command', 'Tell,Blank'),
                 (140, 'key', 'f1'), (160, 'report', 'help'), (161, 'snapshot', str(folder/'help.bmp'))]  # 표시 링크는 클릭하지 않고 기존 도움말 창만 연다.
        plan = folder/'steps.tsv'; plan.write_text(''.join(f'{frame}\t{op}\t{arg}\n' for frame, op, arg in steps), encoding='utf-8')  # 실제 UI 큐에 넣는 순서다.
        settings = f'welcomeGiven=1;tellTips=0;tipNumber=0;autoDemo=0;intro=1;passedDiags=1;SCREENW=1024;SCREENH=768;currentLanguage={language}'  # 실사용 설정은 읽지 않는다.
        command = [str(args.exe.resolve()), '--run', str(args.game.resolve()), '--window', '--no-audio', '--frames', '180',
                   '--set', settings, '--ui-script', str(plan), '--ui-report', str(folder/'report.tsv')]  # 자연 타이머의 메뉴 표시만 관측한다.
        with (folder/'client.log').open('wb') as log:  # GUI 로그도 자기 결과 경로에만 기록한다.
            run = subprocess.run(command, cwd=ROOT, env=dict(os.environ, NETSTORM_USER_DATA=str(folder/'user')),
                                 stdout=log, stderr=log, timeout=75, creationflags=subprocess.CREATE_NO_WINDOW)  # 명령 도우미 콘솔은 숨긴다.
        report = (folder/'report.tsv').read_text(encoding='utf-8') if (folder/'report.tsv').exists() else ''  # 누락을 성공으로 바꾸지 않는다.
        sections = {}  # 요청한 보고 이름별로 실제 그려진 문자열만 고른다.
        current = ''  # 다음 frame 행이 올 때까지 같은 보고에 속한다.
        for line in report.splitlines():  # 전체 원시 보고는 별도 파일에 그대로 남긴다.
            if line.startswith('frame\t'):
                current = line.split('\t')[2]; sections[current] = []
            elif current and line.startswith(('raw_html_body\t', 'raw_help_body\t', 'raw_help_link\t')):
                sections[current].append(line)
        observed = {key: '\n'.join(sections.get(key, [])) for key in ('tip', 'support', 'help')}  # 성공 문구를 주입하지 않는 관측이다.
        results[language] = dict(exit=run.returncode, displays={key: bool(text) and 'netstormhq' not in text.lower() and ('HJOW' in text) == (key != 'tip') for key, text in observed.items()})  # CP1593부터 팁에는 지원 주소가 없다.
        (output/'result.json').write_text(json.dumps(results, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
        print(language, results[language], flush=True)
    return int(any(row['exit'] or not all(row['displays'].values()) for row in results.values()))


if __name__ == '__main__':
    raise SystemExit(main())
