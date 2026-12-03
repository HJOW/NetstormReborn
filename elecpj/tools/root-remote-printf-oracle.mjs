// 사용: node elecpj/tools/root-remote-printf-oracle.mjs [CPP도구.exe]. 실제 TCP 채팅24사례를 관측한다.
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import os from 'node:os';
import {execFileSync} from 'node:child_process';
import {fileURLToPath} from 'node:url';
// 같은 체크아웃의 실행 파일/고정 관측 경로다.
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..'),repo=path.dirname(root),executable=path.resolve(process.argv[2]??path.join(root,'out/e1684-native-remote-printf/Release/root-remote-printf-oracle.exe')),fixture=path.join(root,'tests/fixtures/root-remote-printf-cpp-20261204.tsv');
// 전체 바이트 해시로 관측 출처를 추적한다.
const hash=(file)=>crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex');
// 실패 출력은 fixture로 저장하지 않으며 실제 로컬 TCP만 사용한다.
const output=execFileSync(executable,[],{cwd:repo,windowsHide:true,maxBuffer:8*1024*1024,timeout:60000});
fs.writeFileSync(fixture,output);
// 작성 필드는 독립 계산하며 OS CRT clock 두 현재 DWORD만 실제 환경 입력으로 빌린다.
const sources=['RemoteCommand.h','RemoteCommandSession.cpp','SocketDevice.cpp'],metadata={cppCommit:execFileSync('git',['log','-1','--format=%H','--','cpppj/src/root/RemoteCommandSession.cpp'],{cwd:repo,encoding:'utf8',windowsHide:true}).trim(),sourceSha256:Object.fromEntries(sources.map((name)=>[name,hash(path.join(repo,'cpppj/src/root',name))])),probeSha256:hash(path.join(root,'tools/root-remote-printf-probe.cpp')),executableSha256:hash(executable),librarySha256:hash(path.join(repo,'cpppj/build/lib/Release/netstorm.lib')),fixtureSha256:hash(fixture),rows:output.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).length,host:os.hostname(),compiler:'MSVC 14.52.37025 x64 /std:c++20 /utf-8',note:'실제 CPP RemoteCommandSession.Printf/CRT24복합서식·IEEE 경계260개. 전체 실제 출력 BYTE/길이/범위 실패. 좁은 문자열·정수 폭/기수·float 이진 반올림·지수/hexfloat·포인터/NULL·1024지역 경계. 제품 결과 정규화 없음. 소켓/게임/GUI 없음.'};
fs.writeFileSync(fixture.replace(/\.tsv$/u,'.json'),JSON.stringify(metadata,null,2)+'\n');process.stdout.write(JSON.stringify({rows:metadata.rows,fixtureSha256:metadata.fixtureSha256})+'\n');
