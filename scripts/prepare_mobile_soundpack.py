#!/usr/bin/env python3
"""Create short, PCM mobile loops from the already supplied recording archive.
No synthesized engine audio. Every output references exact source hash and time window."""
import argparse,collections,concurrent.futures,hashlib,json,math,subprocess,wave,zipfile
from pathlib import Path
import numpy as np
from scipy import signal
SR=24000
ANCHORS={"idle":4200,"low":6500,"mid":8900,"high":11400,"coast":8500}
CATEGORIES={"idle","low","mid","high","power","coast"}
def decode(path):
    b=subprocess.check_output(["ffmpeg","-v","error","-threads","1","-i",str(path),"-ac","1","-ar",str(SR),"-f","f32le","pipe:1"])
    return np.frombuffer(b,dtype="<f4").copy()
def pitch(x):
    x=x-x.mean(); n=len(x)
    corr=signal.fftconvolve(x,x[::-1],mode="full")[n-1:]
    if corr[0]<1e-8:return 0.,0.
    lo=int(SR/740);hi=int(SR/135)
    peaks,_=signal.find_peaks(corr[lo:hi+1])
    if not len(peaks):return 0.,0.
    lag=peaks+lo;strength=corr[lag]/corr[0]
    # Prefer first credible periodicity rather than an arbitrary subharmonic.
    best=np.max(strength);eligible=lag[strength>=max(.22,best*.87)]
    if not len(eligible):return 0.,float(best)
    l=int(eligible[0]);return SR/l,float(corr[l]/corr[0])
