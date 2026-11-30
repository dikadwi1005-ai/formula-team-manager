'use strict';
const $=id=>document.getElementById(id);
const REPO='https://github.com/dikadwi1005-ai/formula-team-manager';
const tabs=['overview','circuits','assets','features'];
const q=s=>String(s??'').toLocaleLowerCase('id');
const h=x=>String(x??'').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
const uri=(path)=>REPO+'/blob/main/'+String(path).split('/').map(encodeURIComponent).join('/');
const safeUrl=(url)=>{try{const u=new URL(url);return u.protocol==='https:'?u.href:''}catch{return ''}};
const link=(url,label,cls='')=>{let u=safeUrl(url);return u?'<a class="'+h(cls)+'" href="'+h(u)+'" target="_blank" rel="noopener noreferrer">'+h(label)+'</a>':h(label)};
const fileLink=(path)=>path?link(uri(path),path,'path'):'—';
const date=(value)=>{const d=new Date(value);return !value||isNaN(d)?'—':new Intl.DateTimeFormat('id-ID',{timeZone:'Asia/Jakarta',dateStyle:'medium',timeStyle:'short'}).format(d)+' WIB'};
const bytes=value=>{let n=Number(value);return !Number.isFinite(n)?'—':n<1024?n+' B':n<1024*1024?(n/1024).toFixed(1)+' KB':(n/1024/1024).toFixed(2)+' MB'};
function pill(text,kind=''){return '<span class="pill '+h(kind)+'">'+h(text)+'</span>'}
function status(status,conclusion){if(status==='completed'){if(conclusion==='success')return ['Lulus','ok'];if(conclusion==='skipped')return ['Dilewati',''];if(conclusion==='failure'||conclusion==='timed_out'||conclusion==='cancelled')return [conclusion==='failure'?'Gagal':conclusion==='timed_out'?'Timeout':'Dibatalkan','fail'];return ['Selesai','']}if(status==='in_progress')return ['Berjalan','warn'];if(status==='queued'||status==='pending'||status==='waiting')return ['Menunggu',''];return [status||'Belum ada','']}
const stateLabel=(s)=>s==='DONE'||s==='ACCEPTED'?pill(s,'ok'):s==='PARTIAL'||s==='Kandidat'?pill(s,'warn'):s==='NOT DONE'?pill(s,'fail'):pill(s);
const metric=(label,value,note)=>'<div class="metric"><div class="metric-label">'+h(label)+'</div><div class="metric-value">'+h(value)+'</div><div class="metric-note">'+h(note)+'</div></div>';
const table=(headers,rows)=>'<table><thead><tr>'+headers.map(x=>'<th scope="col">'+h(x)+'</th>').join('')+'</tr></thead><tbody>'+rows.join('')+'</tbody></table>';
const empty=msg=>'<div class="empty">'+h(msg)+'</div>';
let base=null, data=null, busy=false, errorMessage='', lastLive=false;
function setTab(){
 const selected=tabs.includes(location.hash.slice(1))?location.hash.slice(1):'overview';
 for(const name of tabs)$(name).hidden=name!==selected;
 document.querySelectorAll('.tabs a').forEach(a=>{if(a.dataset.tab===selected)a.setAttribute('aria-current','page');else a.removeAttribute('aria-current')});
}
window.addEventListener('hashchange',setTab);setTab();
function renderOverview(){
 const run=data.run||{}, android=(data.jobs||[]).find(x=>x.name.includes('Unity 6 Android')), core=(data.jobs||[]).find(x=>x.name==='C# race regression'), apk=(data.artifacts||[]).filter(a=>q(a.name).includes('unity')&&q(a.name).includes('android'));
 const actualCore=core?.conclusion==='success'?'Lulus':core?status(core.status,core.conclusion)[0]:'—';
 const accepted=base.venues.filter(v=>v.status==='ACCEPTED').length;
 $('metrics').innerHTML=metric('C# regression',actualCore,'45/45 pada baseline migrasi')+metric('Circuit QA',accepted+'/'+base.venues.length,'Venue lulus semua gerbang')+metric('Model aktif',base.assets.filter(a=>a.type==='mobil'&&a.state==='Diimpor').length,'GLB siap diimpor')+metric('APK Unity',apk.length?'Tersedia':'Belum ada',apk.length?'Lihat artifact GitHub':'Belum ada artifact pada run ini');
 $('runMeta').textContent=run.id?'Run #'+run.id+' • '+String(run.head_sha||'').slice(0,7):'Workflow Unity Android Migration';
 const state=status(android?.status||run.status,android?.conclusion||run.conclusion);
 $('runState').className='pill '+state[1];$('runState').textContent=state[0];
 const steps=android?.steps||[];const done=steps.filter(x=>x.status==='completed'&&x.conclusion==='success').length;
 const total=steps.length;const pc=total?Math.round(done/total*100):0;
 $('bar').value=pc;$('percent').textContent=total?pc+'%':'—';
 $('progressText').textContent=total?done+' dari '+total+' langkah job berhasil':'Langkah job';
 const comp=base.compilerObservation;
 $('buildNote').textContent='Persentase langkah job, bukan persentase waktu kompilasi. '+(data.source!=='live'&&comp&&run.id===comp.runId?'Snapshot log Bee: '+comp.completed+'/'+comp.total+' ('+(comp.completed/comp.total*100).toFixed(1)+'%); bukan angka live.':'GitHub Jobs API tidak memublikasikan persentase internal compiler saat berjalan.');
 $('jobSteps').innerHTML=steps.length?steps.map((s,i)=>{const [label,kind]=status(s.status,s.conclusion);return '<li><span class="stepname"><span class="index">'+String(i+1).padStart(2,'0')+'</span><span>'+h(s.name)+'</span></span>'+pill(label,kind)+'</li>'}).join(''):'<li class="muted">Belum ada detail langkah job.</li>';
 $('artifact').innerHTML=apk.length?apk.map(a=>pill('Artifact tersedia','ok')+' '+link(a.url||run.url,a.name)+' '+h(bytes(a.size_in_bytes))).join('<br>'):'Belum ada APK Unity yang dipublikasikan pada run ini.';
 $('runLink').href=safeUrl(run.url)||REPO+'/actions/workflows/unity-android.yml';
 const gates=base.venues.find(v=>v.focus)?.gates||[];
 $('qualityLine').innerHTML=gates.map(g=>'<span title="'+h(g.name+': '+g.status)+'" class="'+(g.status==='VERIFIED'?'pass':'')+'"></span>').join('');
 $('commits').innerHTML=(data.commits||[]).length?data.commits.map(c=>'<li><div class="commitmain">'+link(c.url,c.sha.slice(0,7),'commitsha')+'<div>'+h(c.message)+'</div></div><span class="commitdate">'+h(date(c.created_at))+'</span></li>').join(''):'<li class="muted">Belum ada commit untuk ditampilkan.</li>';
 $('commitBadge').textContent=data.source==='live'?'Live':'Snapshot';$('commitBadge').className='pill '+(data.source==='live'?'ok':'');
}
function renderCircuits(){
 const list=base.venues;const accepted=list.filter(x=>x.status==='ACCEPTED').length;const query=q($('circuitSearch').value);
 $('circuitSummary').innerHTML=metric('Dataset',list.length,'Seluruh venue')+metric('Fokus',list.filter(v=>v.focus).length,'Bahrain')+metric('Accepted',accepted,'Verifikasi lengkap');
 const rows=list.filter(v=>q(v.name+' '+v.country+' '+v.location+' '+v.key).includes(query)).sort((a,b)=>Number(b.focus)-Number(a.focus)).map(v=>'<tr class="'+(v.focus?'focusrow':'')+'"><td><strong>'+h(v.name)+'</strong>'+ (v.focus?'<small class="badgefocus">Fokus pertama</small>':'')+'<small>'+h(v.location+', '+v.country)+'</small></td><td>'+h((v.length/1000).toFixed(3))+' km<br><small>'+h(v.laps)+' lap</small></td><td>'+stateLabel(v.status)+'<small>'+(v.survey?'Flag survey pada dataset':'Elevasi / detail pendekatan')+'</small></td><td>'+h(v.gates.filter(g=>g.status==='VERIFIED').length)+'/'+h(v.gates.length)+'<small>Geometri, line, AI, pit, cuaca, control, visual, HP</small></td><td>'+fileLink(v.path)+'</td></tr>');
 $('circuitList').innerHTML=rows.length?table(['Sirkuit','Panjang','QA status','Gerbang lulus','File dataset'],rows):empty('Tidak ada sirkuit yang cocok.');
}
function renderAssets(){
 const query=q($('assetSearch').value),type=$('assetType').value;
 const rows=base.assets.filter(a=>(!type||a.type===type)&&q([a.name,a.path,a.author,a.license,a.note].join(' ')).includes(query)).map(a=>'<tr><td><strong>'+h(a.name)+'</strong><small>'+h(a.type)+'</small></td><td>'+pill(a.state,a.state==='Diimpor'?'ok':a.state==='Kandidat'?'warn':'')+'</td><td>'+fileLink(a.path)+(a.path?'<small>'+h(a.note)+'</small>':'<small>'+h(a.note)+'</small>')+'</td><td>'+h(a.author)+'<small>'+h(a.license)+'</small>'+(a.source?link(a.source,'Sumber asli'):'')+'</td></tr>');
 $('assetTable').innerHTML=rows.length?table(['Aset','Status','Lokasi repository','Sumber / lisensi'],rows):empty('Tidak ada aset sesuai filter.');
 const inventory=Array.isArray(data.inventory)&&data.inventory.length?data.inventory:[...new Set([...base.assets.filter(a=>a.path.includes('.')&&a.path).map(a=>a.path),...base.venues.map(v=>v.path)])].map(path=>({path,size:null}));
 const isLive=data.source==='live'&&data.inventory?.length>0;
 $('inventoryCount').textContent=inventory.length+(isLive?' file':' path snapshot');
 const matches=inventory.filter(x=>q(x.path).includes(q($('fileSearch').value))).slice(0,500);
 $('inventoryList').innerHTML=matches.length?table(['File','Ukuran'],matches.map(x=>'<tr><td>'+fileLink(x.path)+'</td><td>'+h(x.size==null?'—':bytes(x.size))+'</td></tr>')):empty('Tidak ada file sesuai pencarian.');
 if(data.inventoryTruncated)$('inventoryCount').textContent+=' (tree truncated)';
}
function renderFeatures(){
 const list=base.features;const states=['DONE','PARTIAL','NOT DONE'];
 $('featureSummary').innerHTML=states.map(s=>metric(s,list.filter(f=>f.status===s).length,'Register berdasarkan audit')).join('');
 const filter=$('featureState').value,query=q($('featureSearch').value);
 const rows=list.filter(f=>(!filter||filter===f.status)&&q([f.id,f.name,f.group,f.remaining].join(' ')).includes(query)).map(f=>'<tr><td class="path">'+h(f.id)+'</td><td>'+h(f.group)+'</td><td><strong>'+h(f.name)+'</strong></td><td>'+stateLabel(f.status)+'</td><td>'+h(f.remaining)+'</td></tr>');
 $('featureTable').innerHTML=rows.length?table(['ID','Modul','Sistem','Status','Belum selesai'],rows):empty('Tidak ada fitur sesuai filter.');
}
function render(){
 if(!base||!data)return;
 const live=data.source==='live'&&!errorMessage;
 $('connection').textContent=live?'Live GitHub':lastLive?'Data tertahan':'Snapshot';$('connection').className='pill '+(live?'ok':'warn');
 $('notice').className='notice '+(live?'live':errorMessage?'error':'');
 $('notice').textContent=live?'Terhubung ke GitHub. Build, commit dan file diperbarui otomatis setiap 20 detik. Status QA dan fitur berdasarkan audit manual.':errorMessage||'Snapshot terakhir. Menunggu koneksi GitHub.';
 $('updated').textContent=(live?'Live diperiksa: ':'Data terakhir: ')+date(data.asOf);
 renderOverview();renderCircuits();renderAssets();renderFeatures();
}
async function refresh(){
 if(busy)return;busy=true;$('refresh').disabled=true;$('refresh').textContent='Memuat…';
 try{
  if(!base){const f=await fetch('/data.json',{cache:'no-store'});if(!f.ok)throw new Error('Snapshot tidak tersedia');base=await f.json();data=base;render()}
  const response=await fetch('/api/status',{cache:'no-store',signal:AbortSignal.timeout(18000)});const result=await response.json();
  if(!response.ok||result.source!=='live'){errorMessage=result.message||'Koneksi GitHub belum tersedia. Snapshot ditampilkan.'}
  else{data={...base,...result};lastLive=true;errorMessage=''}
 }catch(error){errorMessage=base?'Koneksi tidak tersedia. Menampilkan data terakhir, bukan live.':'Tidak dapat memuat dashboard. Coba Refresh.';}
 finally{busy=false;$('refresh').disabled=false;$('refresh').textContent='Refresh';if(data)render();else{$('notice').textContent=errorMessage;$('notice').className='notice error'}}
}
$('refresh').addEventListener('click',refresh);
for(const [id,fn,event] of [['circuitSearch',renderCircuits,'input'],['assetSearch',renderAssets,'input'],['assetType',renderAssets,'change'],['fileSearch',renderAssets,'input'],['featureSearch',renderFeatures,'input'],['featureState',renderFeatures,'change']])$(id).addEventListener(event,()=>{if(base&&data)fn()});
refresh();setInterval(()=>{if(!document.hidden)refresh()},20000);
