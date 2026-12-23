#!/usr/bin/env python3
"""Original low-poly & showroom motorsport studio assets; no external model or mod data.
Generate metric glTF meshes with named articulated pivots and PBR materials."""
import argparse, json, math, struct
from pathlib import Path
import numpy as np
P=math.pi
COLORS={
 'team_shell':([.72,.22,.07,1],.24,.28),'team_accent':([.92,.88,.77,1],.22,.32),
 'team_suit':([.28,.36,.51,1],.04,.74),'suit_dark':([.042,.050,.066,1],.06,.78),
 'visor':([.03,.095,.17,1],.82,.10),'rubber':([.022,.026,.030,1],0,.88),
 'alloy':([.38,.42,.48,1],.82,.26),'tool':([.34,.38,.42,1],.65,.4),
 'signal':([.95,.34,.045,1],.10,.45),'screen':([.045,.32,.54,1],.15,.23),
 'white':([.86,.89,.93,1],.08,.40),'crew_glove':([.065,.077,.10,1],.04,.72)
}
def v3(x):return np.array(x,dtype=np.float32)
def norm(v):
    a=np.linalg.norm(v,axis=-1,keepdims=True);return v/np.maximum(a,1e-8)
class Asset:
    def __init__(self):self.nodes=[];self.parts={}
    def node(self,name,at=(0,0,0),parent=None):
        n=len(self.nodes);self.nodes.append({'name':name,'translation':list(at)})
        if parent is not None:self.nodes[parent].setdefault('children',[]).append(n)
        return n
    def add(self,node,mat,v,f,n=None):
        v=np.asarray(v,dtype=np.float32);f=np.asarray(f,dtype=np.uint32)
        if n is None:
            n=np.zeros_like(v);face=np.cross(v[f[:,1]]-v[f[:,0]],v[f[:,2]]-v[f[:,0]])
            for k in range(3):np.add.at(n,f[:,k],face)
            n=norm(n)
        self.parts.setdefault((node,mat),[]).append((v,np.asarray(n,dtype=np.float32),f))
    def rings(self,node,mat,rows,segments=20,angle=(-P,P),axis='y'):
        # (height, radius x, radius z, offset z); latitude rings can produce asymmetric shells.
        vs=[];fs=[];angles=np.linspace(angle[0],angle[1],segments+1)
        for h,rx,rz,cz in rows:
            for t in angles:
                q=(rx*math.sin(t),h,cz+rz*math.cos(t))
                if axis=='x':q=(h,q[0],q[2])
                if axis=='z':q=(q[0],q[2],h)
                vs.append(q)
        for k in range(len(rows)-1):
            for i in range(segments):
                a=k*(segments+1)+i;b=a+segments+1
                fs.extend([(a,a+1,b),(a+1,b+1,b)])
        self.add(node,mat,vs,fs)
    def ellipsoid(self,node,mat,center,scale,segments=16,rings=10):
        # Rounded, closed ellipsoid with outward analytic normals.
        vs=[];ns=[];fs=[]
        for j in range(rings+1):
            a=-P/2+P*j/rings
            for i in range(segments+1):
                t=-P+2*P*i/segments
                q=v3((math.cos(a)*math.sin(t),math.sin(a),math.cos(a)*math.cos(t)))
                vs.append(v3(center)+q*v3(scale));ns.append(norm(q/v3(scale)))
        for j in range(rings):
            for i in range(segments):
                a=j*(segments+1)+i;b=a+segments+1;fs.extend([(a,a+1,b),(a+1,b+1,b)])
        self.add(node,mat,vs,fs,ns)
    def box(self,node,mat,c,s,bevel=.012):
        # Bevelled rectangular cross section, separate end faces.
        x,y,z=[i/2 for i in s];b=min(bevel,x*.45,z*.45);cx,cy,cz=c
        ring=[(-x+b,-z),(x-b,-z),(x,-z+b),(x,z-b),(x-b,z),(-x+b,z),(-x,z-b),(-x,-z+b)]
        vs=[(cx+u,cy+h,cz+w) for h in [-y,y] for u,w in ring];fs=[]
        for i in range(8):j=(i+1)%8;fs.extend([(i,i+8,j),(j,i+8,j+8)])
        for i in range(1,7):fs.extend([(0,i,i+1),(8,8+i+1,8+i)])
        self.add(node,mat,vs,fs)
    def rod(self,node,mat,a,b,r1,r2=None,n=12):
        a,b=v3(a),v3(b);r2=r1 if r2 is None else r2;axis=norm(b-a)
        u=norm(np.cross(axis,v3((1,0,0)) if abs(axis[0])<.9 else v3((0,0,1))));w=np.cross(axis,u)
        vs=[a+r1*(u*math.cos(t)+w*math.sin(t)) for t in np.linspace(0,2*P,n,endpoint=False)]
        vs+=[b+r2*(u*math.cos(t)+w*math.sin(t)) for t in np.linspace(0,2*P,n,endpoint=False)]
        vs += [a,b];fs=[]
        for i in range(n):
            j=(i+1)%n;fs.extend([(i,j,n+i),(j,n+j,n+i),(2*n,j,i),(2*n+1,n+i,n+j)])
        self.add(node,mat,vs,fs)
    def tire(self,node,center,r=.34,width=.28):
        # Closed tyre profile in axle-X coordinates, with rounded sidewall shoulders.
        x,y,z=center;seg=32;vs=[];fs=[]
        for xx,rr in [(-.5,.57),(-.5,.86),(-.42,.96),(-.29,1),(.29,1),(.42,.96),(.5,.86),(.5,.57),(-.5,.57)]:
            for t in np.linspace(0,2*P,seg,endpoint=False):vs.append((x+xx*width,y+rr*r*math.cos(t),z+rr*r*math.sin(t)))
        for i in range(8):
            for k in range(seg):
                a=i*seg+k;b=i*seg+(k+1)%seg;fs.extend([(a,b,a+seg),(b,b+seg,a+seg)])
        self.add(node,'rubber',vs,fs)
        self.rod(node,'alloy',(x-width*.47,y,z),(x+width*.47,y,z),r*.56,n=24)
        for sign in (-1,1):
            self.rod(node,'suit_dark',(x+sign*width*.47,y,z),(x+sign*width*.495,y,z),r*.43,n=20)
    def save(self,path):
        buf=bytearray();views=[];acc=[];meshes=[]
        mn=list(COLORS)
        def put(a,kind,comp,target):
            a=np.ascontiguousarray(a);buf.extend(b'\0'*((-len(buf))%4));offset=len(buf);buf.extend(a.tobytes())
            views.append({'buffer':0,'byteOffset':offset,'byteLength':a.nbytes,'target':target})
            d={'bufferView':len(views)-1,'componentType':comp,'count':len(a),'type':kind}
            if kind=='VEC3' and target==34962:d.update(min=a.min(0).tolist(),max=a.max(0).tolist())
            acc.append(d);return len(acc)-1
        tris=0
        for i,node in enumerate(self.nodes):
            prim=[]
            for mat in mn:
                parts=self.parts.get((i,mat),[])
                if not parts:continue
                vv=[];nn=[];ff=[];off=0
                for v,n,f in parts:vv.append(v);nn.append(n);ff.append(f+off);off+=len(v)
                v=np.concatenate(vv).astype('<f4');n=np.concatenate(nn).astype('<f4');f=np.concatenate(ff).astype('<u4').ravel();tris+=len(f)//3
                prim.append({'attributes':{'POSITION':put(v,'VEC3',5126,34962),'NORMAL':put(n,'VEC3',5126,34962)},'indices':put(f,'SCALAR',5125,34963),'material':mn.index(mat)})
            if prim:node['mesh']=len(meshes);meshes.append({'name':node['name'],'primitives':prim})
        used={c for n in self.nodes for c in n.get('children',[])};buf.extend(b'\0'*((-len(buf))%4))
        mats=[]
        for name,(c,m,r) in COLORS.items():
            mat={'name':name,'doubleSided':True,'pbrMetallicRoughness':{'baseColorFactor':c,'metallicFactor':m,'roughnessFactor':r}}
            if name=='screen':mat['emissiveFactor']=[.03,.15,.25]
            mats.append(mat)
        doc={'asset':{'version':'2.0','generator':'Gridforge independent pit art'},'scene':0,'scenes':[{'nodes':[i for i in range(len(self.nodes)) if i not in used]}],'nodes':self.nodes,'meshes':meshes,'materials':mats,'buffers':[{'byteLength':len(buf)}],'bufferViews':views,'accessors':acc}
        j=json.dumps(doc,separators=(',',':')).encode();j+=b' '*((-len(j))%4)
        path.write_bytes(struct.pack('<4sII',b'glTF',2,28+len(j)+len(buf))+struct.pack('<I4s',len(j),b'JSON')+j+struct.pack('<I4s',len(buf),b'BIN\0')+buf)
        print(path.name,tris,'triangles',len(buf),'bytes');return tris

