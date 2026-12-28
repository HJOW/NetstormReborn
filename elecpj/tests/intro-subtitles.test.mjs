// 공통 자막의 프레임과 번역을 실제 배포 영상 및 소스 목록과 대조한다.
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import cues from '../../assets/intro-subtitles.json' with { type: 'json' };
import { SmackerDecoder } from '../src/platform/smacker-decoder.js';

// 각 구간은 첫 프레임을 포함하고 종료 프레임은 제외한다.
test('영어 인트로 공통 자막은 겹치지 않고 네 언어 모두 한두 줄이다', () => {
    const movie = new SmackerDecoder(readFileSync(new URL('../../cpppj/assets/MOVIE/englishintro2x.smk', import.meta.url)));
    assert.equal(movie.info.microsecondsPerFrame, 66660);
    assert.ok(cues.length > 0);
    let previousEnd = 0;
    // 건너뛴 무음 구간은 허용하되 프레임 역전과 빈 번역을 잡는다.
    for (const cue of cues) {
        assert.ok(Number.isInteger(cue.startFrame) && Number.isInteger(cue.endFrame));
        assert.ok(previousEnd <= cue.startFrame && cue.startFrame < cue.endFrame && cue.endFrame < movie.info.frameCount);
        previousEnd = cue.endFrame;
        // 네 언어 모두 화면당 두 줄 안에서 사람이 정한 줄바꿈을 쓴다.
        for (const language of ['korean', 'japanese', 'french', 'spanish']) {
            const lines = cue[language].split('\n');
            assert.ok(lines.length <= 2 && lines.every(line => line.trim().length > 0));
        }
    }
    assert.match(readFileSync(new URL('../source-package.list', import.meta.url), 'utf8'), /^file assets\/intro-subtitles\.json$/mu);
});
