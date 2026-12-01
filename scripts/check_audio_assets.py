"""Check actual committed offline sample bank and license references."""
import pathlib,sys,json,hashlib,wave,math,struct
p=pathlib.Path(sys.argv[1]);m=json.loads((p/'manifest.json').read_text())
families=('mercedes','ferrari','rbpt_ford','honda','audi')
layers={'low':6000,'mid':8500,'high':11000}
bank={f'{family}_{layer}.wav':rpm for family in families for layer,rpm in layers.items()}
expected={'engine_low.wav','engine_mid.wav','engine_high.wav','f1_pass_a.ogg','f1_pass_b.ogg','grandstand.ogg','tyre_lock.ogg','wheelgun.ogg'}|set(bank)
assert set(m)==expected
for name,meta in m.items():
 f=p/name;data=f.read_bytes()
 assert hashlib.sha256(data).hexdigest()==meta['sha256'] and len(data)>4000 and meta['seconds']>.2,(name,meta)
 if name.endswith('.wav'):
  with wave.open(str(f)) as w:
   assert w.getnchannels()==1 and w.getframerate()==44100 and w.getsampwidth()==2 and w.getnframes()>4000
   if name in bank:
    assert w.getnframes()>=17640 and abs(w.getnframes()/44100-meta['seconds'])<.0001
    assert meta['reference_rpm']==bank[name] and meta['family_is_approximation'] is True
    assert meta['recorded_source'] in ('f1_pass_a.ogg','f1_pass_b.ogg')
    x=struct.unpack('<'+'h'*w.getnframes(),w.readframes(w.getnframes()))
    rms=math.sqrt(sum(v*v for v in x)/len(x))/32768
    assert .10<rms<.13 and max(map(abs,x))/32768<.80 and abs(x[-1]-x[0])/32768<.04,(name,rms)
 else:assert data[:4]==b'OggS'
assert len({m[n]['sha256'] for n in bank})==15,'Supplier and RPM loops must use distinct waveforms'
assert len({(m[n]['recorded_source'],tuple(m[n]['source_range_s'])) for n in bank})==5
credits=(p/'ATTRIBUTION.txt').read_text()
assert all(x in credits for x in ('CC BY 4.0','CC0','752118','752264','678544','271337','458855','supplier and car model unspecified','approximations'))
print('PASS 23 recorded audio resources, including 15 distinct seamless PCM loops, hashes and attribution')