def helmet(a,root,scale=1,high_detail=False):
    # Purpose-designed full-face F1 aero shell, sculpted chin bar, recessed dark visor,
    # top air intake, and rear aerodynamic spoiler. Origin at neck/head centre. +Z faces forward.
    seg = 40 if high_detail else 32
    rows=[(-.147,.001,.001,0),(-.138,.103,.123,.018),(-.103,.136,.150,.016),(-.054,.145,.168,.017),(.022,.152,.147,-.009),(.087,.14,.127,-.014),(.137,.108,.095,-.02),(.159,.055,.049,-.023),(.165,.001,.001,-.023)]
    a.rings(root,'team_shell',[(y*scale,x*scale,z*scale,c*scale) for y,x,z,c in rows],seg)
    # Recessed dark tinted aero visor + top brow strip
    a.rings(root,'visor',[(y*scale,x*scale,z*scale,c*scale) for y,x,z,c in [(-.036,.149,.172,.012),(.004,.158,.159,-.004),(.044,.155,.148,-.009),(.072,.146,.132,-.010)]],28 if high_detail else 24,(-1.54,1.54))
    a.rings(root,'team_accent',[(y*scale,x*scale,z*scale,c*scale) for y,x,z,c in [(.076,.143,.138,-.013),(.094,.137,.130,-.014),(.140,.105,.096,-.020),(.161,.054,.050,-.023),(.166,.001,.001,-.023)]],14 if high_detail else 10,(-.42,.42))
    for sign in [-1,1]:
        a.ellipsoid(root,'alloy',(sign*.148*scale,.011*scale,.012*scale),(.012*scale,.022*scale,.022*scale),12,6)
        for i in range(3):a.box(root,'suit_dark',(sign*(.033+i*.022)*scale,-.095*scale,.168*scale),(.011*scale,.009*scale,.004*scale),.002)
    if high_detail:
        # Rear F1 helmet aero spoiler + chin bar lower trim
        a.box(root,'suit_dark',(0,.035*scale,-.148*scale),(.165*scale,.022*scale,.045*scale),.006*scale)
        a.box(root,'team_accent',(0,.145*scale,.020*scale),(.068*scale,.016*scale,.085*scale),.005*scale)
        a.rings(root,'suit_dark',[(y*scale,x*scale,z*scale,c*scale) for y,x,z,c in [(-.148,.102,.120,.016),(-.128,.124,.140,.017)]],24)

