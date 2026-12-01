"""Original 2026 wheel meshes measured against February Bahrain pit photographs.
External face differentiation, closed airflow path, black annular flange and
independent center-lock nuts. The profiles are visual estimates, not OEM CAD.
Reference photographs: AMS gallery 2271696–2271706; Carpentiers F1i 26 Feb 2026.
"""
import math
import numpy as np
# count, closing panel depth, width, spoke sweep, face architecture, material.
PROFILES={
 'sf26_active':((0,.010,1,0,'dished','carbon'),(9,.034,1.00,1,'spoke','carbon')),
 'rb22_active':((9,.022,.58,0,'molded','carbon'),(0,.009,1,0,'dished','carbon')),
 'w17_active':((7,.035,1.00,4,'spoke','metal'),(7,.034,1.0,2,'spoke','metal')),
 'mcl40_active':((6,.041,1.25,3,'spoke','carbon'),(6,.012,1.15,0,'molded','carbon')),
 'r26_active':((10,.035,1.09,0,'molded','metal'),(8,.013,.85,0,'recess','metal')),
 'amr26_variant':((6,.015,.58,0,'molded','carbon'),(6,.008,.55,0,'molded','carbon')),
 'a526_variant':((0,.014,1,0,'dished','carbon'),(9,.033,1.00,3,'spoke','carbon')),
 'fw48_variant':((0,.010,1,0,'dished','carbon'),(5,.006,.45,0,'molded','metal')),
 'vf26_variant':((8,.034,.76,0,'double','carbon'),(9,.034,1.0,1,'spoke','carbon')),
 'vcarb03_variant':((0,.010,1,0,'dished','white'),(0,.009,1,0,'dished','white')),
 'mac26_variant':((0,.009,1,0,'dished','carbon'),(0,.008,1,0,'dished','carbon')),
 'custom_variant':((12,.028,.8,10,'spoke','carbon'),(10,.024,.83,0,'spoke','metal')),
}
# Observed outer rings and nuts. No texture from a reference photograph is used.
RINGS={'rb22_active':'blue','mcl40_active':'cyan','fw48_variant':'purple','vcarb03_variant':'white'}
NUTS={'sf26_active':'gold','rb22_active':'gold','mcl40_active':'gold','r26_active':'gold','amr26_variant':'lime','mac26_variant':'red','w17_active':'red','a526_variant':'lime','vf26_variant':'gold','fw48_variant':'lime','vcarb03_variant':'red'}

