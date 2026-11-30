'use strict';
const REPO='dikadwi1005-ai/formula-team-manager';
const WEB='https://github.com/'+REPO;
const API='https://api.github.com/repos/'+REPO;
const states=['queued','in_progress','completed','pending','waiting','requested','cancelled'];
const conclusions=['success','failure','cancelled','skipped','neutral','timed_out','action_required','stale','startup_failure'];
function state(v){return states.includes(v)?v:'unknown'}
function conclusion(v){return conclusions.includes(v)?v:null}
function asId(v){return Number.isSafeInteger(Number(v))&&Number(v)>0?Number(v):null}
function short(v,n=250){return String(v??'').slice(0,n)}
function normalize(r,j,a,c,t){
 const id=asId(r?.id);
 if(!id)throw new Error('missing workflow run');
 const jobs=(j?.jobs||[]).slice(0,20).map(x=>({id:asId(x.id),name:short(x.name),status:state(x.status),conclusion:conclusion(x.conclusion),steps:(x.steps||[]).slice(0,100).map(s=>({name:short(s.name),number:asId(s.number),status:state(s.status),conclusion:conclusion(s.conclusion)}))}));
 const artifacts=(a?.artifacts||[]).filter(x=>!x.expired&&asId(x.id)).map(x=>({id:asId(x.id),name:short(x.name),size_in_bytes:Number(x.size_in_bytes)||0,url:WEB+'/actions/runs/'+id+'/artifacts/'+asId(x.id)}));
 const commits=(Array.isArray(c)?c:[]).slice(0,10).filter(x=>/^[a-f0-9]{40}$/.test(x.sha||'')).map(x=>({sha:x.sha,message:short(x.commit?.message,350),created_at:short(x.commit?.committer?.date,40),url:WEB+'/commit/'+x.sha}));
 const inventory=(t?.tree||[]).filter(x=>x.type==='blob'&&typeof x.path==='string'&&x.path.startsWith('assets/')&&!x.path.includes('..')).slice(0,5000).map(x=>({path:x.path,size:Number(x.size)||0}));
 return {source:'live',asOf:new Date().toISOString(),repo:REPO,run:{id,status:state(r.status),conclusion:conclusion(r.conclusion),head_sha:short(r.head_sha,40),updated_at:short(r.updated_at,40),created_at:short(r.created_at,40),url:WEB+'/actions/runs/'+id},jobs,artifacts,commits,inventory,inventoryTruncated:!!t?.truncated};
}
async function readProgress(token,fetcher=fetch){
 const headers={'Authorization':'Bearer '+token,'Accept':'application/vnd.github+json','X-GitHub-Api-Version':'2022-11-28','User-Agent':'gridforge-private-progress'};
 async function read(path){
  if(!path.startsWith('/'))throw new Error('invalid path');
  const response=await fetcher(API+path,{headers,signal:AbortSignal.timeout(9000),cache:'no-store'});
  if(!response.ok){const e=new Error('GitHub HTTP '+response.status);e.status=response.status;throw e;}
  return response.json();
 }
 const [runs,commits,tree]=await Promise.all([read('/actions/workflows/unity-android.yml/runs?branch=main&per_page=1'),read('/commits?sha=main&per_page=8'),read('/git/trees/main?recursive=1')]);
 const run=runs.workflow_runs?.[0];if(!asId(run?.id))throw new Error('Workflow not found');
 const [jobs,artifacts]=await Promise.all([read('/actions/runs/'+asId(run.id)+'/jobs?filter=latest&per_page=100'),read('/actions/runs/'+asId(run.id)+'/artifacts?per_page=100')]);
 return normalize(run,jobs,artifacts,commits,tree);
}
module.exports={normalize,readProgress,REPO};
