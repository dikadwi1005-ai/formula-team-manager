'use strict';
const test=require('node:test'),assert=require('node:assert/strict');
const {normalize,readProgress}=require('../lib/github');
test('progress uses actual status, limits assets and never returns secrets',()=>{
 const s=normalize({id:123,status:'in_progress',head_sha:'a'.repeat(40),secret:'no'}, {jobs:[{id:2,name:'Android',status:'in_progress',steps:[{name:'Build',number:5,status:'in_progress'}],token:'no'}]}, {artifacts:[{id:3,name:'apk',expired:false},{id:4,name:'old',expired:true}]},[{sha:'b'.repeat(40),commit:{message:'change',committer:{date:'2026-11-30'}}}],{tree:[{type:'blob',path:'assets/a.glb',size:15},{type:'blob',path:'private.key',size:2}]});
 assert.equal(s.jobs[0].steps[0].status,'in_progress');assert.equal(s.artifacts.length,1);assert.equal(s.inventory.length,1);assert.match(s.artifacts[0].url,/runs\/123\/artifacts\/3$/);assert.equal(s.source,'live');assert.ok(!JSON.stringify(s).includes('"secret"'));assert.ok(!JSON.stringify(s).includes('"token"'));
});
test('API requests exact repo/branch, validates data and publishes artifact status',async()=>{
 const seen=[];
 const response=await readProgress('test-token',async(url,opts)=>{
  seen.push(url);assert.equal(opts.headers.Authorization,'Bearer test-token');assert.match(url,/api.github.com\/repos\/dikadwi1005-ai\/formula-team-manager\//);
  let payload=url.includes('/workflows/')?{workflow_runs:[{id:12,status:'completed',conclusion:'success'}]}:url.includes('/jobs?')?{jobs:[{id:3,name:'Unity 6 Android ARM64',status:'completed',conclusion:'success',steps:[]}]}:url.includes('/artifacts?')?{artifacts:[{id:7,name:'gridforge-unity-android-0.6.0',expired:false}]}:url.includes('/commits?')?[]:{tree:[]};
  return {ok:true,json:async()=>payload};
 });
 assert.equal(seen.length,5);assert.equal(response.run.conclusion,'success');assert.equal(response.artifacts[0].name,'gridforge-unity-android-0.6.0');assert.ok(!JSON.stringify(response).includes('test-token'));
});
test('authentication failure is not a success result',async()=>{await assert.rejects(()=>readProgress('test',async()=>({ok:false,status:404})),/404/)});
test('missing run rejected rather than inventing status',()=>{assert.throws(()=>normalize({}, {}, {}, [], {}),/missing workflow/)});
test('active Unity catalog has 24 venues, no Sepang, 26 IDs, no false acceptance',()=>{const data=require('../public/data.json');assert.equal(data.venues.length,24);assert.ok(!data.venues.some(v=>v.key==='sepang'));assert.equal(data.venues.find(v=>v.key==='bahrain').name,'Bahrain International Circuit');assert.equal(data.features.length,26);assert.equal(data.venues.filter(x=>x.status==='ACCEPTED').length,0);assert.equal(data.assets.filter(x=>x.state==='Kandidat').length,4);assert.ok(data.assets.some(x=>x.name==='Bahrain 3D'&&x.state.startsWith('Referensi visual')));});
