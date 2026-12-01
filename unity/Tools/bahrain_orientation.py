"""Correct the right-handed AC3D frame for left-handed Unity.
FIA diagram orientation: main straight vertical left, travel up, then right at T1.
Keep the legacy geographic frame only for source footprint and DEM fitting.
"""
import base64
import numpy as np

def unity_xyz(source):
    a=np.asarray(source,dtype=float)
    return a[..., [2,1,0]].copy()

def gltf_xyz(source):
    a=unity_xyz(source)
    a[...,0]*=-1
    return a

def gltf_to_source(pos):
    a=np.asarray(pos,dtype=float)
    b=a[..., [2,1,0]].copy()
    b[...,2]*=-1
    return b

def signed_winding(world):
    x=np.asarray(world,dtype=float)[:,[0,2]]
    d=np.roll(x,-1,axis=0)-x
    h=np.arctan2(d[:,1],d[:,0])
    return float(np.degrees(np.sum((np.roll(h,-1)-h+np.pi)%(2*np.pi)-np.pi)))

class Relief:
    """Low-frequency height correction from the bundled DEM. Apply the same
    field to every mesh vertex and centreline; preserve local source surfaces.
    """
    def __init__(self,geo,to_geo):
        self.to_geo=to_geo
        t=geo["terrain"]; self.t=t
        h=np.frombuffer(base64.b64decode(t["h"]),dtype="<i2").astype(float).reshape(t["ny"],t["nx"])*.1
        for _ in range(3):
            p=np.pad(h,((1,1),(1,1)),mode="edge")
            h=(p[:-2,:-2]+2*p[:-2,1:-1]+p[:-2,2:]+2*p[1:-1,:-2]+4*p[1:-1,1:-1]+2*p[1:-1,2:]+p[2:,:-2]+2*p[2:,1:-1]+p[2:,2:])/16
        self.h=h
    def height(self,xz):
        q=self.to_geo(np.asarray(xz,dtype=float))*[1,-1]
        t=self.t; v=(q-[t["x"],t["y"]])/t["step"]
        hi=np.array([t["nx"]-1,t["ny"]-1],dtype=float)
        c=np.clip(v,0,hi-1e-6); i=np.floor(c).astype(int);u=c-i
        x,y=i[...,0],i[...,1];a,b=u[...,0],u[...,1]
        val=(1-a)*(1-b)*self.h[y,x]+a*(1-b)*self.h[y,x+1]+(1-a)*b*self.h[y+1,x]+a*b*self.h[y+1,x+1]
        dist=np.linalg.norm(v-c,axis=-1)*t["step"]
        f=np.clip(1-dist/300,0,1);f=f*f*(3-2*f)
        return val*f
    def deform(self,xyz):
        a=np.array(xyz,dtype=float,copy=True)
        a[...,1]+=self.height(a[...,[0,2]])
        return a
    def bank(self,source,banks):
        p=np.asarray(source)
        tang=np.roll(p,-1,axis=0)-np.roll(p,1,axis=0)
        side=np.column_stack([-tang[:,2],tang[:,0]])
        side/=np.linalg.norm(side,axis=1,keepdims=True)
        q=p[:,[0,2]]
        slope=(self.height(q+side*3)-self.height(q-side*3))/6
        return np.degrees(np.arctan(np.tan(np.radians(-banks))+slope))

