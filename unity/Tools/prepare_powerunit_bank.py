"""Build five *approximate* 2026 playback families from existing credited 2024 recordings.
Never use these to claim the source cars were identified. Each family is a distinct
recorded pass; harmonic-guided time warping aligns its loop to a reference RPM.
The original full recordings remain unchanged. Requires scipy, numpy and ffmpeg.
"""
import pathlib,subprocess,wave,json,hashlib
import numpy as np
from scipy.ndimage import gaussian_filter1d
from scipy.signal import butter,sosfiltfilt

R=44100
ROOT=pathlib.Path(__file__).resolve().parents[2]/'assets/audio'
FAMILIES={
 'mercedes':('f1_pass_a.ogg',.32,1.09),
 'ferrari':('f1_pass_a.ogg',2.57,3.37),
 'rbpt_ford':('f1_pass_b.ogg',.08,.88),
 'honda':('f1_pass_b.ogg',1.72,2.53),
 'audi':('f1_pass_b.ogg',3.15,3.96),
}
LEVELS={'low':6000,'mid':8500,'high':11000}
def read(path):
 return np.frombuffer(subprocess.check_output(['ffmpeg','-v','error','-i',str(path),'-f','f32le','-ac','1','-ar',str(R),'-']),np.float32).astype(np.float64)
def save(path,x):
 with wave.open(str(path),'wb') as w:
  w.setnchannels(1);w.setsampwidth(2);w.setframerate(R);w.writeframes(np.round(np.clip(x,-1,1)*32767).astype('<i2').tobytes())
def pitch_track(x):
 # Track the prominent half-order across its second/third/fourth harmonics.
 # This is a calibration for playback, not measured F1 telemetry.
 centers=np.arange(0,len(x),441); candidates=np.arange(205,341,1)
 taper=np.hanning(5292);freq=np.fft.rfftfreq(32768,1/R);padded=np.pad(x,(2646,2646),mode='reflect')
 pitch=[]
 for c in centers:
  p=np.abs(np.fft.rfft(padded[c:c+5292]*taper,n=32768))
  p=np.log1p(p)
  score=sum(np.interp(candidates*h,freq,p)*w for h,w in [(1,.7),(2,1.4),(3,1.15),(4,.6),(5,.25)])
  pitch.append(float(candidates[np.argmax(score)]))
 return np.interp(np.arange(len(x)),centers,gaussian_filter1d(pitch,4))
def loop(x,rpm):
 # Pitch stabilize the actual recording; retain its combustion noise and texture.
 f=pitch_track(x);target=rpm/40
 cumulative=np.r_[0,np.cumsum(f[:-1]/target)]
 y=np.interp(np.arange(int(cumulative[-1])),cumulative,x)
 # Remove wind/rumble but keep the real harmonic content; dynamics, not oscillator.
 y=sosfiltfilt(butter(2,[78,7200 if rpm==11000 else 6000 if rpm==8500 else 4600],fs=R,btype='bandpass',output='sos'),y)
 # Equalize envelope slowly so a recorded pass-by volume swell doesn't repeat.
 envelope=np.sqrt(gaussian_filter1d(y*y,800)+1e-7)
 y=y/np.maximum(envelope,.025)
 # Take whole-ish cycles. Align the end crossfade with the beginning by correlation.
 n=min(round(.065*R),len(y)//7);start=round(.035*R);end=len(y)-round(.035*R)
 if end-start<n*3:raise ValueError('recording too short')
 period=max(1,round(R/target));first=y[start:start+n]
 cand=range(max(start+n*3,end-period*3),end+1)
 end=max(cand,key=lambda e:float(np.dot(first,y[e-n:e])/(np.linalg.norm(first)*np.linalg.norm(y[e-n:e])+1e-8)))
 raw=y[start:end];r=np.linspace(0,1,n);r=r*r*(3-2*r)
 # Smoothly crossfade end into beginning; seam connects adjacent original samples.
 result=np.r_[raw[-n:]*(1-r)+raw[:n]*r,raw[n:-n]]
 result-=np.mean(result);result*=min(.115/(np.sqrt(np.mean(result**2))+1e-8),.78/(np.max(np.abs(result))+1e-8))
 if len(result)<R*.40:raise ValueError('loop too short')
 return result
def main():
 manifest=json.loads((ROOT/'manifest.json').read_text())
 for family,(source,a,b) in FAMILIES.items():
  x=read(ROOT/source)[round(a*R):round(b*R)]
  for layer,rpm in LEVELS.items():
   y=loop(x,rpm)
   path=ROOT/f'{family}_{layer}.wav';save(path,y)
   manifest[path.name]={'sha256':hashlib.sha256(path.read_bytes()).hexdigest(),'seconds':round(len(y)/R,4),'reference_rpm':rpm,'recorded_source':source,'source_range_s':[a,b],'family_is_approximation':True}
 (ROOT/'manifest.json').write_text(json.dumps(manifest,indent=2,sort_keys=True)+'\n')
if __name__=='__main__':main()
