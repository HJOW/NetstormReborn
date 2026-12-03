// 사용: node elecpj/tools/root-shared-guild-files-oracle.mjs [CPP도구.exe]. 원본과 분리한 임시 폴더만 사용한다.
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import os from 'node:os';
import {execFileSync} from 'node:child_process';
import {fileURLToPath} from 'node:url';
// 같은 체크아웃의 실제 도구와 고정 관측 경로다.
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..'),repo=path.dirname(root),executable=path.resolve(process.argv[2]??path.join(root,'out/e1676-native-guild-files/Release/root-guild-files-oracle.exe')),fixture=path.join(root,'tests/fixtures/root-shared-guild-files-cpp-20261204.tsv'),temporary=fs.mkdtempSync(path.join(os.tmpdir(),'netstorm-root-storage-'));
// 원천/도구/출력의 전체 바이트를 추적한다.
const hash=(file)=>crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex');
// 실제 파일/텍스트 stream만 검사한다. 실패 출력은 fixture로 저장하지 않는다.
const output=execFileSync(executable,[temporary],{cwd:repo,windowsHide:true,maxBuffer:4*1024*1024,timeout:30000});
fs.writeFileSync(fixture,output);
// 독립 임시 입력 경로와 실제 파일 출력/stream 상태의 출처를 기록한다.
const metadata={cppCommit:execFileSync('git',['log','-1','--format=%H','--','cpppj/src/root/SharedGuildFiles.cpp'],{cwd:repo,encoding:'utf8',windowsHide:true}).trim(),sourceSha256:Object.fromEntries(['SharedGuildFiles.cpp','SharedFiles.h'].map((name)=>[name,hash(path.join(repo,'cpppj/src/root',name))])),probeSha256:hash(path.join(root,'tools/root-shared-guild-files-probe.cpp')),executableSha256:hash(executable),librarySha256:hash(path.join(repo,'cpppj/build/lib/Release/netstorm.lib')),fixtureSha256:hash(fixture),rows:output.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).length,host:os.hostname(),compiler:'MSVC 14.52.37025 x64 /std:c++20 /utf-8',note:'실제 길드13/요청12 입력·사용자 우선/부분 실패의 전체 논리 표와 공개조회5, 총30행. 출력은 독립 길이/DWORD/raw 문자열/회원 직렬화이며 제품 결과 정규화 없음. 원본/게임/GUI/네트워크 없음.'};
fs.writeFileSync(fixture.replace(/\.tsv$/u,'.json'),JSON.stringify(metadata,null,2)+'\n');process.stdout.write(JSON.stringify({rows:metadata.rows,fixtureSha256:metadata.fixtureSha256})+'\n');
