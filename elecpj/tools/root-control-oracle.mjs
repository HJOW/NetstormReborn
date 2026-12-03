// 사용: node elecpj/tools/root-control-oracle.mjs [CPP도구.exe]. 실제 Root 인사/LAN24사례를 관측한다.
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import os from 'node:os';
import {execFileSync} from 'node:child_process';
import {fileURLToPath} from 'node:url';
// 같은 체크아웃의 실행 파일/고정 관측 경로다.
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..'),repo=path.dirname(root),executable=path.resolve(process.argv[2]??path.join(root,'out/e1686-native-control/Release/root-control-oracle.exe')),fixture=path.join(root,'tests/fixtures/root-control-cpp-20261204.tsv');
// 전체 바이트 해시로 관측 출처를 추적한다.
const hash=(file)=>crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex');
// 실패 출력은 fixture로 저장하지 않으며 실제 로컬 TCP만 사용한다.
const output=execFileSync(executable,[],{cwd:repo,windowsHide:true,maxBuffer:8*1024*1024,timeout:60000});
fs.writeFileSync(fixture,output);
// 현재 번호표·실제 TCP/UDP 바이트와 전체 상태를 기록하고 소스/실행 파일 출처를 고정한다.
const sources=['RootControl.cpp','RootControl.h','TransceiverTransport.cpp','TransceiverSend.cpp','SocketDevice.cpp','../o/RawLocalServerDiscovery.cpp'],metadata={cppCommit:execFileSync('git',['log','-1','--format=%H','--','cpppj/src/root/RootControl.cpp'],{cwd:repo,encoding:'utf8',windowsHide:true}).trim(),sourceSha256:Object.fromEntries(sources.map((name)=>[name,hash(path.join(repo,'cpppj/src/root',name))])),probeSha256:hash(path.join(root,'tools/root-control-probe.cpp')),executableSha256:hash(executable),librarySha256:hash(path.join(repo,'cpppj/build/lib/Release/netstorm.lib')),fixtureSha256:hash(fixture),rows:output.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).length,host:os.hostname(),compiler:'MSVC 14.52.37025 x64 /std:c++20 /utf-8',note:'실제 Root 인사/LAN24사례. 현재 모든 번호표/카운터·입력·로그/실제 TCP2peer/UDP송신. 포트는 각 실제 OS 수신기에서 선택하며 wire/번호표를 정규화하지 않는다. gameclock은 이 단위에서 선택되지 않는다. 게임/GUI/외부 도메인 없음.'};
fs.writeFileSync(fixture.replace(/\.tsv$/u,'.json'),JSON.stringify(metadata,null,2)+'\n');process.stdout.write(JSON.stringify({rows:metadata.rows,fixtureSha256:metadata.fixtureSha256})+'\n');