def closed_rim(legacy,side,profile,model='',axle=0):
    ribs,recess,width,sweep,style,surface=profile
    lo,hi=legacy.min(0),legacy.max(0)
    edge=float(hi[0] if side>0 else -lo[0]);back=float(-lo[0] if side>0 else hi[0])
    radius=min(.248,float(min(hi[1],hi[2],-lo[1],-lo[2])))
    face=edge-.019;inner=face-recess;far=-back+.005;hub=.052;outer=radius-.034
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
    m='wheel_metal';disc='wheel_disc_'+surface;carbon='wheel_outer_carbon'
    # Deep metallic barrel and separate continuous carbon sealing ring (not a
    # single grey cylinder). Outer flange remains concentric with the tyre.
    band(m,far,radius-.009,edge-.009,radius-.009)
    band(carbon,edge-.009,radius-.009,edge-.002,radius-.017)
    band(carbon,edge-.002,radius-.017,edge-.004,radius-.024)
    band(carbon,edge-.004,radius-.024,face+.002,outer)
    band(m,face+.002,outer,inner,outer-.008)
    if model in RINGS:
        c='wheel_accent_'+RINGS[model]
        band(c,edge-.0028,radius-.020,edge-.0045,radius-.027)
    # Closing disc: true continuous panel with radial dishing. Molded faces
    # use smooth concave lobes, NOT protruding strips or open holes.
    segments=120 if ribs else 96
    nrad=7 if ribs else 5
    def x_at(r,a):
        f=(r-hub)/(outer-.008-hub);f=max(0,min(1,f))
        x=inner+.004*math.sin(math.pi*f)
        if style in ('molded','recess') and ribs:
            phase=ribs*(a-math.radians(sweep)*f)
            raised=(.5+.5*math.cos(phase))**(3.5 if style=='molded' else 1.1)
            if style=='recess':raised=1-(.5-.5*math.cos(phase))**3
            x+=recess*.85*raised*math.sin(math.pi*f)**.7
        return x
    def disc_normal(r,a):
        # Smooth shading on molded magnesium/carbon instead of faceted triangular highlights.
        dr=.00005;da=.0005
        u=np.subtract(p(x_at(r+dr,a),r+dr,a),p(x_at(r-dr,a),r-dr,a))
        v=np.subtract(p(x_at(r,a+da),r,a+da),p(x_at(r,a-da),r,a-da))
        n=np.cross(u,v);l=np.linalg.norm(n)
        if n[0]*side<0:n=-n
        return n/max(1e-9,l)
    for j in range(nrad):
        r0=hub+(outer-.008-hub)*j/nrad;r1=hub+(outer-.008-hub)*(j+1)/nrad
        for i in range(segments):
            a0=i*math.tau/segments;a1=(i+1)*math.tau/segments
            coords=[(r0,a0),(r0,a1),(r1,a1),(r1,a0)]
            if side>0:coords=coords[::-1]
            vv,nn=meshes.setdefault(disc,([],[]))
            for k in (0,1,2,0,2,3):
                r,a=coords[k];vv.append(p(x_at(r,a),r,a));nn.append(disc_normal(r,a))
    band(disc,inner,hub,inner,0)
    band(m,far,radius-.009,far,radius-.035)
    # Bevel visible spokes over a recessed closure, each broadened at the hub
    # and rim, much thicker than the previous sparse straight-line ribs.
    if style in ('spoke','double'):
        for k in range(ribs):
            a=k*math.tau/ribs; angles=[a] if style=='spoke' else [a-.079,a+.079]
            for angle in angles:
                sw=width*(.50 if style=='double' else 1)
                stations=[(hub*.94,.20*sw),(hub+.025,.14*sw),(radius*.60,.095*sw),(outer-.025,.080*sw),(outer+.001,.12*sw)]
                for (r0,w0),(r1,w1) in zip(stations,stations[1:]):
                    def turn(r):return angle+math.radians(sweep)*(r-hub)/(outer-hub)
                    def q(x,r,w,sign):return p(x,r,turn(r)+sign*w)
                    top=face-.003;bottom=inner-.002
                    vs=[q(top,r0,w0,-1),q(top,r0,w0,1),q(top,r1,w1,1),q(top,r1,w1,-1)]
                    bs=[q(bottom,r0,w0*1.28,-1),q(bottom,r0,w0*1.28,1),q(bottom,r1,w1*1.28,1),q(bottom,r1,w1*1.28,-1)]
                    if side>0:vs=vs[::-1];bs=bs[::-1]
                    quad(m,*vs)
                    for i in range(4):quad(m,vs[i],bs[i],bs[(i+1)%4],vs[(i+1)%4])
    if model=='amr26_variant' and ribs:
        for k in range(ribs):
            a=k*math.tau/ribs;r0=outer*.62;r1=outer*.73;w=.019
            q=[p(x_at(r0,a)+.001,r0,a-w),p(x_at(r0,a)+.001,r0,a+w),p(x_at(r1,a)+.001,r1,a+w),p(x_at(r1,a)+.001,r1,a-w)]
            if side>0:q=q[::-1]
            quad('wheel_accent_lime',*q)
    # Distinct machined center-lock and coloured ring, instead of a large silver cone.
    band(m,inner,hub+.006,face+.002,hub-.005)
    band(carbon,face+.002,hub-.005,face+.003,.032)
    nut='wheel_accent_'+NUTS.get(model,'gold')
    band(nut,face+.003,.035,face+.004,.029,48)
    band(m,face+.004,.029,face+.013,.024,12)
    band(m,face+.013,.024,face+.013,0,12)
    result={}
    for mat,(vs,ns) in meshes.items():
        v=np.asarray(vs,np.float32);n=np.asarray(ns,np.float32);t=np.arange(len(v),dtype=np.uint32).reshape(-1,3)
        assert np.ptp(v[:,0])<=hi[0]-lo[0]+.002
        result[mat]=(v,n,t)
    return result
