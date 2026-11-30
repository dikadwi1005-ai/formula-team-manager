package com.gridforge.race;

import com.badlogic.gdx.files.FileHandle;
import com.badlogic.gdx.math.Vector3;
import com.badlogic.gdx.utils.*;
import java.io.*;
import java.util.Base64;
import java.nio.*;

public final class Track {
    public final String key,name,location,country,style;
    public final float length,width,step,tx,tz,pitEntry,pitExit,pitSpan,pitSide;
    public final int laps,n,nx,ny;
    public final boolean surveyed;
    public final Vector3[] path;
    public final float[] bank, speed, curvature;
    public final short[] elevations;
    public final byte[] land;
    public final JsonValue buildings, trees, water, roads;
    public static JsonValue read(FileHandle f) {
        try(InputStream in=f.read(); InputStream z=f.name().equals("calendar.track")?in:new java.util.zip.GZIPInputStream(in)){
            return new JsonReader().parse(z);
        } catch(IOException e){throw new IllegalArgumentException("Cannot read "+f,e);}
    }
    public Track(FileHandle root, String k){
        JsonValue v=read(root.child(k+".venue.track"));
        key=k;name=v.getString("name");location=v.getString("location");country=v.getString("country");style=v.getString("style");
        length=v.getFloat("length");width=v.getFloat("width");laps=v.getInt("laps");surveyed=v.getBoolean("survey");
        float[] raw=v.get("path").asFloatArray(); n=raw.length/3; path=new Vector3[n];
        for(int i=0;i<n;i++)path[i]=new Vector3(raw[3*i],raw[3*i+2],-raw[3*i+1]);
        bank=v.get("banks").asFloatArray(); float[] p=v.get("pit").asFloatArray();
        pitSide=p[0];pitEntry=p[1];pitExit=p[2];pitSpan=wrap(pitExit-pitEntry);
        JsonValue t=v.get("terrain");tx=t.getFloat("x");tz=t.getFloat("y");nx=t.getInt("nx");ny=t.getInt("ny");step=t.getFloat("step");
        elevations=new short[nx*ny]; ByteBuffer.wrap(Base64.getDecoder().decode(t.getString("h"))).order(ByteOrder.LITTLE_ENDIAN).asShortBuffer().get(elevations);
        JsonValue detail=read(root.child("mapdetail.track")).get(k);
        land=detail==null?new byte[nx*ny]:Base64.getDecoder().decode(detail.getString("class"));
        roads=detail==null?new JsonValue(JsonValue.ValueType.array):detail.get("roads");
        buildings=v.get("buildings"); trees=v.get("trees"); water=v.get("water");
        curvature=new float[n];speed=new float[n];float ds=length/n;
        for(int i=0;i<n;i++){
            Vector3 a=path[(i+n-2)%n],b=path[i],c=path[(i+2)%n];
            float ax=b.x-a.x,az=b.z-a.z,bx=c.x-b.x,bz=c.z-b.z;
            float angle=(float)Math.atan2(ax*bz-az*bx,ax*bx+az*bz);
            curvature[i]=angle/(2*ds);
            speed[i]=Math.min(94f,(float)Math.sqrt(24f/Math.max(0.0025f,Math.abs(curvature[i]))));
        }
        // Backward braking envelope, acceleration is enforced in the simulation.
        for(int q=0;q<2;q++)for(int i=n-1;i>=0;i--)speed[i]=Math.min(speed[i],(float)Math.sqrt(speed[(i+1)%n]*speed[(i+1)%n]+2*15f*ds));
    }
    public float wrap(float d){float r=d%length;return r<0?r+length:r;}
    private float index(float d){return wrap(d)/length*n;}
    public Vector3 point(float d,Vector3 out){float f=index(d);int i=(int)f;return out.set(path[i]).lerp(path[(i+1)%n],f-i);}
    public float yaw(float d){float f=index(d);int i=(int)f;Vector3 a=path[(i+n-1)%n],b=path[(i+2)%n];return (float)Math.atan2(b.x-a.x,b.z-a.z)*57.2957795f;}
    public Vector3 lanePoint(float d,float lane,Vector3 out){
        point(d,out);float angle=yaw(d)*0.0174532925f;float b=bank[(int)index(d)];
        out.x+=(float)Math.cos(angle)*lane;out.z-=(float)Math.sin(angle)*lane;out.y+=(float)Math.tan(b*0.0174532925f)*lane;return out;
    }
    public float speed(float d){return speed[(int)index(d)];}
    public boolean straight(float d){return speed(d)>78 && speed(d+65)>78 && Math.abs(curvature[(int)index(d)])<0.0038f;}
    public float pitOffset(float d){float p=wrap(d-pitEntry);if(p>pitSpan)return 0;float f=Math.min(1,Math.min(p/75,(pitSpan-p)/75));return pitSide*(width*.5f+4.3f)*Math.max(0,f);}
    public float height(float x,float z){
        float a=Math.max(0,Math.min(nx-1.001f,(x-tx)/step)),b=Math.max(0,Math.min(ny-1.001f,(-z-tz)/step));int i=(int)a,j=(int)b;float u=a-i,w=b-j;
        return (elevations[j*nx+i]*(1-u)*(1-w)+elevations[j*nx+i+1]*u*(1-w)+elevations[(j+1)*nx+i]*(1-u)*w+elevations[(j+1)*nx+i+1]*u*w)*.1f;
    }
    public int landAt(int x,int y){int i=y*nx+x;return i>=0&&i<land.length?land[i]&255:0;}
}
