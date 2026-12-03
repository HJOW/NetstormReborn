// 사용: node elecpj/tools/root-challenge-login-oracle.mjs [CPP도구.exe]. 실제 TCP 로그인24사례를 관측한다.
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import os from 'node:os';
import {execFileSync} from 'node:child_process';
import {fileURLToPath} from 'node:url';
// 같은 체크아웃의 실행 파일/고정 관측 경로다.
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..'),repo=path.dirname(root),executable=path.resolve(process.argv[2]??path.join(root,'out/e1669-native-login/Release/root-login-oracle.exe')),fixture=path.join(root,'tests/fixtures/root-challenge-login-cpp-20261204.tsv');
// 전체 바이트 해시로 관측 출처를 추적한다.
const hash=(file)=>crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex');
// 실패 출력은 fixture로 저장하지 않으며 실제 로컬 TCP만 사용한다.
const output=execFileSync(executable,[],{cwd:repo,windowsHide:true,maxBuffer:8*1024*1024,timeout:60000});
fs.writeFileSync(fixture,output);
// 작성 필드는 독립 계산하며 OS CRT clock4BYTE와 뉴스 미작성3BYTE만 실제 환경 입력으로 빌린다.
const sources=['ChallengeLogin.cpp','ChallengeParticipants.cpp','ChallengeSend.cpp','LoginRequest.cpp','TransceiverTransport.cpp','SocketDevice.cpp'],metadata={cppCommit:execFileSync('git',['log','-1','--format=%H','--','cpppj/src/root/ChallengeLogin.cpp'],{cwd:repo,encoding:'utf8',windowsHide:true}).trim(),sourceSha256:Object.fromEntries(sources.map((name)=>[name,hash(path.join(repo,'cpppj/src/root',name))])),probeSha256:hash(path.join(root,'tools/root-challenge-login-probe.cpp')),executableSha256:hash(executable),librarySha256:hash(path.join(repo,'cpppj/build/lib/Release/netstorm.lib')),fixtureSha256:hash(fixture),rows:output.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).length,host:os.hostname(),compiler:'MSVC 14.52.37025 x64 /std:c++20 /utf-8',note:'실제 TCP24사례. 전체 CCh/scratch/입력/교차 이벤트와 EOF까지의 각 peer 바이트. 주소 formatter는 고정 계약 입력. CRT clock4BYTE/뉴스 객체 미작성3BYTE만 host 입력으로 빌리며 CPP 출력 정규화 없음. 게임/GUI/외부 서버 없음.'};
fs.writeFileSync(fixture.replace(/\.tsv$/u,'.json'),JSON.stringify(metadata,null,2)+'\n');process.stdout.write(JSON.stringify({rows:metadata.rows,fixtureSha256:metadata.fixtureSha256})+'\n');
