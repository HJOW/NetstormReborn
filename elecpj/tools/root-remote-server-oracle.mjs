// 사용: node elecpj/tools/root-remote-server-oracle.mjs [CPP도구.exe]. 실제 TCP 채팅24사례를 관측한다.
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import os from 'node:os';
import {execFileSync} from 'node:child_process';
import {fileURLToPath} from 'node:url';
// 같은 체크아웃의 실행 파일/고정 관측 경로다.
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..'),repo=path.dirname(root),executable=path.resolve(process.argv[2]??path.join(root,'out/e1685-native-remote-server/Release/root-remote-server-oracle.exe')),fixture=path.join(root,'tests/fixtures/root-remote-server-cpp-20261204.tsv');
// 전체 바이트 해시로 관측 출처를 추적한다.
const hash=(file)=>crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex');
// 실패 출력은 fixture로 저장하지 않으며 실제 로컬 TCP만 사용한다.
const output=execFileSync(executable,[],{cwd:repo,windowsHide:true,maxBuffer:8*1024*1024,timeout:60000});
fs.writeFileSync(fixture,output);
// 작성 필드는 독립 계산하며 OS CRT clock 두 현재 DWORD만 실제 환경 입력으로 빌린다.
const sources=['RemoteCommand.h','RemoteCommandServer.cpp','RemoteCommandSession.cpp','SocketDevice.cpp'],metadata={cppCommit:execFileSync('git',['log','-1','--format=%H','--','cpppj/src/root/RemoteCommandServer.cpp'],{cwd:repo,encoding:'utf8',windowsHide:true}).trim(),sourceSha256:Object.fromEntries(sources.map((name)=>[name,hash(path.join(repo,'cpppj/src/root',name))])),probeSha256:hash(path.join(root,'tools/root-remote-server-probe.cpp')),executableSha256:hash(executable),librarySha256:hash(path.join(repo,'cpppj/build/lib/Release/netstorm.lib')),fixtureSha256:hash(fixture),rows:output.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).length,host:os.hostname(),compiler:'MSVC 14.52.37025 x64 /std:c++20 /utf-8',note:'실제 CPP 원격 서버13사례·TCP0~5peer. 4세션/현재 handler/실제 listener/실패 접두/전체 행·이벤트·EOF. OS fd 숫자는 Node 논리 token과 별개여서 Sets 개수/순서 동등성·signed 최대 관계만 비교한다. 제품 wire 정규화 없음. 게임/GUI/외부 서버 없음.'};
fs.writeFileSync(fixture.replace(/\.tsv$/u,'.json'),JSON.stringify(metadata,null,2)+'\n');process.stdout.write(JSON.stringify({rows:metadata.rows,fixtureSha256:metadata.fixtureSha256})+'\n');
