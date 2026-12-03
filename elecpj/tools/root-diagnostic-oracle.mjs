// 사용: node elecpj/tools/root-diagnostic-oracle.mjs [CPP도구.exe]. 실제 Root 진단32사례를 관측한다.
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import os from 'node:os';
import {execFileSync} from 'node:child_process';
import {fileURLToPath} from 'node:url';
// 같은 체크아웃의 실행 파일/고정 관측 경로다.
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..'),repo=path.dirname(root),executable=path.resolve(process.argv[2]??path.join(root,'out/e1687-native-diagnostic/Release/root-diagnostic-oracle.exe')),fixture=path.join(root,'tests/fixtures/root-diagnostic-cpp-20261204.tsv');
// 전체 바이트 해시로 관측 출처를 추적한다.
const hash=(file)=>crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex');
// 실패 출력은 fixture로 저장하지 않으며 실제 로컬 TCP만 사용한다.
const output=execFileSync(executable,[],{cwd:repo,windowsHide:true,maxBuffer:8*1024*1024,timeout:60000});
fs.writeFileSync(fixture,output);
// 실제 TCP/두 정지 시계 캡처·현재 번호표와 전체 상태의 관측 출처를 고정한다.
const sources=['RootDiagnostic.cpp','RootControl.cpp','RootControl.h','Clock.cpp','TransceiverTransport.cpp','TransceiverSend.cpp','SocketDevice.cpp'],metadata={cppCommit:execFileSync('git',['log','-1','--format=%H','--','cpppj/src/root/RootDiagnostic.cpp'],{cwd:repo,encoding:'utf8',windowsHide:true}).trim(),sourceSha256:Object.fromEntries(sources.map((name)=>[name,hash(path.join(repo,'cpppj/src/root',name))])),probeSha256:hash(path.join(root,'tools/root-diagnostic-probe.cpp')),executableSha256:hash(executable),librarySha256:hash(path.join(repo,'cpppj/build/lib/Release/netstorm.lib')),fixtureSha256:hash(fixture),rows:output.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).length,host:os.hostname(),compiler:'MSVC 14.52.37025 x64 /std:c++20 /utf-8',note:'실제 Root 진단32사례. 현재 모든 번호표/카운터/입력/로그·TCP2peer EOF와 역방향TCP개시. 실제 Clock의 정지 상태123.5/125.75를 빌려 두 캡처 순서를 검사한다. source 캐시 주소는 명시127.0.0.1:6799이고 OS소켓은 실제별도포트다. 미작성 reply+8 DWORD만 host입력. 게임/GUI/외부 도메인 없음.'};
fs.writeFileSync(fixture.replace(/\.tsv$/u,'.json'),JSON.stringify(metadata,null,2)+'\n');process.stdout.write(JSON.stringify({rows:metadata.rows,fixtureSha256:metadata.fixtureSha256})+'\n');
