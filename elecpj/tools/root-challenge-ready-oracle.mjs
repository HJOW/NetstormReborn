// 사용: node elecpj/tools/root-challenge-ready-oracle.mjs [CPP도구.exe]. 실제 준비 receiver 관측을 저장한다.
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import os from 'node:os';
import {execFileSync} from 'node:child_process';
import {fileURLToPath} from 'node:url';

// 현재 저장소/검사 실행 파일과 고정 fixture 위치다.
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..'),repo=path.dirname(root),executable=path.resolve(process.argv[2]??path.join(root,'out/e1667-native-ready/Release/root-ready-oracle.exe')),fixture=path.join(root,'tests/fixtures/root-challenge-ready-cpp-20261204.tsv');
// 출처/도구/관측 전체 바이트의 SHA-256을 기록한다.
const hash=(file)=>crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex');
// 실패 실행의 부분 결과는 기대값으로 저장하지 않는다.
const output=execFileSync(executable,[],{cwd:repo,windowsHide:true,maxBuffer:4*1024*1024,timeout:30000});
fs.writeFileSync(fixture,output);
// 실제 원본 x86/소켓 전투 관측과 구별하는 현재 CPP 호출 근거다.
const metadata={cppCommit:execFileSync('git',['log','-1','--format=%H','--','cpppj/src/root/ChallengeReady.cpp'],{cwd:repo,encoding:'utf8',windowsHide:true}).trim(),sourceSha256:hash(path.join(repo,'cpppj/src/root/ChallengeReady.cpp')),probeSha256:hash(path.join(root,'tools/root-challenge-ready-probe.cpp')),executableSha256:hash(executable),librarySha256:hash(path.join(repo,'cpppj/build/lib/Release/netstorm.lib')),fixtureSha256:hash(fixture),rows:output.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).length,host:os.hostname(),compiler:'MSVC 14.52.37025 x64 /std:c++20 /utf-8',note:'준비 본문의 직접 처리14사례 CCh/scratch/입력/로그 무정규화. 실제 StartBattle/SailOut 선택은 후속 통합. 게임/GUI/소켓 IO 없음.'};
fs.writeFileSync(fixture.replace(/\.tsv$/u,'.json'),JSON.stringify(metadata,null,2)+'\n');
process.stdout.write(JSON.stringify({rows:metadata.rows,fixtureSha256:metadata.fixtureSha256})+'\n');
