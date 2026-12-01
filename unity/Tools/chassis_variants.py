"""Original visual engineering variants of the five CC-BY source models.
This is not manufacturer CAD: the variants are different nose/sidepod/engine
cover lofts and original machined wheel rims, retaining the licensed source
tyres, aero hinges, halo, safety lenses and wheel/hub positions.
"""
import math
import numpy as np
# base, sidepod width delta, taper, nose width delta, upper cover height m,
# rim spoke count, spoke sweep degrees, radial spoke width
VARIANTS={
    'amr26_variant':('mcl40',-.145,.07,.18,.045,10,14,.72),
    'a526_variant':('w17',.065,-.05,-.12,-.025,8,-18,.92),
    'fw48_variant':('w17',-.085,.04,-.06,.012,12,6,.68),
    'vf26_variant':('sf26',.045,-.07,.08,-.017,9,0,1.02),
    'vcarb03_variant':('rb22',-.045,.055,-.09,.022,11,-11,.74),
    'mac26_variant':('sf26',-.075,-.055,-.16,.034,7,18,.98),
    'custom_variant':('r26',-.05,.035,.045,.018,13,10,.65),
}
def smooth(x):
    x=np.clip(x,0,1);return x*x*(3-2*x)
def window(x,lo,hi,fade):
    return smooth((x-lo)/fade)*smooth((hi-x)/fade)
def deform(points,spec):
    _,width,taper,nose,top,*_=spec
    v=np.asarray(points,dtype=np.float32);x,y,z=v.T
    # Smooth, bounded field on the sidepod shell. Floor edges and suspension
    # pickup heights are preserved; all material seams use the same mapping.
    side=window(abs(x),.19,.82,.18)*window(y,.145,.87,.20)*window(z,-1.46,.66,.40)
    front=window(abs(x),0,.38,.08)*window(y,.27,.76,.15)*window(z,.85,2.45,.25)
    cover=window(abs(x),0,.40,.12)*window(y,.71,1.13,.12)*window(z,-1.9,-.16,.35)
    result=v.copy()
    result[:,0]*=1+side*(width+taper*np.clip(-z,-1,1))+front*nose
    result[:,1]+=cover*top
    return result
def warped(v,n,spec):
    p=deform(v,spec)
    # Inverse-transpose of the deformation field Jacobian, not stale lighting.
    eps=.0005;J=[]
    for axis in range(3):
        delta=np.zeros(3,np.float32);delta[axis]=eps
        J.append((deform(v+delta,spec)-deform(v-delta,spec))/(2*eps))
    J=np.stack(J,axis=2)
    nn=np.linalg.solve(J.transpose(0,2,1),n[:,:,None])[:,:,0]
    nn/=np.maximum(1e-8,np.linalg.norm(nn,axis=1,keepdims=True))
    return p.astype(np.float32),nn.astype(np.float32)

def rim(legacy,side,spec):
    _,_,_,_,_,spokes,sweep,width=spec
    # x is the axle. Derive the full width and radial seat from the existing
    # rim/tyre, keeping the new metal entirely inside the existing wheel bounds.
    lo,hi=legacy.min(0),legacy.max(0)
    edge=float(hi[0] if side>0 else -lo[0])
    back=float(-lo[0] if side>0 else hi[0])
    radius=min(.251,float(min(hi[1],hi[2],-lo[1],-lo[2])))
    face=edge-.023;inside=face-.026;far=-back+.005;hub=.057
    verts=[];norms=[]
    def tri(a,b,c):
        n=np.cross(np.subtract(b,a),np.subtract(c,a));l=np.linalg.norm(n)
        if l<1e-9:return
        verts.extend([a,b,c]);norms.extend([n/l]*3)
    def quad(a,b,c,d):tri(a,b,c);tri(a,c,d)
    def p(x,r,a):return (side*x,r*math.cos(a),r*math.sin(a))
    def band(x1,r1,x2,r2,segments=64):
        # The mirrored rims retain the same angular spoke pattern (not handed).
        for i in range(segments):
            a=i*math.tau/segments;b=(i+1)*math.tau/segments
            q=[p(x1,r1,a),p(x1,r1,b),p(x2,r2,b),p(x2,r2,a)]
            if side<0:q=q[::-1]
            quad(*q)
    # Continuous wheel barrel, bead seat and recessed turned outer flange.
    band(far,radius-.012,edge-.003,radius-.012)
    band(edge-.003,radius-.012,edge-.003,radius-.025)
    band(edge-.003,radius-.025,face,radius-.033)
    band(face,radius-.033,far,radius-.047)
    band(far,radius-.047,far,radius-.012)
    # Central hub cone/fastener. Closed faces to avoid holes at the axle.
    band(inside,hub+.006,face+.004,hub)
    band(face+.004,hub,face+.006,.027,36)
    band(face+.006,.027,face+.018,.022,36)
    band(face+.018,.022,face+.018,0,36)
    # Sculpted swept spoke solids attach to the hub and inner rim, each with
    # tapered cross-section. Brakes remain the distinct source mesh behind.
    for k in range(spokes):
        a=k*math.tau/spokes;turn=math.radians(sweep)
        r0=hub*.91;r1=radius-.030
        w0=.18*width;w1=.052*width
        q=[p(face-.010,r0,a-w0),p(face-.010,r0,a+w0),p(face-.002,r1,a+turn+w1),p(face-.002,r1,a+turn-w1)]
        b=[(x-side*.020,y,z) for x,y,z in q]
        if side<0:q=q[::-1];b=b[::-1]
        quad(*q);quad(*b[::-1])
        for i in range(4):quad(q[i],b[i],b[(i+1)%4],q[(i+1)%4])
    v=np.array(verts,dtype=np.float32);n=np.array(norms,dtype=np.float32);t=np.arange(len(v),dtype=np.uint32).reshape(-1,3)
    assert len(t)>500 and np.ptp(v[:,0])<=hi[0]-lo[0]+.002
    return v,n,t
