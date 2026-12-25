"""Original 2026 forged multi-spoke F1 wheel meshes with recessed aero backing,
stepped outer barrel lip, team-matched pinstripe rings, and anodized center-lock nuts."""
import math
import numpy as np

# (spoke_count, recess_depth, spoke_width, spoke_sweep_deg, face_style, disc_material)
# Every chassis uses sculpted multi-spoke or twin-spoke forged alloy wheels front & rear
# over a closed recessed aero disc so rims look sharp and authentic at showcase distance.
PROFILES={
 'sf26_active':((10,.034,.92,2,'spoke','carbon'),(10,.036,.96,1,'spoke','carbon')),
 'rb22_active':((7,.035,.88,3,'double','carbon'),(7,.037,.92,2,'double','carbon')),
 'w17_active':((8,.036,.96,4,'spoke','metal'),(8,.036,.98,2,'spoke','metal')),
 'mcl40_active':((6,.038,1.08,3,'double','carbon'),(6,.035,1.04,2,'double','carbon')),
 'r26_active':((10,.035,.94,-2,'spoke','metal'),(9,.034,.90,-1,'spoke','metal')),
 'amr26_variant':((7,.034,.92,5,'spoke','carbon'),(7,.032,.90,3,'spoke','carbon')),
 'a526_variant':((9,.035,.95,4,'spoke','carbon'),(9,.033,.92,3,'spoke','carbon')),
 'fw48_variant':((8,.033,.88,0,'double','metal'),(8,.031,.86,0,'double','metal')),
 'vf26_variant':((6,.036,.84,2,'double','carbon'),(9,.034,.96,1,'spoke','carbon')),
 'vcarb03_variant':((10,.033,.90,3,'spoke','white'),(10,.031,.88,2,'spoke','white')),
 'mac26_variant':((11,.035,.86,0,'spoke','carbon'),(11,.033,.84,0,'spoke','carbon')),
 'custom_variant':((12,.034,.82,8,'spoke','carbon'),(10,.032,.84,4,'spoke','metal')),
}
RINGS={
 'sf26_active':'red',
 'rb22_active':'gold',
 'w17_active':'cyan',
 'mcl40_active':'gold',
 'r26_active':'red',
 'amr26_variant':'lime',
 'a526_variant':'blue',
 'fw48_variant':'blue',
 'vf26_variant':'red',
 'vcarb03_variant':'white',
 'mac26_variant':'gold',
 'custom_variant':'cyan',
}
NUTS={
 'sf26_active':'gold',
 'rb22_active':'red',
 'mcl40_active':'cyan',
 'r26_active':'red',
 'amr26_variant':'lime',
 'mac26_variant':'gold',
 'w17_active':'red',
 'a526_variant':'lime',
 'vf26_variant':'red',
 'fw48_variant':'gold',
 'vcarb03_variant':'red',
 'custom_variant':'gold',
}