def crew_asset():
    a=Asset();r=a.node('crew_root');hips=a.node('hips',(0,.866,0),r)
    a.ellipsoid(hips,'team_suit',(0,.06,0),(.185,.12,.12))
    a.rings(hips,'team_suit',[(.03,.17,.115,0),(.18,.172,.119,0),(.38,.22,.124,0),(.46,.16,.10,0),(.50,.08,.075,0)],20)
    a.box(hips,'team_accent',(0,.30,.121),(.27,.033,.015),.005)
    a.box(hips,'suit_dark',(0,.13,.116),(.27,.035,.02),.006)
    a.box(hips,'suit_dark',(0,.26,.125),(.016,.28,.013),.003)
    for sign in [-1,1]:
        a.ellipsoid(hips,'suit_dark',(sign*.141,.20,0),(.052,.132,.113),14,8)
        a.ellipsoid(hips,'team_accent',(sign*.107,.375,.11),(.067,.043,.019),12,7)
    h=a.node('crew_head',(0,.61,0),hips);helmet(a,h,.86)
    for side,x in [('L',-1),('R',1)]:
        u=a.node('upper_'+side,(x*.207,.40,0),hips)
        a.ellipsoid(u,'team_suit',(0,-.065,0),(.076,.099,.076))
        a.rod(u,'team_suit',(0,-.03,0),(0,-.26,0),.079,.059)
        a.rod(u,'team_accent',(0,-.079,0),(0,-.103,0),.078,.076,16)
        el=a.node('elbow_'+side,(0,-.255,0),u)
        a.rod(el,'team_suit',(0,.015,0),(0,-.225,0),.061,.045)
        a.rod(el,'suit_dark',(0,-.19,0),(0,-.239,0),.052,.047,14)
        a.ellipsoid(el,'crew_glove',(0,-.247,.006),(.057,.086,.047),14,8)
        thigh=a.node('thigh_'+side,(x*.103,.015,0),hips)
        a.rod(thigh,'team_suit',(0,0,0),(0,-.405,0),.097,.072)
        shin=a.node('shin_'+side,(0,-.40,0),thigh)
        a.rod(shin,'team_suit',(0,.01,0),(0,-.39,0),.071,.056)
        a.ellipsoid(shin,'suit_dark',(0,-.068,.060),(.068,.106,.032),14,8)
        a.rod(shin,'suit_dark',(0,-.31,0),(0,-.39,0),.060,.058,14)
        a.ellipsoid(shin,'suit_dark',(0,-.425,.065),(.075,.069,.145),16,8)
        a.box(shin,'crew_glove',(0,-.462,.065),(.145,.035,.26),.016)
    return a

