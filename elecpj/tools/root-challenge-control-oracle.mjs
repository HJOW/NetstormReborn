// 사용: node elecpj/tools/root-challenge-control-oracle.mjs [CPP도구.exe]. 실제 제어 receiver 관측을 저장한다.
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import os from 'node:os';
import {execFileSync} from 'node:child_process';
import {fileURLToPath} from 'node:url';

// 현재 저장소/도구와 고정 fixture·관측 실행 파일의 위치다.
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..'),repo=path.dirname(root),executable=path.resolve(process.argv[2]??path.join(root,'out/e1664-native-control-final/Release/root-control-oracle.exe')),fixture=path.join(root,'tests/fixtures/root-challenge-control-cpp-20261204.tsv');
// 전체 파일의 해시로 원문/도구/출력 바이트를 추적한다.
const hash=(file)=>crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex');
// 실패 실행의 부분 출력은 정상 fixture로 저장하지 않는다.
const output=execFileSync(executable,[],{cwd:repo,windowsHide:true,maxBuffer:4*1024*1024,timeout:30000});
fs.writeFileSync(fixture,output);
// 현재 CPP 호출 관측이며 원본 x86 실행이나 실제 통신 완료로 세지 않는다.
const metadata={cppCommit:execFileSync('git',['log','-1','--format=%H','--','cpppj/src/root/ChallengeBattleControl.cpp'],{cwd:repo,encoding:'utf8',windowsHide:true}).trim(),sourceSha256:hash(path.join(repo,'cpppj/src/root/ChallengeBattleControl.cpp')),probeSha256:hash(path.join(root,'tools/root-challenge-control-probe.cpp')),executableSha256:hash(executable),librarySha256:hash(path.join(repo,'cpppj/build/lib/Release/netstorm.lib')),fixtureSha256:hash(fixture),rows:output.toString('utf8').trimEnd().split(/\r?\n/u).length,host:os.hostname(),compiler:'MSVC 14.52.37025 x64 /std:c++20 /utf-8',note:'실제 CPP 등록 receiver/전체 CCh·5000BYTE scratch·입력·로그의 무정규화 관측. 게임/GUI/소켓 IO 없음.'};
fs.writeFileSync(fixture.replace(/\.tsv$/u,'.json'),JSON.stringify(metadata,null,2)+'\n');
process.stdout.write(JSON.stringify({rows:metadata.rows,fixtureSha256:metadata.fixtureSha256})+'\n');
