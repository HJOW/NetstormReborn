// 사용: node elecpj/tools/root-challenge-periodic-oracle.mjs [CPP도구.exe]. 실제 CPP 관측만 fixture로 저장한다.
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import os from 'node:os';
import {execFileSync} from 'node:child_process';
import {fileURLToPath} from 'node:url';

// 도구/저장소/고정 fixture 위치와 창 없는 실제 CPP 검사 실행 파일이다.
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..'),repo=path.dirname(root),executable=path.resolve(process.argv[2]??path.join(root,'out/e1663-native-periodic/Release/root-periodic-oracle.exe')),fixture=path.join(root,'tests/fixtures/root-challenge-periodic-cpp-20261204.tsv');
// 전체 파일의 SHA-256을 기록해 같은 실행 입력/본문/출력을 추적한다.
const hash=(file)=>crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex');
// 실제 stdout만 저장하며 실패 실행의 부분 결과를 정상 fixture로 만들지 않는다.
const output=execFileSync(executable,[],{cwd:repo,windowsHide:true,maxBuffer:4*1024*1024,timeout:30000});
fs.writeFileSync(fixture,output);
// 원문 게임의 실행 관측과 구분하고 외부 clock 정규화 범위를 명시한다.
const metadata={cppCommit:execFileSync('git',['log','-1','--format=%H','--','cpppj/src/root/ChallengePeriodic.cpp'],{cwd:repo,encoding:'utf8',windowsHide:true}).trim(),sourceSha256:hash(path.join(repo,'cpppj/src/root/ChallengePeriodic.cpp')),probeSha256:hash(path.join(root,'tools/root-challenge-periodic-probe.cpp')),executableSha256:hash(executable),librarySha256:hash(path.join(repo,'cpppj/build/lib/Release/netstorm.lib')),fixtureSha256:hash(fixture),rows:output.toString('utf8').trimEnd().split(/\r?\n/u).length,host:os.hostname(),compiler:'MSVC 14.52.37025 x64 /std:c++20 /utf-8',normalization:'Tick의 활성 참가자+6c CRT clock4BYTE만 0. 나머지 CCh/공유 scratch 전체 BYTE와 난수 상태는 원본 출력 그대로.',note:'현재 CPP ChallengePeriodic 본문을 직접 호출한 관측. 게임/GUI/소켓 IO 없음. 원본 x86 실행 동일성으로 세지 않는다.'};
fs.writeFileSync(fixture.replace(/\.tsv$/u,'.json'),JSON.stringify(metadata,null,2)+'\n');
process.stdout.write(JSON.stringify({rows:metadata.rows,fixtureSha256:metadata.fixtureSha256})+'\n');