def closed_rim(legacy,side,profile,model='',axle=0):
    ribs,recess,width,sweep,style,surface=profile
    lo,hi=legacy.min(0),legacy.max(0)
    edge=float(hi[0] if side>0 else -lo[0]);back=float(-lo[0] if side>0 else hi[0])
    radius=min(.248,float(min(hi[1],hi[2],-lo[1],-lo[2])))
    face=edge-.015;inner=face-recess;far=-back+.005;hub=.054;outer=radius-.026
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
    # Stepped forged metallic barrel + crisp carbon bead flange + recessed inner barrel
    band(m,far,radius-.008,edge-.010,radius-.008)
    band(carbon,edge-.010,radius-.008,edge-.002,radius-.014)
    band(m,edge-.002,radius-.014,edge-.003,radius-.022)
    band(carbon,edge-.003,radius-.022,face+.001,outer)
    band(m,face+.001,outer,inner,outer-.010)
    if model in RINGS:
        c='wheel_accent_'+RINGS[model]
        band(c,edge-.0012,radius-.013,edge-.0032,radius-.024)
    # Closed concave aero backing disc behind the forged spokes
    segments=120 if ribs else 96
    nrad=7 if ribs else 5
    def x_at(r,a):
        f=(r-hub)/(outer-.010-hub);f=max(0,min(1,f))
        x=inner+.005*math.sin(math.pi*f)
        if style in ('molded','recess') and ribs:
            phase=ribs*(a-math.radians(sweep)*f)
            raised=(.5+.5*math.cos(phase))**(3.5 if style=='molded' else 1.1)
            if style=='recess':raised=1-(.5-.5*math.cos(phase))**3
            x+=recess*.85*raised*math.sin(math.pi*f)**.7
        return x
    def disc_normal(r,a):
        dr=.00005;da=.0005
        u=np.subtract(p(x_at(r+dr,a),r+dr,a),p(x_at(r-dr,a),r-dr,a))
        v=np.subtract(p(x_at(r,a+da),r,a+da),p(x_at(r,a-da),r,a-da))
        n=np.cross(u,v);l=np.linalg.norm(n)
        if n[0]*side<0:n=-n
        return n/max(1e-9,l)
    for j in range(nrad):
        r0=hub+(outer-.010-hub)*j/nrad;r1=hub+(outer-.010-hub)*(j+1)/nrad
        for i in range(segments):
            a0=i*math.tau/segments;a1=(i+1)*math.tau/segments
            coords=[(r0,a0),(r0,a1),(r1,a1),(r1,a0)]
            if side>0:coords=coords[::-1]
            vv,nn=meshes.setdefault(disc,([],[]))
            for k in (0,1,2,0,2,3):
                r,a=coords[k];vv.append(p(x_at(r,a),r,a));nn.append(disc_normal(r,a))
    band(disc,inner,hub,inner,0)
    band(m,far,radius-.008,far,radius-.036)
    # Sculpted concave forged multi-spoke / twin-spoke geometry (BBS / OZ F1 style)
    if style in ('spoke','double'):
        for k in range(ribs):
            a=k*math.tau/ribs
            angles=[a] if style=='spoke' else [a-.092,a+.092]
            for angle in angles:
                sw=width*(.50 if style=='double' else .92)
                # Bold concave dish profile catching studio highlights clearly from every angle
                stations=[
                    (hub*.96, .165*sw, face-.007),
                    (hub+.028, .120*sw, face-.004),
                    (radius*.56, .084*sw, face),
                    (outer-.020, .078*sw, face+.002),
                    (outer+.002, .118*sw, face+.002),
                ]
                for (r0,w0,t0),(r1,w1,t1) in zip(stations,stations[1:]):
                    def turn(r):return angle+math.radians(sweep)*(r-hub)/(outer-hub)
                    def q(x,r,w,sign):return p(x,r,turn(r)+sign*w)
                    b0=max(inner-.001,t0-.016);b1=max(inner-.001,t1-.016)
                    vs=[q(t0,r0,w0,-1),q(t0,r0,w0,1),q(t1,r1,w1,1),q(t1,r1,w1,-1)]
                    bs=[q(b0,r0,w0*1.24,-1),q(b0,r0,w0*1.24,1),q(b1,r1,w1*1.24,1),q(b1,r1,w1*1.24,-1)]
                    if side>0:vs=vs[::-1];bs=bs[::-1]
                    quad(m,*vs)
                    for i in range(4):quad(m,vs[i],bs[i],bs[(i+1)%4],vs[(i+1)%4])
    # Machined hub pocket + anodized center-lock wheel nut
    band(m,inner,hub+.008,face-.002,hub-.004)
    band(carbon,face-.002,hub-.004,face-.001,.034)
    nut='wheel_accent_'+NUTS.get(model,'gold')
    band(nut,face-.001,.037,face+.003,.030,48)
    band(m,face+.003,.030,face+.012,.022,12)
    band(m,face+.012,.022,face+.012,0,12)
    result={}
    for mat,(vs,ns) in meshes.items():
        v=np.asarray(vs,np.float32);n=np.asarray(ns,np.float32);t=np.arange(len(v),dtype=np.uint32).reshape(-1,3)
        assert np.ptp(v[:,0])<=hi[0]-lo[0]+.002
        result[mat]=(v,n,t)
    return result
