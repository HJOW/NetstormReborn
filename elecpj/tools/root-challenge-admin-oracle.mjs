// 사용: node elecpj/tools/root-challenge-admin-oracle.mjs [CPP도구.exe]. 실제 관리자 receiver 관측을 저장한다.
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import os from 'node:os';
import {execFileSync} from 'node:child_process';
import {fileURLToPath} from 'node:url';

// 현재 저장소/도구와 고정 관측 출력 위치다.
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..'),repo=path.dirname(root),executable=path.resolve(process.argv[2]??path.join(root,'out/e1670-native-admin/Release/root-admin-oracle.exe')),fixture=path.join(root,'tests/fixtures/root-challenge-admin-cpp-20261204.tsv');
// 소스/도구/출력의 전체 SHA-256을 기록한다.
const hash=(file)=>crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex');
// 실패 실행을 기대값으로 저장하지 않고 창 없는 실제 CPP 호출만 사용한다.
const output=execFileSync(executable,[],{cwd:repo,windowsHide:true,maxBuffer:4*1024*1024,timeout:30000});
fs.writeFileSync(fixture,output);
// 원본 x86 실행/실제 소켓 전투와 구별하는 출처 메타데이터다.
const metadata={cppCommit:execFileSync('git',['log','-1','--format=%H','--','cpppj/src/root/ChallengeAdmin.cpp'],{cwd:repo,encoding:'utf8',windowsHide:true}).trim(),sourceSha256:hash(path.join(repo,'cpppj/src/root/ChallengeAdmin.cpp')),dependencySha256:Object.fromEntries(['ChallengeMove.cpp','ChallengeBattleLaunch.cpp','ChallengeReady.cpp','ChallengePeriodic.cpp','ChallengeParticipants.cpp','ChallengeSend.cpp','ChallengeRuntime.cpp'].map((name)=>[name,hash(path.join(repo,'cpppj/src/root',name))])),probeSha256:hash(path.join(root,'tools/root-challenge-admin-probe.cpp')),executableSha256:hash(executable),librarySha256:hash(path.join(repo,'cpppj/build/lib/Release/netstorm.lib')),fixtureSha256:hash(fixture),rows:output.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).length,host:os.hostname(),compiler:'MSVC 14.52.37025 x64 /std:c++20 /utf-8',note:'실제 CPP 관리자 receiver21사례의 전체 CCh/scratch/RNG/입력/이벤트, 전체 안내 미작성 tail만 host allocator 입력으로 사용. 바이트 정규화·게임·GUI·소켓 IO 없음.'};
fs.writeFileSync(fixture.replace(/\.tsv$/u,'.json'),JSON.stringify(metadata,null,2)+'\n');
process.stdout.write(JSON.stringify({rows:metadata.rows,fixtureSha256:metadata.fixtureSha256})+'\n');
