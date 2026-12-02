#!/usr/bin/env python3
"""Verify the optimized archive and exact provenance against the original catalogue."""
import argparse,hashlib,io,json,wave,zipfile
from collections import Counter
from pathlib import Path
import numpy as np
def main():
    p=argparse.ArgumentParser();p.add_argument("pack");p.add_argument("--manifest",default="assets/data/soundpack-mobile.json");p.add_argument("--original",default="assets/data/soundpack-2026.json");a=p.parse_args()
    manifest=json.loads(Path(a.manifest).read_text());original={s["path"]:s for s in json.loads(Path(a.original).read_text())["samples"]}
    assert manifest["version"]==2 and manifest["sampleRate"]==24000 and len(manifest["samples"])==89
    assert len(original)==685
    cats=Counter();peak=0.;fallbacks=0;calibrated=0
    with zipfile.ZipFile(a.pack) as z:
        assert len(z.namelist())==89 and set(z.namelist())=={s["path"] for s in manifest["samples"]}
        for s in manifest["samples"]:
            b=z.read(s["path"]);source=original[s["sourcePath"]];assert source["sha256"]==s["sourceSha256"]
            assert len(b)==s["bytes"] and hashlib.sha256(b).hexdigest()==s["sha256"]
            with wave.open(io.BytesIO(b)) as w:
                assert (w.getnchannels(),w.getsampwidth(),w.getframerate())==(1,2,24000)
                x=np.frombuffer(w.readframes(w.getnframes()),dtype='<i2').astype(float)/32768
            assert abs(len(x)/24000-s["seconds"])<0.00002 and .05<s["seconds"]<=1.6
            assert np.max(np.abs(x))<=.761
            assert np.sqrt(np.mean(x*x))>.012
            peak=max(peak,float(np.max(np.abs(x))));cats[s["category"]]+=1
            if s["profile"]!="shared":
                assert .72-1e-4<=s["anchor"]/s["rpm"]<=1.38+1e-4
                assert s["seconds"]<.85 and source["profile"]==s["profile"]
                assert source["category"] in ({"idle"} if s["category"]=="idle" else {"coast"} if s["category"]=="coast" else {"low","mid","high","power"})
                fallbacks+=source["view"]!=s["view"];calibrated+=s.get("rpmCalibrated",False)
    assert all(cats[c]==16 for c in ("idle","low","mid","high","coast"))
    assert Path(a.pack).stat().st_size<4_000_000
    print("PASS 89/89 source-provenanced PCM hashes, mono format, safe peaks, sample durations, RPM bounds and category routing")
    print("Pack bytes:",Path(a.pack).stat().st_size,"Peak:",round(peak,4),"Perspective fallbacks:",fallbacks,"Calibrated reference bands:",calibrated)
if __name__=="__main__":main()
