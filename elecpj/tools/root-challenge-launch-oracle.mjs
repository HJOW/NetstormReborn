// 사용: node elecpj/tools/root-challenge-launch-oracle.mjs [CPP도구.exe]. pure18사례와 실제 TCP2peer 관측을 저장한다.
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import os from 'node:os';
import {execFileSync} from 'node:child_process';
import {fileURLToPath} from 'node:url';

// 현재 저장소/관측 실행 파일과 두 fixture의 공통 이름이다.
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..'),repo=path.dirname(root),executable=path.resolve(process.argv[2]??path.join(root,'out/e1668-native-launch/Release/root-launch-oracle.exe')),base=path.join(root,'tests/fixtures/root-challenge-launch-cpp-20261204');
// 출처/도구/관측의 전체 바이트를 추적한다.
const hash=(file)=>crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex');
// pure는 소켓을 열지 않고 tcp만 실제 루프백 두 peer를 연다. 실패 실행은 fixture로 저장하지 않는다.
const pure=execFileSync(executable,['pure'],{cwd:repo,windowsHide:true,maxBuffer:4*1024*1024,timeout:30000}),tcp=execFileSync(executable,['tcp'],{cwd:repo,windowsHide:true,maxBuffer:4*1024*1024,timeout:30000}),rows=tcp.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).map((line)=>line.split('\t'));
if(rows.filter((row)=>row[0]==='peer'&&row[2].length>0).length!==2||!rows.some((row)=>row[0]==='wire'&&row[2].slice(2,4)==='1a'))throw new Error('CPP 실제 TCP 시작/peer 수신 관측 부족');
fs.writeFileSync(base+'-pure.tsv',pure);fs.writeFileSync(base+'-tcp.tsv',tcp);
// 같은 실제 CPP 라이브러리의 하위 본문/소켓 출처도 함께 기록한다.
const sources=['ChallengeBattleLaunch.cpp','ChallengeReady.cpp','ChallengeMove.cpp','ChallengeParticipants.cpp','ChallengePeriodic.cpp','ChallengeSend.cpp','ChallengeRuntime.cpp','SocketDevice.cpp'],sourceSha256=Object.fromEntries(sources.map((file)=>[file,hash(path.join(repo,'cpppj/src/root',file))]));
// 작성하지 않은1Bh 주소 tail만 관측 바이트를 입력으로 빌리고 작성 영역은 검사에서 독립 값으로 채운다.
const metadata={cppCommit:execFileSync('git',['log','-1','--format=%H','--','cpppj/src/root/ChallengeBattleLaunch.cpp'],{cwd:repo,encoding:'utf8',windowsHide:true}).trim(),sourceSha256,probeSha256:hash(path.join(root,'tools/root-challenge-launch-probe.cpp')),executableSha256:hash(executable),librarySha256:hash(path.join(repo,'cpppj/build/lib/Release/netstorm.lib')),pureSha256:hash(base+'-pure.tsv'),tcpSha256:hash(base+'-tcp.tsv'),pureCases:pure.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).length,tcpRows:rows.length,tcpPeers:2,host:os.hostname(),compiler:'MSVC 14.52.37025 x64 /std:c++20 /utf-8',note:'순수18사례와 실제 TCP2peer Ready→Start→EndParticipant. 전체 CCh/scratch/RNG/입력/교차 이벤트·논리/원시 wire. 주소 formatter/local은 고정 계약 입력으로 ephemeral port만 분리. 1Bh 미작성 tail은 관측 BYTE를 입력으로 빌린다. 게임/GUI/외부 서버 접속 없음.'};
fs.writeFileSync(base+'.json',JSON.stringify(metadata,null,2)+'\n');process.stdout.write(JSON.stringify({pureCases:metadata.pureCases,tcpRows:metadata.tcpRows,tcpPeers:2})+'\n');
