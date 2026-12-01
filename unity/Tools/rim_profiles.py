"""Reference-inspired 2026 closed wheel faces. Original meshes, not OEM CAD.
The FIA requires an annular disc and a closed rim cavity; use separate front/rear
profiles with recessed/flush cover + raised ribs instead of see-through spokes.
"""
import math
import numpy as np
# front, rear: raised ribs, cover recess (m), spoke width, sweep deg, surface
PROFILES={
 'sf26_active':((0,.003,.9,0,'carbon'),(9,.016,.95,2,'carbon')),
 'rb22_active':((9,.003,.62,4,'metal'),(9,.002,.55,0,'metal')),
 'w17_active':((7,.005,1.12,7,'metal'),(7,.009,1.0,4,'metal')),
 'mcl40_active':((6,.019,1.25,5,'carbon'),(6,.004,1.08,2,'carbon')),
 'r26_active':((10,.009,.88,0,'metal'),(8,.005,.65,0,'metal')),
 'amr26_variant':((7,.007,.9,0,'metal'),(0,.002,1,0,'metal')),
 'a526_variant':((0,.003,1,0,'carbon'),(9,.016,1.08,5,'carbon')),
 'fw48_variant':((0,.003,1,0,'carbon'),(5,.003,.53,0,'metal')),
 'vf26_variant':((8,.018,.95,1,'carbon'),(9,.016,.95,2,'carbon')),
 'vcarb03_variant':((0,.003,1,0,'white'),(0,.004,1,0,'white')),
 'mac26_variant':((0,.004,1,0,'metal'),(0,.003,1,0,'metal')),
 'custom_variant':((12,.014,.7,10,'carbon'),(10,.01,.83,0,'metal')),
}
def closed_rim(legacy,side,profile):
    ribs,recess,width,sweep,surface=profile
    lo,hi=legacy.min(0),legacy.max(0)
    edge=float(hi[0] if side>0 else -lo[0]);back=float(-lo[0] if side>0 else hi[0])
    radius=min(.248,float(min(hi[1],hi[2],-lo[1],-lo[2])))
    face=edge-.018;inner=face-recess;far=-back+.005;hub=.057
    meshes={}
    def add(material,a,b,c):
        n=np.cross(np.subtract(b,a),np.subtract(c,a));l=np.linalg.norm(n)
        if l<1e-10:return
        v,ns=meshes.setdefault(material,([],[]));v.extend([a,b,c]);ns.extend([n/l]*3)
    def quad(m,a,b,c,d):add(m,a,b,c);add(m,a,c,d)
    def p(x,r,a):return (side*x,r*math.cos(a),r*math.sin(a))
    def band(m,x1,r1,x2,r2,segments=96):
        for i in range(segments):
            a=i*math.tau/segments;b=(i+1)*math.tau/segments
            q=[p(x1,r1,a),p(x1,r1,b),p(x2,r2,b),p(x2,r2,a)]
            if side<0:q=q[::-1]
            quad(m,*q)
    m='wheel_metal';disc='wheel_disc_'+surface
    # Annular outer rim + recessed continuous close-out panel. No holes
    # through the face, even between ribs. Keep brake mesh behind original.
    band(m,far,radius-.009,edge-.002,radius-.009)
    band(m,edge-.002,radius-.009,edge-.002,radius-.025)
    band(m,edge-.002,radius-.025,face,radius-.034)
    band(m,face,radius-.034,inner,radius-.041)
    band(disc,inner,radius-.041,inner,hub*.87)
    band(disc,inner,hub*.87,inner,0)
    band(m,far,radius-.009,far,radius-.035)
    # Recessed center and wheel nut, with a continuous metal lip.
    band(m,inner,hub+.008,face+.002,hub)
    band(m,face+.002,hub,face+.004,.030,48)
    band(m,face+.004,.03,face+.010,.025,12)
    band(m,face+.010,.025,face+.010,0,12)
    # Raised molded/forged ribs on the closed shell, thick enough to read at distance.
    for k in range(ribs):
        a=k*math.tau/ribs;turn=math.radians(sweep)
        r0=hub*.90;r1=radius-.028;w0=.18*width;w1=.097*width
        q=[p(face-.005,r0,a-w0),p(face-.005,r0,a+w0),p(face,r1,a+turn+w1),p(face,r1,a+turn-w1)]
        b=[(side*(inner-.003),y,z) for _,y,z in q]
        if side<0:q=q[::-1];b=b[::-1]
        quad(m,*q)
        for i in range(4):quad(m,q[i],b[i],b[(i+1)%4],q[(i+1)%4])
    result={}
    for mat,(vs,ns) in meshes.items():
        v=np.asarray(vs,np.float32);n=np.asarray(ns,np.float32);t=np.arange(len(v),dtype=np.uint32).reshape(-1,3)
        assert np.ptp(v[:,0])<=hi[0]-lo[0]+.002
        result[mat]=(v,n,t)
    return result
