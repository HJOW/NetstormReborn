// 사용: node elecpj/tools/root-challenge-command-admin-oracle.mjs [CPP도구.exe]. 원본과 분리한 임시 폴더만 사용한다.
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import os from 'node:os';
import {execFileSync} from 'node:child_process';
import {fileURLToPath} from 'node:url';
// 같은 체크아웃의 실제 도구와 고정 관측 경로다.
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..'),repo=path.dirname(root),executable=path.resolve(process.argv[2]??path.join(root,'out/e1680-native-command-admin/Release/root-command-admin-oracle.exe')),fixture=path.join(root,'tests/fixtures/root-challenge-command-admin-cpp-20261204.tsv'),temporary=fs.mkdtempSync(path.join(os.tmpdir(),'netstorm-root-storage-'));
// 원천/도구/출력의 전체 바이트를 추적한다.
const hash=(file)=>crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex');
// 실제 파일/텍스트 stream만 검사한다. 실패 출력은 fixture로 저장하지 않는다.
const output=execFileSync(executable,[temporary],{cwd:repo,windowsHide:true,maxBuffer:4*1024*1024,timeout:30000});
fs.writeFileSync(fixture,output);
// 독립 임시 입력 경로와 실제 파일 출력/stream 상태의 출처를 기록한다.
const metadata={cppCommit:execFileSync('git',['log','-1','--format=%H','--','cpppj/src/root/ChallengeCommandAdmin.cpp'],{cwd:repo,encoding:'utf8',windowsHide:true}).trim(),sourceSha256:Object.fromEntries(['ChallengeCommandAdmin.cpp','ChallengeCommands.cpp','ChallengeSend.cpp','CommandPages.cpp','SharedFiles.cpp'].map((name)=>[name,hash(path.join(repo,'cpppj/src/root',name))])),probeSha256:hash(path.join(root,'tools/root-challenge-command-admin-probe.cpp')),executableSha256:hash(executable),librarySha256:hash(path.join(repo,'cpppj/build/lib/Release/netstorm.lib')),fixtureSha256:hash(fixture),rows:output.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).length,host:os.hostname(),compiler:'MSVC 14.52.37025 x64 /std:c++20 /utf-8',note:'실제 CPP 관리자 페이지38사례·TCP2peer. 전체 CCh/scratch/확장·wire 이벤트/사용자 저장 파일/EOF. 객체8BYTE 중 미작성1..3만 host 입력이며 제품 결과 정규화 없음. 명시 템플릿 접근은 실제 private 본문 포인터만 빌리며 제품을 수정하지 않는다. 게임/GUI/외부 서버 없음.'};
fs.writeFileSync(fixture.replace(/\.tsv$/u,'.json'),JSON.stringify(metadata,null,2)+'\n');process.stdout.write(JSON.stringify({rows:metadata.rows,fixtureSha256:metadata.fixtureSha256})+'\n');
