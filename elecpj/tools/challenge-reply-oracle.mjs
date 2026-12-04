// 독립1Dh 입력을 실제 CPP 콘솔에 전달하고 관측/출처를 새 파일로만 저장한다.
import fs from 'node:fs';
import path from 'node:path';
import {spawnSync} from 'node:child_process';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';
// 공개 도구의 입력과 CPP가 계산한 출력은 서로 분리한다.
const [executable,output]=process.argv.slice(2),repository=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../..'),sha=(bytes)=>createHash('sha256').update(bytes).digest('hex');
if(!executable||!output)throw new Error('사용법: challenge-reply-oracle.mjs EXE 새TSV');
if(fs.existsSync(output)||fs.existsSync(output+'.json'))throw new Error('기존 fixture를 보존할 새 경로 필요');
const input=['success','zero-code','denied','log-failure','version-failure','run-failure','short'].map((name)=>name+'\t'+(name==='short'?'011d0c000a004e0004030201':name==='zero-code'?'011d0d000a004e000403020100':'011d0d000a004e000403020101')).join('\n')+'\n'; // 성공/0코드/장치 실패와 실제 부족 패킷을 독립 선택한다.
const result=spawnSync(path.resolve(executable),[],{input,encoding:'utf8',windowsHide:true});if(result.error)throw result.error;if(result.status!==0)throw new Error('CPP1Dh 관측 실패:'+result.stderr);
const bytes=Buffer.from(result.stdout.replace(/\r\n/gu,'\n')),sources={};
for(const name of ['cpppj/src/o/RawChallengeLoginReply.cpp','cpppj/src/o/RawChallengeLoginReply.h','elecpj/tools/challenge-reply-probe.cpp','elecpj/tools/challenge-reply-oracle.mjs'])sources[name]=sha(fs.readFileSync(path.join(repository,name))); // 실제 컴파일 본문/입력 도구의 해시를 기록한다.
fs.writeFileSync(output,bytes,{flag:'wx'});fs.writeFileSync(output+'.json',JSON.stringify({kind:'CPP RawChallengeLoginReply actual public calls',host:process.env.COMPUTERNAME,node:process.version,rows:7,sha256:sha(bytes),inputSha256:sha(input),executableSha256:sha(fs.readFileSync(executable)),sources},null,2)+'\n',{flag:'wx'});
console.log(JSON.stringify({rows:7,sha256:sha(bytes)}));
