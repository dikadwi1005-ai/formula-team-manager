"""Check actual committed offline sample bank and license references."""
import pathlib,sys,json,hashlib,wave
p=pathlib.Path(sys.argv[1]);m=json.loads((p/'manifest.json').read_text())
expected={'engine_low.wav','engine_mid.wav','engine_high.wav','f1_pass_a.ogg','f1_pass_b.ogg','grandstand.ogg','tyre_lock.ogg','wheelgun.ogg'}
assert set(m)==expected
for name,meta in m.items():
 f=p/name;data=f.read_bytes()
 assert hashlib.sha256(data).hexdigest()==meta['sha256'] and len(data)>4000 and meta['seconds']>.2,(name,meta)
 if name.endswith('.wav'):
  with wave.open(str(f)) as w:
   assert w.getnchannels()==1 and w.getframerate()==44100 and w.getsampwidth()==2 and w.getnframes()>4000
 else:assert data[:4]==b'OggS'
credits=(p/'ATTRIBUTION.txt').read_text()
assert all(x in credits for x in ('CC BY 4.0','CC0','752118','752264','678544','271337','458855','supplier and car model unspecified'))
print('PASS 8 recorded audio resources with hash, encoding and attribution')
