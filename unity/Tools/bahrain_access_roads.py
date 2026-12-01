"""Add mapped service access on uncovered source sand, never redraw the race track.

Original road centreline/pit/kerbs and building meshes retain precedence. All
coordinates use the same source-frame geographic alignment and DEM deformation.
No network calls or runtime generation; the input is the bundled ODbL map data.
"""
import math
from collections import defaultdict
import numpy as np


class SurfaceIndex:
    def __init__(self, cell=25.0):
        self.cell=cell
        self.cells=defaultdict(list)
        self.tris=[]
        self.bounds=[]

    def keys(self, lo, hi):
        a=np.floor(np.asarray(lo)/self.cell).astype(int)
        b=np.floor(np.asarray(hi)/self.cell).astype(int)
        for x in range(a[0],b[0]+1):
            for z in range(a[1],b[1]+1):
                yield x,z

    def add(self, tri):
        q=tri[:,[0,2]]
        lo,hi=q.min(0),q.max(0)
        if np.prod(hi-lo)<1e-6:return
        i=len(self.tris);self.tris.append(tri);self.bounds.append((lo,hi))
        for k in self.keys(lo,hi):self.cells[k].append(i)

    def candidates(self,lo,hi):
        ix={i for key in self.keys(lo,hi) for i in self.cells.get(key,())}
        return [i for i in sorted(ix) if np.all(hi>=self.bounds[i][0]) and np.all(lo<=self.bounds[i][1])]

    def overlaps(self,lo,hi):
        # Conservative AABB test: protects original asphalt, kerbs, pavement and runoff.
        return bool(self.candidates(lo,hi))

    def height(self, q):
        hits=[]
        for i in self.candidates(q,q):
            p=self.tris[i];a=p[0,[0,2]];b=p[1,[0,2]]-a;c=p[2,[0,2]]-a
            det=b[0]*c[1]-b[1]*c[0]
            if abs(det)<1e-8:continue
            r=q-a;u=(r[0]*c[1]-r[1]*c[0])/det;v=(b[0]*r[1]-b[1]*r[0])/det
            if min(u,v)>=-1e-5 and u+v<=1.00001:
                hits.append(float(p[0,1]+u*(p[1,1]-p[0,1])+v*(p[2,1]-p[0,1])))
        return max(hits) if hits else None