def studio_driver_asset():
    """High-detail 1.78m athletic F1 showroom driver matching F1 Manager 24 proportions.
    Sculpted Nomex race suit, V-tapered athletic torso, HANS carbon collar, shoulder epaulettes,
    tailored waist belt, anatomical tapered limbs, FIA racing boots, and aero F1 helmet."""
    a=Asset();r=a.node('crew_root')
    hips=a.node('hips',(0,.940,0),r)

    # Sculpted athletic race-suit torso (pelvis -> slim waist -> V-taper chest -> trapezius -> FIA neck collar)
    torso_rows=[
        (-.070,.160,.104,.000),
        (.000,.174,.112,.002),
        (.065,.166,.106,.004),
        (.135,.156,.102,.005),
        (.220,.170,.110,.008),
        (.315,.198,.122,.012),
        (.405,.218,.124,.010),
        (.465,.186,.106,.004),
        (.510,.112,.088,-.002),
        (.555,.074,.072,-.004),
        (.580,.066,.066,-.004),
    ]
    a.rings(hips,'team_suit',torso_rows,32)
    # Tailored FIA fireproof collar & carbon HANS yoke
    a.rings(hips,'suit_dark',[(.510,.118,.094,-.002),(.545,.084,.080,-.004),(.572,.075,.074,-.004)],28)
    a.rings(hips,'team_accent',[(.548,.082,.078,-.003),(.566,.077,.075,-.003)],24,(-1.1,1.1))
    # Athletic waist belt + metallic buckle + center zipper piping
    a.rings(hips,'suit_dark',[(.098,.164,.110,.005),(.142,.161,.108,.005)],28)
    a.box(hips,'alloy',(0,.120,.112),(.064,.038,.016),.005)
    a.box(hips,'suit_dark',(0,.320,.124),(.014,.360,.010),.003)
    # Crisp chest & ribcage team accent livery stripes (matches real F1 race suit graphics)
    a.rings(hips,'team_accent',[(.335,.206,.126,.012),(.375,.215,.127,.011)],28,(-1.35,1.35))
    a.rings(hips,'white',[(.275,.188,.119,.011),(.315,.200,.124,.012)],24,(-.58,.58))
    # Side-seam dark athletic panels & shoulder epaulettes
    for sign in [-1,1]:
        a.rings(hips,'suit_dark',[(y,.048,.092,0) for y in (.02,.14,.28,.39)],16)
        a.box(hips,'suit_dark',(sign*.176,.225,.002),(.036,.310,.095),.012)
        a.box(hips,'team_accent',(sign*.142,.462,.008),(.085,.022,.064),.006)
        a.box(hips,'white',(sign*.098,.405,.122),(.062,.024,.008),.003)

    # Head & high-detail F1 aero helmet (1.78m total stature)
    h=a.node('crew_head',(0,.672,.004),hips)
    a.rod(h,'suit_dark',(0,-.115,-.004),(0,-.035,0),.056,.050,18)
    helmet(a,h,.82,high_detail=True)

    # Sculpted athletic arms & legs with natural anatomical tapering
    for side,x in [('L',-1),('R',1)]:
        # Shoulder + sculpted upper arm
        u=a.node('upper_'+side,(x*.212,.428,.004),hips)
        a.ellipsoid(u,'team_suit',(0,-.028,0),(.072,.078,.070),18,10)
        a.rings(u,'team_suit',[(.00,.066,.064,0),(-.08,.063,.062,0),(-.18,.056,.055,0),(-.28,.049,.048,0)],20)
        # Shoulder sleeve accent band
        a.rings(u,'team_accent',[(-.065,.066,.065,0),(-.098,.064,.063,0)],20)
        a.rings(u,'white',[(-.102,.064,.063,0),(-.116,.063,.062,0)],20)

        # Forearm + wrist cuff + sculpted racing glove
        el=a.node('elbow_'+side,(0,-.282,0),u)
        a.ellipsoid(el,'team_suit',(0,0,0),(.048,.048,.048),14,8)
        a.rings(el,'team_suit',[(.00,.048,.047,0),(-.09,.045,.044,0),(-.18,.038,.037,0),(-.24,.034,.033,0)],18)
        a.rings(el,'suit_dark',[(-.215,.037,.036,0),(-.255,.036,.035,0)],16)
        # Sculpted motorsport glove (palm + thumb + fingers contour)
        a.ellipsoid(el,'crew_glove',(0,-.295,.006),(.036,.056,.026),16,8)
        a.ellipsoid(el,'team_accent',(0,-.288,.024),(.028,.032,.010),12,6)
        a.ellipsoid(el,'crew_glove',(-x*.032,-.285,.018),(.015,.026,.014),10,6)

        # Athletic tapered thigh
        thigh=a.node('thigh_'+side,(x*.098,-.018,0),hips)
        a.ellipsoid(thigh,'team_suit',(0,-.02,0),(.088,.084,.086),18,10)
        a.rings(thigh,'team_suit',[(.00,.086,.086,0),(-.12,.081,.082,0),(-.26,.070,.072,0),(-.42,.059,.061,0)],22)
        a.box(thigh,'team_accent',(x*.076,-.180,.008),(.016,.240,.028),.005)

        # Tapered calf + sculpted knee + FIA racing boot
        shin=a.node('shin_'+side,(0,-.428,0),thigh)
        a.ellipsoid(shin,'suit_dark',(0,0,.042),(.050,.064,.026),14,8)
        a.rings(shin,'team_suit',[(.00,.059,.060,0),(-.12,.062,.064,-.006),(-.26,.052,.054,-.004),(-.41,.044,.046,0)],22)
        # Sleek FIA high-top racing boot
        a.rings(shin,'suit_dark',[(-.355,.048,.050,0),(-.435,.046,.048,.004)],20)
        a.rings(shin,'team_accent',[(-.375,.049,.051,0),(-.395,.048,.050,0)],18)
        a.ellipsoid(shin,'suit_dark',(0,-.465,.058),(.052,.042,.118),18,10)
        a.box(shin,'rubber',(0,-.498,.056),(.104,.022,.235),.014)
        a.box(shin,'white',(0,-.485,.056),(.106,.009,.232),.006)
    return a