def inspect(item,path):
    y=decode(path);w=int(.86*SR);hop=int(.40*SR);found=[]
    if len(y)<w:return item,found
    for i in range(0,len(y)-w+1,hop):
        x=y[i:i+w];r=float(np.sqrt(np.mean(x*x)))
        if r<.009:continue
        f,qual=pitch(x)
        if f==0:continue
        parts=[pitch(x[k*w//3:(k+1)*w//3])[0] for k in range(3)]
        if min(parts)<=0:continue
        stable=float(np.std(parts)/max(1,np.mean(parts)))
        rms=[float(np.sqrt(np.mean(z*z))) for z in np.array_split(x,4)]
        variation=float(np.std(rms)/max(.0001,np.mean(rms)))
        if qual>.20 and stable<.22 and variation<.65:
            found.append((i,f,qual,stable,variation,r))
    return item,found
def sha(b):return hashlib.sha256(b).hexdigest()
def wav_bytes(x):
    import io
    file=io.BytesIO()
    with wave.open(file,"wb") as w:
        w.setnchannels(1);w.setsampwidth(2);w.setframerate(SR)
        w.writeframes(np.clip(x*32767,-32768,32767).astype("<i2").tobytes())
    return file.getvalue()
def normalize(x,rms=.12,peak=.72):
    x=x-np.mean(x);r=float(np.sqrt(np.mean(x*x)));p=float(np.max(np.abs(x)))
    return x*min(rms/max(r,1e-6),peak/max(p,1e-6),5.)
def loop(y,start):
    x=y[start:start+int(.86*SR)].copy()
    overlap=int(.065*SR);t=np.linspace(0,1,overlap,endpoint=True)
    # Last samples join directly to the original sample at overlap.
    tail=x[-overlap:]*(1-t)+x[:overlap]*t
    x=np.concatenate((x[overlap:-overlap],tail))
    return normalize(x)
def effect(y,seconds):
    n=min(len(y),int(seconds*SR));w=max(1,int(.08*SR))
    if len(y)>n:
        # Densest short part, with 80 ms before the event's onset.
        env=np.convolve(np.abs(y),np.ones(w)/w,mode="valid")
        start=max(0,min(len(y)-n,int(np.argmax(env)) - int(.12*SR)))
    else:start=0
    x=y[start:start+n].copy();fade=min(len(x)//3,int(.025*SR))
    if fade:x[:fade]*=np.linspace(0,1,fade);x[-fade:]*=np.linspace(1,0,fade)
    return normalize(x,.105,.76),start
def main():
    p=argparse.ArgumentParser();p.add_argument("--source",required=True);p.add_argument("--catalog",default="assets/data/soundpack-2026.json");p.add_argument("--out",required=True);p.add_argument("--manifest",default="assets/data/soundpack-mobile.json");p.add_argument("--scratch",required=True)
    a=p.parse_args();root=Path(a.scratch);root.mkdir(parents=True,exist_ok=True)
    catalog=json.loads(Path(a.catalog).read_text());samples=catalog["samples"];assert len(samples)==685
    with zipfile.ZipFile(a.source) as z:
        for s in samples:
            blob=z.read(s["path"]);assert sha(blob)==s["sha256"],s["path"];path=root/s["path"];path.parent.mkdir(parents=True,exist_ok=True);path.write_bytes(blob)
    print("Verified all 685 original sample hashes",flush=True)
    candidates=[s for s in samples if s["category"] in CATEGORIES]
    hashes=collections.Counter(s["sha256"] for s in candidates)
    analyzed=[]
    with concurrent.futures.ThreadPoolExecutor(max_workers=4) as ex:
        for i,r in enumerate(ex.map(lambda s:inspect(s,root/s["path"]),candidates)):
            analyzed.append(r)
            if (i+1)%40==0:print("Analyzed",i+1,"/",len(candidates),flush=True)
    data={};cache={};rows=[]
    def get(s):
        if s["path"] not in cache:cache[s["path"]]=decode(root/s["path"])
        return cache[s["path"]]
    def add(s,profile,view,category,x,offset,f0,anchor):
        name=profile.replace(" ","_")+"/"+view+"-"+category+".wav"
        b=wav_bytes(x);data[name]=b
        estimated=f0*20 if f0 else 0
        # The period estimator may lock to a harmonic, especially with recorded idle.
        # Use a neutral reference band if the measured period lies outside the
        # safe playback-rate window rather than pitch-shifting the recording excessively.
        reference=estimated if not f0 or .72<=anchor/estimated<=1.38 else anchor
        rows.append(dict(profile=profile,view=view,category=category,name=category,path=name,sha256=sha(b),bytes=len(b),channels=1,seconds=round(len(x)/SR,5),rpm=round(reference,2),estimatedRpm=round(estimated,2),rpmCalibrated=bool(f0 and reference!=estimated),anchor=anchor,sourcePath=s["path"],sourceSha256=s["sha256"],sourceOffset=round(offset/SR,4),periodHz=round(f0,2),sourceCategory=s["category"],sourceView=s["view"]))
    for profile in dict.fromkeys(s["profile"] for s in samples):
        for view in ("internal","external"):
            used=[]
            for cat,rpm in ANCHORS.items():
                target=rpm/20
                pool=[]
                for s,windows in analyzed:
                    if s["profile"]!=profile:continue
                    if cat=="coast" and s["category"]!="coast":continue
                    if cat=="idle" and s["category"]!="idle":continue
                    if cat not in ("idle","coast") and s["category"] not in ("low","mid","high","power"):continue
                    for offset,f,q,st,var,r in windows:
                        # Prefer genuine measured pitch and stable sound, distinct source,
                        # correctly labelled and not a shared generic pass-by.
                        err=abs(math.log(f/target))
                        catcost=0 if s["category"]==cat else .42
                        if cat=="high" and s["category"]=="power":catcost=.20
                        viewcost=0 if s["view"]==view else .30
                        repeat=.32 if s["sha256"] in used else 0
                        common=.26 if hashes[s["sha256"]]>1 else 0
                        score=err*3.3+st*4.1+var*1.2+(1-q)*1.7+catcost+viewcost+repeat+common
                        pool.append((score,s,offset,f,q,st))
                if not pool:raise RuntimeError(f"No stable loop {profile}/{view}/{cat}")
                feasible=[row for row in pool if .72<=rpm/(row[3]*20)<=1.38];
                _,s,offset,f,q,st=min(feasible or pool,key=lambda q:q[0]);used.append(s["sha256"])
                add(s,profile,view,cat,loop(get(s),offset),offset,f,rpm)
                print(profile,view,cat,s["name"],"f0",round(f),"quality",round(q,2),flush=True)
            cache.clear()
    effects={"bodywork":.85,"puncture":.36,"skid_ext":1.15,"skid_int":1.15,"tyre_rolling":1.5,"flat_tyre":1.2,"gear_grind":.65,"backfire_int":.42,"backfire_ext":.42}
    for cat,length in effects.items():
        pool=[s for s in samples if s["category"]==cat]
        # Short, explicitly named real recordings. Generic events identical in many banks.
        s=min(pool,key=lambda s:abs(s["seconds"]-length))
        x,offset=effect(get(s),length)
        add(s,"shared","both",cat,x,offset,0,0)
    manifest={"version":2,"sampleRate":SR,"samples":rows}
    Path(a.manifest).write_text(json.dumps(manifest,separators=(",",":")))
    with zipfile.ZipFile(a.out,"w",compression=zipfile.ZIP_DEFLATED,compresslevel=6) as z:
        for name,b in data.items():z.writestr(name,b)
    print("Mobile pack",len(rows),"short recordings",Path(a.out).stat().st_size,"bytes",flush=True)
if __name__=="__main__":main()
