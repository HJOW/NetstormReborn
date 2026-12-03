// 사용: node elecpj/tools/root-command-pages-oracle.mjs [CPP도구.exe]. 순수 치환과 독립 실제 파일을 관측한다.
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import os from 'node:os';
import {execFileSync} from 'node:child_process';
import {fileURLToPath} from 'node:url';
// 같은 체크아웃의 실제 도구/고정 출력과 독립 임시 파일 루트다.
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..'),repo=path.dirname(root),executable=path.resolve(process.argv[2]??path.join(root,'out/e1673-native-pages/Release/root-pages-oracle.exe')),fixture=path.join(root,'tests/fixtures/root-command-pages-cpp-20261204.tsv'),temporary=fs.mkdtempSync(path.join(os.tmpdir(),'netstorm-root-pages-'));
// 실제 원천/도구/출력의 전체 바이트를 추적한다.
const hash=(file)=>crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex');
// 게임/GUI/네트워크 없이 현재 CPP 본문과 실제 임시 파일만 사용한다.
const output=execFileSync(executable,[temporary],{cwd:repo,windowsHide:true,maxBuffer:4*1024*1024,timeout:30000});
fs.writeFileSync(fixture,output);
// OS 달력은 별도 localtime 반환 필드만 입력으로 공급하며 제품 결과는 정규화하지 않는다.
const metadata={cppCommit:execFileSync('git',['log','-1','--format=%H','--','cpppj/src/root/CommandPages.cpp'],{cwd:repo,encoding:'utf8',windowsHide:true}).trim(),sourceSha256:Object.fromEntries(['CommandPages.cpp','CommandPages.h','SharedFileStorage.cpp'].map((name)=>[name,hash(path.join(repo,'cpppj/src/root',name))])),probeSha256:hash(path.join(root,'tools/root-command-pages-probe.cpp')),executableSha256:hash(executable),librarySha256:hash(path.join(repo,'cpppj/build/lib/Release/netstorm.lib')),fixtureSha256:hash(fixture),rows:output.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).length,host:os.hostname(),compiler:'MSVC 14.52.37025 x64 /std:c++20 /utf-8',note:'섹션15·겹침/limit 치환17·signed 정수4·실제 파일 Load6/재읽기1·현재 Expand1과 독립 localtime 입력2, 총46행. 전체 raw BYTE/NUL tail 보존, 출력 정규화 없음. 원본/게임/GUI/네트워크 없음.'};
fs.writeFileSync(fixture.replace(/\.tsv$/u,'.json'),JSON.stringify(metadata,null,2)+'\n');process.stdout.write(JSON.stringify({rows:metadata.rows,fixtureSha256:metadata.fixtureSha256})+'\n');
