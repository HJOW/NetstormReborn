// 사용: node elecpj/tools/root-lifecycle-oracle.mjs [CPP도구.exe]. 실제 Root 수명10사례를 관측한다.
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import os from 'node:os';
import {execFileSync} from 'node:child_process';
import {fileURLToPath} from 'node:url';
// 같은 체크아웃의 실행 파일/고정 관측 경로다.
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..'),repo=path.dirname(root),executable=path.resolve(process.argv[2]??path.join(root,'out/e1688-native-lifecycle/Release/root-lifecycle-oracle.exe')),fixture=path.join(root,'tests/fixtures/root-lifecycle-cpp-20261204.tsv');
// 전체 바이트 해시로 관측 출처를 추적한다.
const hash=(file)=>crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex');
// 실패 출력은 fixture로 저장하지 않으며 실제 로컬 TCP만 사용한다.
const output=execFileSync(executable,[],{cwd:repo,windowsHide:true,maxBuffer:8*1024*1024,timeout:60000});
fs.writeFileSync(fixture,output);
// 실제 TCP/두 정지 시계 캡처·현재 번호표와 전체 상태의 관측 출처를 고정한다.
const sources=['Lifecycle.cpp','Lifecycle.h','Server.cpp','Configuration.cpp','Clock.cpp','TransceiverTransport.cpp','ChallengeStore.cpp'],metadata={cppCommit:execFileSync('git',['log','-1','--format=%H','--','cpppj/src/root/Lifecycle.cpp'],{cwd:repo,encoding:'utf8',windowsHide:true}).trim(),sourceSha256:Object.fromEntries(sources.map((name)=>[name,hash(path.join(repo,'cpppj/src/root',name))])),probeSha256:hash(path.join(root,'tools/root-lifecycle-probe.cpp')),executableSha256:hash(executable),librarySha256:hash(path.join(repo,'cpppj/build/lib/Release/netstorm.lib')),fixtureSha256:hash(fixture),rows:output.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).length,host:os.hostname(),compiler:'MSVC 14.52.37025 x64 /std:c++20 /utf-8',note:'실제 CPP Server가 구성한 모듈의 시작/실패/재시작10사례. 실제 temp 파일·Clock.Initialize/우선순위/OS TCP listener. 모든 논리 번호표·선택 옵션/네트워크/프로세스 전역과 전체138패킷 등록표. OS PID는 명시 프로세스 입력이며 clock 현재값은 독립 불변조건으로 검사한다. 게임/GUI/외부 서버 없음.'};
fs.writeFileSync(fixture.replace(/\.tsv$/u,'.json'),JSON.stringify(metadata,null,2)+'\n');process.stdout.write(JSON.stringify({rows:metadata.rows,fixtureSha256:metadata.fixtureSha256})+'\n');