def tools_asset():
    a=Asset();r=a.node('equipment')
    cart=a.node('garage_cart',(0,0,0),r)
    a.box(cart,'suit_dark',(0,.51,0),(.96,.94,.44),.045)
    a.box(cart,'alloy',(0,1.01,0),(.99,.065,.48),.022)
    for k in range(6):
        y=.18+k*.132;a.box(cart,'team_suit',(0,y,.226),(.88,.105,.025),.009);a.box(cart,'alloy',(0,y+.02,.25),(.39,.022,.032),.006)
    for x in [-.4,.4]:
        for z in [-.17,.17]:a.ellipsoid(cart,'rubber',(x,.055,z),(.052,.052,.052),10,6)
    a.box(cart,'suit_dark',(0,1.33,-.13),(.53,.34,.10),.027);a.box(cart,'screen',(0,1.33,-.074),(.46,.27,.009),.01)
    # Monitor data bars are physical visual detail, no copied screen artwork.
    for k in range(3):a.box(cart,'white',(-.12+k*.11,1.24+k*.04,-.066),(.079,.016,.005),.002)
    tr=a.node('tyre_trolley',(0,0,0),r)
    for x in [-.47,.47]:
        a.rod(tr,'alloy',(x,.07,-.42),(x,.07,.42),.031)
        a.rod(tr,'alloy',(x,.07,-.42),(x,.95,-.42),.024)
        a.rod(tr,'alloy',(x,.95,-.42),(x,.95,.27),.024)
        for z in [-.38,.38]:a.ellipsoid(tr,'rubber',(x,.062,z),(.063,.062,.063),10,6)
    for z in [-.34,.34]:a.rod(tr,'alloy',(-.47,.10,z),(.47,.10,z),.032)
    for x in [-.25,.25]:
        for z in [-.30,.30]:a.tire(tr,(x,.39,z),.32,.24)
    gun=a.node('wheel_gun',(0,0,0),r)
    a.rod(gun,'tool',(0,0,-.12),(0,0,.125),.058,.045,20)
    a.rod(gun,'alloy',(0,0,.12),(0,0,.205),.035,.026,16)
    a.rod(gun,'suit_dark',(0,-.014,-.04),(0,-.142,-.06),.035,.028,12)
    a.box(gun,'signal',(0,-.149,-.065),(.104,.055,.115),.013)
    jack=a.node('service_jack',(0,0,0),r)
    for x in [-.16,.16]:
        a.box(jack,'tool',(x,.07,0),(.07,.11,.64),.012)
        for z in [-.22,.22]:a.rod(jack,'rubber',(x-.046,.06,z),(x+.046,.06,z),.06,n=14)
    a.box(jack,'alloy',(0,.14,.10),(.24,.13,.34),.02)
    a.rod(jack,'tool',(0,.17,.12),(0,.28,.27),.067,.055)
    a.box(jack,'rubber',(0,.29,.27),(.28,.048,.16),.015)
    lever=a.node('jack_handle',(0,.16,-.18),jack)
    a.rod(lever,'alloy',(0,0,0),(0,.76,-.43),.018,n=12)
    a.rod(lever,'suit_dark',(-.15,.76,-.43),(.15,.76,-.43),.027,n=12)
    wt=a.node('service_tyre',(0,0,0),r);a.tire(wt,(0,0,0),.34,.27)
    return a

def main():
    p=argparse.ArgumentParser();p.add_argument('--out',type=Path,required=True);args=p.parse_args();args.out.mkdir(parents=True,exist_ok=True)
    a=Asset();h=a.node('driver_helmet');helmet(a,h)
    report={
        'driver_helmet':a.save(args.out/'driver_helmet.glb'),
        'pit_mechanic':crew_asset().save(args.out/'pit_mechanic.glb'),
        'studio_driver':studio_driver_asset().save(args.out/'studio_driver.glb'),
        'pit_equipment':tools_asset().save(args.out/'pit_equipment.glb')
    }
    assert report['driver_helmet']<3500 and report['pit_mechanic']<7000 and report['studio_driver']<20000 and report['pit_equipment']<12000,report
    (args.out/'pit-art-report.json').write_text(json.dumps(report,indent=2)+'\n')
if __name__=='__main__':main()
