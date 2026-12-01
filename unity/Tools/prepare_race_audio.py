"""Bake CC-licensed race audio from the original public listening previews.
The files committed under assets/audio are the resulting offline samples;
no network access is needed at build/play time. Source ID, author and license
are listed in assets/audio/ATTRIBUTION.txt. Real audio but NOT supplier-specific
2026 recordings. Loop RPMs are playback calibrations, not measured telemetry.
"""
import argparse,subprocess,wave,pathlib,numpy as np,json,hashlib
p=argparse.ArgumentParser();p.add_argument('--source',type=pathlib.Path,required=True);p.add_argument('--out',type=pathlib.Path,required=True);a=p.parse_args();a.out.mkdir(exist_ok=True,parents=True)
R=44100
def read(name):
 x=subprocess.check_output(['ffmpeg','-v','error','-i',str(a.source/(name+'.mp3')),'-f','f32le','-ac','1','-ar',str(R),'-'])
 return np.frombuffer(x,np.float32).astype(np.float64)
def save(name,x,peak=.78):
 x=np.asarray(x);x=x-np.mean(x);x=x/max(.00001,np.max(abs(x)))*peak
 with wave.open(str(a.out/(name+'.wav')),'wb') as w:
  w.setnchannels(1);w.setsampwidth(2);w.setframerate(R);w.writeframes(np.round(x*32767).astype('<i2').tobytes())
def slice_(x,start,duration):return x[round(start*R):round((start+duration)*R)].copy()
def loop(x,start,duration,fade=.024):
 x=slice_(x,start,duration);n=round(fade*R);r=np.linspace(0,1,n);blend=x[-n:]*(1-r)+x[:n]*r
 return np.concatenate([blend,x[n:-n]])
def ends(x,fade=.055):
 x=x.copy();n=min(len(x)//4,int(fade*R));x[:n]*=np.linspace(0,1,n);x[-n:]*=np.linspace(1,0,n);return x
track=read('f1-track-752118');second=read('race_pass_2')
# Distinct, stable, bright/fuller sections. Playback crossfades with target RPM.
# Short loops preserve recorded spectral/combustion texture; no synthesized waves.
save('engine_low',loop(second,3.35,.30),.66)
save('engine_mid',loop(track,4.05,.29),.72)
save('engine_high',loop(track,2.82,.30),.74)
save('f1_pass_a',ends(track),.82);save('f1_pass_b',ends(second),.82)
crowd=read('crowd');save('grandstand',loop(crowd,.4,12,.8),.60)
save('tyre_lock',ends(slice_(read('tyre_skid'),.15,2.8)),.75)
save('wheelgun',ends(slice_(read('wheelgun'),2.5,1.1)),.70)
for name in ('f1_pass_a','f1_pass_b','grandstand','tyre_lock','wheelgun'):
 f=a.out/(name+'.wav');subprocess.run(['ffmpeg','-v','error','-y','-i',str(f),'-c:a','libvorbis','-q:a','5',str(a.out/(name+'.ogg'))],check=True);f.unlink()
manifest={}
for f in sorted(list(a.out.glob('*.wav'))+list(a.out.glob('*.ogg'))):
 duration=float(subprocess.check_output(['ffprobe','-v','error','-show_entries','format=duration','-of','default=noprint_wrappers=1:nokey=1',str(f)]))
 manifest[f.name]={'sha256':hashlib.sha256(f.read_bytes()).hexdigest(),'seconds':round(duration,4)}
(a.out/'manifest.json').write_text(json.dumps(manifest,indent=2)+'\n')