def build_access_roads(architecture, scene, map_data, occupied, surface_material, config):
    sand,paved=SurfaceIndex(),SurfaceIndex()
    for obj in architecture.source_objects:
        tex=(obj['tex'] or '').lower()
        target=sand if tex=='desertsand.png' else paved if any(k in tex for k in ('asphalt','runoff','curb','concrete','concdal')) else None
        if target is None:continue
        vertices=obj['v']-architecture.origin
        for _,_,refs in obj['faces']:
            for j in range(1,len(refs)-1):
                tri=vertices[[refs[k][0] for k in (0,j,j+1)]]
                # Walls and tiny vertical kerbs are conservatively covered by the bounds.
                target.add(architecture.relief.deform(tri) if target is sand else tri)
    assert len(sand.tris)>100 and len(paved.tris)>1000
    roads=map_data['roads'];assert isinstance(roads,list) and len(roads)>200
    guard=config['pavementClearanceM'];step=config['sampleStepM'];maxtri=config['maxTriangles']
    road_xy=architecture.world[:,[0,2]]
    # Mapped roads are OSM-derived line segments with estimated class-based width.
    # Use the exact transformed endpoints; no synthetic race course or invented network.
    records=[];rejected=defaultdict(int);total=0.;used=set();starttri=scene.triangles
    candidates=[]
    # Long continuous candidates first; the stable tie break is the map index.
    ordered=sorted(enumerate(roads),key=lambda t:(-np.linalg.norm(np.asarray(t[1][1:3])-t[1][3:5]),t[0]))
    for idx,row in ordered:
        if len(row)!=5:raise ValueError('Unexpected mapped access segment format')
        width=float(row[0]); endpoints=architecture.transform(np.array(row[1:]).reshape(2,2)*[1,-1])
        a,b=endpoints;delta=b-a;length=float(np.linalg.norm(delta))
        if length<config['minRunM']:continue
        direction=delta/length;side=np.array([-direction[1],direction[0]])*min(width*.5,5.25)
        stations=np.linspace(a,b,max(2,math.ceil(length/step)+1));run=[]
        def flush():
            if not run:return
            m=sum(x[1] for x in run)
            if m<config['minRunM']:
                rejected['shortRun']+=len(run);run.clear();return
            # Preserve whole continuous runs; do not truncate at the triangle budget.
            candidates.append((idx,m,width,list(run)))
            run.clear()
        for u,v in zip(stations,stations[1:]):
            q=np.array([u-side,u+side,v+side,v-side]);lo=q.min(0)-guard;hi=q.max(0)+guard
            # Every sampled point safely outside the main race and full authored asphalt/pit.
            probes=np.vstack((q,(q+np.roll(q,-1,axis=0))/2,q.mean(0)))
            clearance=float(np.sqrt(np.min(np.sum((probes[:,None,:]-road_xy[None,:,:])**2,axis=2))))
            if clearance<config['raceClearanceM'] or paved.overlaps(lo,hi):
                rejected['authoredSurface']+=1;flush();continue
            if any(np.all(hi>=aa) and np.all(lo<=bb) for aa,bb in occupied):
                rejected['building']+=1;flush();continue
            hh=[sand.height(p) for p in probes]
            if any(h is None for h in hh) or max(hh)-min(hh)>config['maxLocalReliefM']:
                rejected['unsupportedGround']+=1;flush();continue
            # Interpolate the *exported* DEM-deformed ground triangles, rather than
            # sampling the underlying continuous field and accidentally floating.
            # Reject a strip if any midpoint deviates from its planar edges.
            c=np.array(hh[:4]);edge_error=np.max(np.abs(np.array(hh[4:8])-(c+np.roll(c,-1))*.5))
            center_error=abs(hh[8]-(c[0]+c[2])*.5)
            if max(edge_error,center_error)>config['maxCenterErrorM']:
                rejected['terrainBend']+=1;flush();continue
            source_y=c-architecture.relief.height(q)+config['liftM']
            xyz=np.column_stack((q[:,0],source_y,q[:,1]))
            run.append((xyz,float(np.linalg.norm(v-u)),clearance))
        flush()
    # The map contains a lot of fragmented footpaths and incomplete surface data.
    # Keep connected road networks only, rather than scatter isolated dark strips.
    n=len(candidates);parent=list(range(n));ends=[]
    def find(i):
        while parent[i]!=i:parent[i]=parent[parent[i]];i=parent[i]
        return i
    def join(i,j):
        a,b=find(i),find(j)
        if a!=b:parent[b]=a
    for i,(_,_,_,run) in enumerate(candidates):
        ends.append((i,run[0][0][:2][:,[0,2]].mean(0)))
        ends.append((i,run[-1][0][2:][:,[0,2]].mean(0)))
    for i,(a,p) in enumerate(ends):
        for b,q in ends[i+1:]:
            if a!=b and np.linalg.norm(p-q)<config['joinToleranceM']:join(a,b)
    groups=defaultdict(list)
    for i in range(n):groups[find(i)].append(candidates[i])
    components=sorted(groups.values(),key=lambda g:-sum(e[1] for e in g))
    kept=0
    for group in components:
        meters=sum(e[1] for e in group);distinct=len({e[0] for e in group})
        if meters<config['minNetworkM'] or distinct<config['minNetworkSegments']:
            rejected['isolated']+=len(group);continue
        size=2*sum(len(e[3]) for e in group)
        if scene.triangles-starttri+size>maxtri:
            rejected['budget']+=len(group);continue
        kept+=1
        for idx,_,width,run in group:
            for q,span,clear in run:
                # World-space texture and lighting are continuous across shared endpoints.
                mid=q[:,[0,2]].mean(0);zone='Access_'+str(int(mid[0]//400))+'_'+str(int(mid[1]//400))
                scene.quad(zone,surface_material,*q,uv=[(v[0]/7,-v[2]/7) for v in q],shade=True)
                total+=span;used.add(idx);records.append({'mapIndex':idx,'lengthM':round(span,3),'clearanceM':round(clear,3)})
    assert len(used)>=config['minMappedSegments'], ('not enough safe mapped access',len(used),dict(rejected))
    assert 0<scene.triangles-starttri<=maxtri
    return dict(mapped_access_segments=len(used),mapped_access_networks=kept,mapped_access_length_m=round(total,2),mapped_access_triangles=scene.triangles-starttri,
                mapped_access_min_race_clearance_m=min(x['clearanceM'] for x in records),mapped_access_rejected=dict(rejected),
                mapped_access_source_indices=sorted(used))
