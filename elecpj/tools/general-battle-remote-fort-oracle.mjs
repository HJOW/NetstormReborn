// 실제 CPP 원격 일반 Fort 관측과 실행/링크·명시 재생 입력의 출처를 신규 파일에만 고정한다.
import fs from 'node:fs';
import path from 'node:path';
import os from 'node:os';
import {spawnSync} from 'node:child_process';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';
// 읽기 전용 원본 루트와 신규 출력/실행 경로만 선택한다.
const [executable,output]=process.argv.slice(2),repository=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../..'),sourceDirectory=path.join(repository,'cpppj/src/client'),sha=(value)=>createHash('sha256').update(value).digest('hex');
if(!executable||!output||fs.existsSync(output)||fs.existsSync(output+'.json'))throw new Error('사용법: general-battle-remote-fort-oracle.mjs EXE 새JSONL');
// 자기 임시 루트의 절대 부모/접두를 확인한 뒤에만 재귀 정리를 수행한다.
function removeProbeRoot(work,parent){if(path.dirname(work)!==parent||!path.basename(work).startsWith('netstorm-cpp-remote-proof-'))throw new Error('자기 임시 관측 루트 경계 불일치');fs.rmSync(work,{recursive:true});}
// 실제 원격 부모의 파일 쓰기는 이 명시 임시 루트 안에서만 허용한다. 보호 원본은 별도 읽기 입력이다.
const parent=path.resolve(os.tmpdir()),work=fs.mkdtempSync(path.join(parent,'netstorm-cpp-remote-proof-'));let run;
try{run=spawnSync(path.resolve(executable),[path.join(repository,'originals'),work],{encoding:'utf8',windowsHide:true,maxBuffer:32*1024*1024});if(run.error)throw run.error;if(run.status!==0)throw new Error('CPP 원격 일반 Fort 관측 실패:'+run.stderr);}
finally{removeProbeRoot(work,parent);}
const data=Buffer.from(run.stdout.replace(/\r\n/gu,'\n')),rows=data.toString('utf8').trimEnd().split('\n').map((line)=>JSON.parse(line)),sources={};if(rows.length!==16||rows.some((row,index)=>row.id!==index))throw new Error('CPP 원격 일반 Fort 관측 사례/순서 오류');
const family=fs.readdirSync(sourceDirectory).filter((name)=>/^RawCampaignSession.*\.inc$/u.test(name)).sort().map((name)=>'cpppj/src/client/'+name); // 직접 컴파일된 생성자 계열과 실제 하위 정적 라이브러리의 출처다.
for(const name of ['cpppj/src/client/RawCampaignSession.cpp','cpppj/src/client/RawCampaignSession.h','cpppj/src/client/CampaignTemplateStorage.cpp','cpppj/src/client/EditorFiles.cpp',...family,'cpppj/src/client/ClientMain.cpp','cpppj/src/client/ClientPlayerRecords.cpp','cpppj/src/client/ClientCoreDataGlobals.cpp','cpppj/src/client/RawSurfaceWorld.cpp','cpppj/build/lib/Release/netstorm.lib','elecpj/tools/general-battle-remote-fort-probe.cpp','elecpj/tools/general-battle-remote-fort-oracle.mjs','elecpj/tools/general-battle-remote-fort-oracle/CMakeLists.txt','elecpj/tests/general-battle-remote-fort-support.mjs'])sources[name]=sha(fs.readFileSync(path.join(repository,name))); // 실제 관측/재생 도구는 고정 LF 원문을 검사한다.
// 접근 공개 전용 헤더가 원문과 지정자 외에는 같은지 확인한다. 원문 몸체/inline 구현은 바꾸지 않는다.
const exposure=fs.readFileSync(path.resolve(path.dirname(executable),'../exposure/client/RawCampaignSession.h')),originalHeader=fs.readFileSync(path.join(sourceDirectory,'RawCampaignSession.h'),'utf8');if(exposure.toString('utf8').replace(/\r\n/gu,'\n')!==originalHeader.replace(/\r\n/gu,'\n').replaceAll('private:','public:'))throw new Error('CPP 관측 헤더의 접근 지정자 외 변경');
const inputs={};for(const name of ['originals/d/TEST01.fort','originals/netstorm.tarc'])inputs[name]=sha(fs.readFileSync(path.join(repository,name))); // 실제 보호 자산도 원문 해시만 기록하며 수정하지 않는다.
const metadata={inputs,exposureHeaderSha256:sha(exposure),kind:'CPP actual RawCampaignSession::Impl::Login::OpenRemoteFort/ReadRemoteFort; whole Session/all section16BYTE and buffers/manager lifetimes and actual protected temporary files/Changed; visibility-only header; same argument refusal category; no Run GUI sockets or original writes',host:process.env.COMPUTERNAME,node:process.version,cases:rows.length,sha256:sha(data),executableSha256:sha(fs.readFileSync(executable)),decoderSha256:sha(fs.readFileSync(path.join(path.dirname(executable),'NetstormSmacker.dll'))),sources};
fs.writeFileSync(output,data,{flag:'wx'});fs.writeFileSync(output+'.json',JSON.stringify(metadata,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({cases:metadata.cases,sha256:metadata.sha256}));
