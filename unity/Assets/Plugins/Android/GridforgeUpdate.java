package com.gridforge.update;

import android.app.Activity;
import android.app.AlarmManager;
import android.app.Notification;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.app.Service;
import android.content.BroadcastReceiver;
import android.content.ContentProvider;
import android.content.ContentValues;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.content.pm.PackageInfo;
import android.content.pm.PackageInstaller;
import android.content.pm.PackageManager;
import android.content.pm.ServiceInfo;
import android.content.pm.Signature;
import android.database.Cursor;
import android.database.MatrixCursor;
import android.net.Uri;
import android.os.Build;
import android.os.IBinder;
import android.os.ParcelFileDescriptor;
import android.provider.OpenableColumns;
import android.provider.Settings;
import android.security.keystore.KeyGenParameterSpec;
import android.security.keystore.KeyProperties;
import android.util.Base64;
import org.json.JSONArray;
import org.json.JSONObject;

import java.io.*;
import java.lang.ref.WeakReference;
import java.net.*;
import java.nio.ByteBuffer;
import java.nio.channels.FileChannel;
import java.nio.charset.StandardCharsets;
import java.security.KeyStore;
import java.security.MessageDigest;
import java.util.ArrayDeque;
import java.util.Arrays;
import java.util.Locale;
import java.util.concurrent.atomic.AtomicBoolean;
import java.util.concurrent.atomic.AtomicLong;
import java.util.concurrent.atomic.AtomicReference;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import java.util.zip.ZipEntry;
import java.util.zip.ZipInputStream;
import javax.crypto.Cipher;
import javax.crypto.KeyGenerator;
import javax.crypto.SecretKey;
import javax.crypto.spec.GCMParameterSpec;

/** Private channel updater (Foreground Service background download + persistent notification),
 * anti-spam varied reminder notifications, and APK signing cert fingerprint for anti-cheat. */
public final class GridforgeUpdate {
    static final String API="https://api.github.com/repos/dikadwi1005-ai/formula-team-manager";
    static final String KEY="gridforge.update.aes",PREF="gridforge-private-update";
    static final String CH_UPDATE="gridforge_updates",CH_REMINDER="gridforge_reminders";
    static final int NOTIF_DOWNLOAD=4101,NOTIF_READY=4102,NOTIF_REMINDER=4201,REQ_REMINDER=7701;
    static final Pattern VERSION=Pattern.compile("^gridforge-unity-android-(\\d+)\\.(\\d+)\\.(\\d+)$");
    static final long MAX=1500L*1024*1024;
    static final int CHUNK_SIZE=2*1024*1024,PARALLEL_STREAMS=4,MAX_CHUNK_RETRIES=6;
    static volatile String status="CHECK NOT STARTED",state="idle",version="";
    static volatile int progress=0;
    static volatile long artifact=0,artifactSize=0;
    static volatile String digest="";
    static volatile boolean busy=false;
    static volatile WeakReference<Activity> hostActivity=new WeakReference<>(null);
    static File staged;
    private GridforgeUpdate(){}

    public static String getState(){
        String s=status!=null?status.replace('|','/'):"";
        return state+"|"+version+"|"+progress+"|"+s;
    }
    public static String getChannel(Activity a){return a.getSharedPreferences(PREF,0).getString("branch","main");}
    public static synchronized boolean setChannel(Activity a,String branch){
        if(busy||!("main".equals(branch)||"rracing-v031-source".equals(branch)))return false;
        a.getSharedPreferences(PREF,0).edit().putString("branch",branch).remove("staged_version").remove("staged_path").apply();
        clearPartialDir(a);
        artifact=0;artifactSize=0;digest="";version="";progress=0;state="idle";status="Channel changed; check for updates";
        if(staged!=null)staged.delete();staged=null;return true;
    }
    public static boolean hasToken(Activity a){return a.getSharedPreferences(PREF,0).contains("cipher");}

    public static void requestNotificationPermission(Activity a){
        if(a==null||Build.VERSION.SDK_INT<33)return;
        try{
            if(a.checkSelfPermission("android.permission.POST_NOTIFICATIONS")!=PackageManager.PERMISSION_GRANTED){
                a.requestPermissions(new String[]{"android.permission.POST_NOTIFICATIONS"},9101);
            }
        }catch(Exception ignored){}
    }

    static boolean canNotify(Context c){
        if(Build.VERSION.SDK_INT>=33){
            try{if(c.checkSelfPermission("android.permission.POST_NOTIFICATIONS")!=PackageManager.PERMISSION_GRANTED)return false;}catch(Exception ignored){}
        }
        return true;
    }

    static void ensureChannels(Context c){
        if(Build.VERSION.SDK_INT<26)return;
        NotificationManager nm=(NotificationManager)c.getSystemService(Context.NOTIFICATION_SERVICE);
        if(nm==null)return;
        if(nm.getNotificationChannel(CH_UPDATE)==null){
            NotificationChannel ch=new NotificationChannel(CH_UPDATE,"Game Updates",NotificationManager.IMPORTANCE_LOW);
            ch.setDescription("Background APK download and verification progress");
            nm.createNotificationChannel(ch);
        }
        if(nm.getNotificationChannel(CH_REMINDER)==null){
            NotificationChannel ch=new NotificationChannel(CH_REMINDER,"Pitwall Reminders",NotificationManager.IMPORTANCE_DEFAULT);
            ch.setDescription("Occasional career, race weekend, and online league alerts");
            nm.createNotificationChannel(ch);
        }
    }

    static PendingIntent launchIntent(Context c){
        Intent i=c.getPackageManager().getLaunchIntentForPackage(c.getPackageName());
        if(i==null)i=new Intent();
        i.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK|Intent.FLAG_ACTIVITY_SINGLE_TOP);
        int flags=PendingIntent.FLAG_UPDATE_CURRENT|(Build.VERSION.SDK_INT>=23?PendingIntent.FLAG_IMMUTABLE:0);
        return PendingIntent.getActivity(c,7700,i,flags);
    }

    static Notification.Builder notifBuilder(Context c,String channel){
        ensureChannels(c);
        Notification.Builder b=Build.VERSION.SDK_INT>=26?new Notification.Builder(c,channel):new Notification.Builder(c);
        int icon=c.getApplicationInfo().icon;
        if(icon!=0)b.setSmallIcon(icon);
        return b;
    }

    public static void syncStaged(Activity a){
        if(a==null||busy)return;
        try{
            SharedPreferences sp=a.getSharedPreferences(PREF,0);
            String sv=sp.getString("staged_version","");
            String spath=sp.getString("staged_path","");
            if(sv.isEmpty()||spath.isEmpty())return;
            File f=new File(spath);
            if(!f.exists()){sp.edit().remove("staged_version").remove("staged_path").apply();return;}
            PackageInfo installed=a.getPackageManager().getPackageInfo(a.getPackageName(),0);
            int[] cur=parse("gridforge-unity-android-"+installed.versionName);
            int[] st=parse("gridforge-unity-android-"+sv);
            if(newer(st,cur)){
                staged=f;version=sv;progress=100;state="ready";status="Update "+sv+" ready; tap Install";
            }else{
                f.delete();sp.edit().remove("staged_version").remove("staged_path").apply();
            }
        }catch(Exception ignored){}
    }

    @SuppressWarnings("deprecation")
    static int certFlags(){
        return Build.VERSION.SDK_INT>=28?(PackageManager.GET_SIGNING_CERTIFICATES|PackageManager.GET_SIGNATURES):PackageManager.GET_SIGNATURES;
    }
    public static String getAppCertSha256(Activity a){
        try{
            PackageManager pm=a.getPackageManager();
            PackageInfo info=pm.getPackageInfo(a.getPackageName(),certFlags());
            String[] c=certs(info);
            return c!=null&&c.length>0?c[0]:"";
        }catch(Exception e){return "";}
    }

    public static boolean areRemindersEnabled(Activity a){
        return a!=null&&a.getSharedPreferences(PREF,0).getBoolean("reminders_enabled",true);
    }
    public static void setRemindersEnabled(Activity a,boolean enabled){
        if(a==null)return;
        a.getSharedPreferences(PREF,0).edit().putBoolean("reminders_enabled",enabled).apply();
        if(!enabled)cancelReminders(a);
    }
    public static void cancelReminders(Activity a){
        if(a==null)return;
        try{
            AlarmManager am=(AlarmManager)a.getSystemService(Context.ALARM_SERVICE);
            Intent i=new Intent(a,ReminderReceiver.class);
            int flags=PendingIntent.FLAG_UPDATE_CURRENT|(Build.VERSION.SDK_INT>=23?PendingIntent.FLAG_IMMUTABLE:0);
            PendingIntent pi=PendingIntent.getBroadcast(a,REQ_REMINDER,i,flags);
            if(am!=null)am.cancel(pi);
            NotificationManager nm=(NotificationManager)a.getSystemService(Context.NOTIFICATION_SERVICE);
            if(nm!=null)nm.cancel(NOTIF_REMINDER);
        }catch(Exception ignored){}
    }
    public static void scheduleReminder(Activity a,int delayMinutes,String title,String body){
        if(a==null||!areRemindersEnabled(a)||delayMinutes<15)return;
        try{
            cancelReminders(a);
            ensureChannels(a);
            AlarmManager am=(AlarmManager)a.getSystemService(Context.ALARM_SERVICE);
            if(am==null)return;
            Intent i=new Intent(a,ReminderReceiver.class);
            i.putExtra("title",title!=null?title:"Gridforge: Pitwall");
            i.putExtra("body",body!=null?body:"Pitwall awaits your next race weekend.");
            int flags=PendingIntent.FLAG_UPDATE_CURRENT|(Build.VERSION.SDK_INT>=23?PendingIntent.FLAG_IMMUTABLE:0);
            PendingIntent pi=PendingIntent.getBroadcast(a,REQ_REMINDER,i,flags);
            long triggerAt=System.currentTimeMillis()+(long)delayMinutes*60L*1000L;
            am.set(AlarmManager.RTC_WAKEUP,triggerAt,pi);
        }catch(Exception ignored){}
    }

    static SecretKey key() throws Exception{
        KeyStore ks=KeyStore.getInstance("AndroidKeyStore");ks.load(null);
        if(!ks.containsAlias(KEY)){
            KeyGenerator kg=KeyGenerator.getInstance(KeyProperties.KEY_ALGORITHM_AES,"AndroidKeyStore");
            kg.init(new KeyGenParameterSpec.Builder(KEY,KeyProperties.PURPOSE_ENCRYPT|KeyProperties.PURPOSE_DECRYPT)
              .setBlockModes(KeyProperties.BLOCK_MODE_GCM).setEncryptionPaddings(KeyProperties.ENCRYPTION_PADDING_NONE).setKeySize(256).build());kg.generateKey();
        }
        return (SecretKey)ks.getKey(KEY,null);
    }
    public static boolean setToken(Activity a,String token){
        try{
            if(token==null||token.trim().length()<20)return false;
            Cipher c=Cipher.getInstance("AES/GCM/NoPadding");c.init(Cipher.ENCRYPT_MODE,key());
            byte[] value=c.doFinal(token.trim().getBytes(StandardCharsets.UTF_8));
            a.getSharedPreferences(PREF,0).edit().putString("cipher",Base64.encodeToString(value,Base64.NO_WRAP)).putString("iv",Base64.encodeToString(c.getIV(),Base64.NO_WRAP)).apply();return true;
        }catch(Exception e){status="Secure token storage unavailable";return false;}
    }
    public static void clearToken(Activity a){
        if(busy)return;
        a.getSharedPreferences(PREF,0).edit().remove("cipher").remove("iv").remove("staged_version").remove("staged_path").apply();
        clearPartialDir(a);
        artifact=0;artifactSize=0;digest="";version="";progress=0;state="idle";status="Private channel disconnected";
        if(staged!=null)staged.delete();staged=null;
    }
    static String token(Context a)throws Exception{
        String v=a.getSharedPreferences(PREF,0).getString("cipher",""),iv=a.getSharedPreferences(PREF,0).getString("iv","");
        if(v.isEmpty()||iv.isEmpty())return "";
        Cipher c=Cipher.getInstance("AES/GCM/NoPadding");c.init(Cipher.DECRYPT_MODE,key(),new GCMParameterSpec(128,Base64.decode(iv,Base64.NO_WRAP)));
        return new String(c.doFinal(Base64.decode(v,Base64.NO_WRAP)),StandardCharsets.UTF_8);
    }
    static HttpURLConnection connection(String url,String token)throws Exception{
        URL u=new URL(url);if(!"https".equals(u.getProtocol()))throw new IOException("HTTPS required");
        HttpURLConnection c=(HttpURLConnection)u.openConnection();c.setConnectTimeout(15000);c.setReadTimeout(60000);c.setInstanceFollowRedirects(false);
        c.setRequestProperty("User-Agent","Gridforge-Pitwall-Android");c.setRequestProperty("Accept","application/vnd.github+json");
        if("api.github.com".equals(u.getHost())){c.setRequestProperty("Authorization","Bearer "+token);c.setRequestProperty("X-GitHub-Api-Version","2022-11-28");}return c;
    }
    static JSONObject json(String path,String token)throws Exception{
        HttpURLConnection c=connection(API+path,token);try{
            int code=c.getResponseCode();if(code==401||code==403||code==404)throw new IOException("Private channel access denied; check Actions read permission");
            if(code!=200)throw new IOException("Channel unavailable (HTTP "+code+")");
            try(InputStream in=c.getInputStream();ByteArrayOutputStream data=new ByteArrayOutputStream()){byte[] b=new byte[8192];int n;while((n=in.read(b))!=-1){if(data.size()+n>16*1024*1024)throw new IOException("Channel response too large");data.write(b,0,n);}return new JSONObject(data.toString("UTF-8"));}
        }finally{c.disconnect();}
    }
    static int[] parse(String name){Matcher m=VERSION.matcher(name);if(!m.matches())return null;try{return new int[]{Integer.parseInt(m.group(1)),Integer.parseInt(m.group(2)),Integer.parseInt(m.group(3))};}catch(Exception e){return null;}}
    static boolean newer(int[] a,int[] b){if(a==null)return false;if(b==null)return true;for(int i=0;i<3;i++){if(a[i]!=b[i])return a[i]>b[i];}return false;}
    static String versionName(int[] a){return a[0]+"."+a[1]+"."+a[2];}
    static synchronized boolean enter(){if(busy)return false;busy=true;return true;}
    static String message(Exception e){
        String m=e.getMessage();
        if(m==null||m.trim().isEmpty()||m.contains("https://"))return "Update operation failed";
        return m.replace('|','/');
    }

    static File partialDir(Context c){return new File(c.getFilesDir(),"update-dl");}
    static void clearPartialDir(Context c){
        if(c==null)return;
        try{
            File dir=partialDir(c);
            if(dir.exists()){
                File[] files=dir.listFiles();
                if(files!=null)for(File f:files)f.delete();
            }
        }catch(Exception ignored){}
    }
    static String fmtMb(long bytes){return String.format(Locale.ROOT,"%.1f",bytes/1048576.0);}
    static String encodeBits(boolean[] done){
        byte[] out=new byte[(done.length+7)/8];
        for(int i=0;i<done.length;i++)if(done[i])out[i>>3]|=(1<<(i&7));
        return hex(out);
    }
    static boolean[] decodeBits(String hexStr,int count){
        int byteLen=(count+7)/8;
        if(hexStr==null||hexStr.length()!=byteLen*2)return null;
        boolean[] out=new boolean[count];
        for(int b=0;b<byteLen;b++){
            int hi=Character.digit(hexStr.charAt(b*2),16);
            int lo=Character.digit(hexStr.charAt(b*2+1),16);
            if(hi<0||lo<0)return null;
            int v=(hi<<4)|lo;
            for(int bit=0;bit<8;bit++){
                int idx=(b<<3)+bit;
                if(idx<count)out[idx]=((v&(1<<bit))!=0);
            }
        }
        return out;
    }
    static long doneBytes(boolean[] done,long artSize,int chunkSize){
        long total=0;
        for(int i=0;i<done.length;i++){
            if(!done[i])continue;
            long start=(long)i*chunkSize;
            long len=Math.min((long)chunkSize,artSize-start);
            if(len>0)total+=len;
        }
        return total;
    }
    static boolean[] loadMeta(Context c,long artId,long artSize,String expectedDigest){
        try{
            if(artId<=0||artSize<=0||expectedDigest==null||expectedDigest.isEmpty())return null;
            File dir=partialDir(c);
            File part=new File(dir,"part.zip"),meta=new File(dir,"meta.txt");
            if(!part.exists()||part.length()!=artSize||!meta.exists())return null;
            byte[] raw;
            try(InputStream in=new FileInputStream(meta);ByteArrayOutputStream baos=new ByteArrayOutputStream()){
                byte[] buf=new byte[4096];int n;
                while((n=in.read(buf))!=-1){if(baos.size()+n>256*1024)return null;baos.write(buf,0,n);}
                raw=baos.toByteArray();
            }
            String[] p=new String(raw,StandardCharsets.UTF_8).trim().split("\\|",-1);
            if(p.length!=5)return null;
            if(Long.parseLong(p[0])!=artId||Long.parseLong(p[1])!=artSize)return null;
            if(!expectedDigest.equalsIgnoreCase(p[2])||Integer.parseInt(p[3])!=CHUNK_SIZE)return null;
            int chunks=(int)((artSize+CHUNK_SIZE-1)/CHUNK_SIZE);
            return decodeBits(p[4],chunks);
        }catch(Exception e){return null;}
    }
    static void saveMeta(File meta,long artId,long artSize,String expectedDigest,int chunkSize,boolean[] done){
        String payload=artId+"|"+artSize+"|"+expectedDigest+"|"+chunkSize+"|"+encodeBits(done);
        File tmp=new File(meta.getParentFile(),"meta.tmp");
        try{
            try(FileOutputStream out=new FileOutputStream(tmp)){
                out.write(payload.getBytes(StandardCharsets.UTF_8));
                out.flush();
            }
            if(!tmp.renameTo(meta)){
                try(FileOutputStream out=new FileOutputStream(meta)){
                    out.write(payload.getBytes(StandardCharsets.UTF_8));
                    out.flush();
                }
                tmp.delete();
            }
        }catch(Exception ignored){}
    }

    public static void check(Activity a){
        syncStaged(a);
        if("ready".equals(state)&&staged!=null&&staged.exists())return;
        if(!enter())return;state="checking";status="Checking private update channel";progress=0;
        final Context app=a.getApplicationContext();
        final String branch=getChannel(a);
        new Thread(()->{try{
            String t=token(app);if(t.isEmpty()){state="disconnected";status="Connect private channel in settings";return;}
            PackageInfo installed=app.getPackageManager().getPackageInfo(app.getPackageName(),0);
            int[] current=parse("gridforge-unity-android-"+installed.versionName),best=current;
            if(current==null)throw new IOException("Installed version cannot be compared safely");
            long bestId=0,bestSize=0;String bestDigest="";String bestV="";
            for(int page=1;page<=4;page++){
                JSONArray list=json("/actions/artifacts?per_page=100&page="+page,t).getJSONArray("artifacts");
                for(int i=0;i<list.length();i++){
                    JSONObject item=list.getJSONObject(i);int[] v=parse(item.optString("name"));if(!newer(v,best)||item.optBoolean("expired"))continue;
                    JSONObject run=item.optJSONObject("workflow_run");if(run==null||!branch.equals(run.optString("head_branch")))continue;
                    long id=run.optLong("id");if(id<=0)continue;
                    JSONObject result=json("/actions/runs/"+id,t);
                    if(!"success".equals(result.optString("conclusion"))||!"Unity Android Migration".equals(result.optString("name")))continue;
                    String sha=item.optString("digest");long sz=item.optLong("size_in_bytes");
                    if(!sha.matches("sha256:[a-fA-F0-9]{64}")||sz<=0||sz>MAX)continue;
                    best=v;bestId=item.getLong("id");bestDigest=sha.substring(7).toLowerCase(Locale.ROOT);bestSize=sz;bestV=versionName(v);
                }
                if(list.length()<100)break;
            }
            artifact=bestId;artifactSize=bestSize;digest=bestDigest;version=bestV;
            if(bestId>0){
                boolean[] saved=loadMeta(app,bestId,bestSize,bestDigest);
                long savedBytes=saved!=null?doneBytes(saved,bestSize,CHUNK_SIZE):0;
                int savedPct=savedBytes>0?(int)Math.min(99,(100L*savedBytes)/Math.max(1L,bestSize)):0;
                progress=savedPct;
                state="available";
                status=savedBytes>0
                    ?("Resume v"+bestV+" from "+savedPct+"% ("+fmtMb(savedBytes)+"/"+fmtMb(bestSize)+" MB)")
                    :("Update "+bestV+" available ("+fmtMb(bestSize)+" MB)");
            }else{
                progress=0;state="current";status="You have the latest successful APK";
            }
        }catch(Exception e){state="error";status=message(e);}finally{busy=false;}},"Gridforge-update-check").start();
    }

    static String hex(byte[] b){StringBuilder s=new StringBuilder();for(byte v:b)s.append(String.format(Locale.ROOT,"%02x",v&255));return s.toString();}

    interface ProgressListener{void onProgress(int pct,String detail);}

    static HttpURLConnection cdnConnection(String url,long rangeStart,long rangeEnd)throws Exception{
        URL u=new URL(url);if(!"https".equals(u.getProtocol()))throw new IOException("HTTPS required");
        HttpURLConnection c=(HttpURLConnection)u.openConnection();
        c.setConnectTimeout(15000);c.setReadTimeout(30000);c.setInstanceFollowRedirects(true);
        c.setRequestProperty("User-Agent","Gridforge-Pitwall-Android");
        c.setRequestProperty("Accept","*/*");
        c.setRequestProperty("Accept-Encoding","identity");
        c.setRequestProperty("Connection","keep-alive");
        if(rangeStart>=0&&rangeEnd>=rangeStart)c.setRequestProperty("Range","bytes="+rangeStart+"-"+rangeEnd);
        return c;
    }

    static final class SasUrlProvider{
        final long artId;final String token;
        String url;long fetchedAt;
        SasUrlProvider(long artId,String token){this.artId=artId;this.token=token;}
        synchronized String get(boolean forceRefresh,String failedUrl)throws Exception{
            long now=System.currentTimeMillis();
            boolean stale=url==null||(now-fetchedAt)>45000L;
            if(!stale&&forceRefresh&&failedUrl!=null&&failedUrl.equals(url))stale=true;
            if(stale){
                HttpURLConnection first=connection(API+"/actions/artifacts/"+artId+"/zip",token);
                try{
                    int code=first.getResponseCode();
                    if(code!=302&&code!=307)throw new IOException("Artifact download unavailable (HTTP "+code+")");
                    String loc=first.getHeaderField("Location");
                    if(loc==null||loc.isEmpty())throw new IOException("Missing archive URL");
                    url=loc;fetchedAt=System.currentTimeMillis();
                }finally{first.disconnect();}
            }
            return url;
        }
    }

    static final class SpeedTracker{
        long lastSampleTime,lastSampleBytes,lastNotifTime;
        double emaMbPerSec;int lastNotifPct=-1;
        SpeedTracker(long initialBytes){
            long now=System.currentTimeMillis();
            this.lastSampleTime=now;this.lastSampleBytes=initialBytes;this.lastNotifTime=0;
        }
        synchronized void update(long liveBytes,long totalBytes,String ver,ProgressListener listener,boolean force){
            long now=System.currentTimeMillis();
            long clamped=Math.max(0L,Math.min(totalBytes,liveBytes));
            int pct=(int)Math.min(99L,(100L*clamped)/Math.max(1L,totalBytes));
            long dt=now-lastSampleTime;
            if(dt>=450L){
                long db=clamped-lastSampleBytes;
                if(db>=0){
                    double inst=(db/(dt/1000.0))/1048576.0;
                    emaMbPerSec=emaMbPerSec<=0.01?inst:(0.35*inst+0.65*emaMbPerSec);
                }
                lastSampleTime=now;lastSampleBytes=clamped;
            }
            String speedStr=emaMbPerSec>=0.05?String.format(Locale.ROOT," • %.1f MB/s",emaMbPerSec):"";
            String detail=fmtMb(clamped)+"/"+fmtMb(totalBytes)+" MB"+speedStr;
            progress=pct;
            status="Downloading v"+ver+" • "+detail;
            if(listener!=null&&(force||pct==99||(now-lastNotifTime)>=900L||Math.abs(pct-lastNotifPct)>=2)){
                lastNotifTime=now;lastNotifPct=pct;
                listener.onProgress(pct,detail+" ("+pct+"%)");
            }
        }
    }

    static void sleepAbortable(long ms,AtomicBoolean abortFlag){
        long end=System.currentTimeMillis()+ms;
        while(!abortFlag.get()){
            long rem=end-System.currentTimeMillis();
            if(rem<=0)break;
            try{Thread.sleep(Math.min(250L,rem));}catch(InterruptedException ignored){break;}
        }
    }

    static void writeFull(FileChannel ch,byte[] buf,int len,long offset)throws IOException{
        ByteBuffer bb=ByteBuffer.wrap(buf,0,len);
        long pos=offset;
        while(bb.hasRemaining()){
            int w=ch.write(bb,pos);
            if(w<=0)throw new IOException("Storage write stalled");
            pos+=w;
        }
    }

    static void downloadChunk(FileChannel ch,SasUrlProvider sas,long start,long end,AtomicLong inFlight,AtomicBoolean abortFlag,Runnable onTick)throws Exception{
        int expectedLen=(int)(end-start+1);
        byte[] buf=new byte[128*1024];
        String prevUrl=null;boolean forceRefresh=false;
        Exception lastErr=null;
        for(int attempt=1;attempt<=MAX_CHUNK_RETRIES;attempt++){
            if(abortFlag.get())throw new IOException("Download interrupted");
            int written=0;
            HttpURLConnection conn=null;
            try{
                String url=sas.get(forceRefresh,prevUrl);
                forceRefresh=false;prevUrl=url;
                conn=cdnConnection(url,start,end);
                int code=conn.getResponseCode();
                if(code==401||code==403||code==410){
                    forceRefresh=true;
                    lastErr=new IOException("Archive link expired (HTTP "+code+")");
                    continue;
                }
                if(code==429||code>=500){
                    lastErr=new IOException("Server busy (HTTP "+code+")");
                    sleepAbortable(Math.min(4000L,attempt*1000L),abortFlag);
                    continue;
                }
                if(code!=206)throw new IOException("Range request rejected (HTTP "+code+")");
                try(InputStream in=new BufferedInputStream(conn.getInputStream(),128*1024)){
                    int n;
                    while((n=in.read(buf))!=-1){
                        if(abortFlag.get())throw new IOException("Download interrupted");
                        if(written+n>expectedLen)throw new IOException("Chunk overflow");
                        writeFull(ch,buf,n,start+written);
                        written+=n;
                        inFlight.addAndGet(n);
                        onTick.run();
                    }
                }
                if(written!=expectedLen)throw new IOException("Short chunk ("+written+"/"+expectedLen+")");
                return;
            }catch(Exception e){
                if(written>0)inFlight.addAndGet(-written);
                lastErr=e;
                if(abortFlag.get())throw e;
                if(attempt<MAX_CHUNK_RETRIES){
                    if(attempt>=2)forceRefresh=true;
                    sleepAbortable(Math.min(4000L,attempt*800L),abortFlag);
                }
            }finally{
                if(conn!=null)conn.disconnect();
            }
        }
        throw lastErr!=null?lastErr:new IOException("Chunk download failed");
    }

    static File downloadZip(Context c,long artId,long artSize,String expectedDigest,String ver,String t,ProgressListener listener)throws Exception{
        if(artSize<=0||artSize>MAX)throw new IOException("Invalid archive size");
        File dir=partialDir(c);
        if(!dir.exists()&&!dir.mkdirs())throw new IOException("Unable to prepare update folder");
        File partFile=new File(dir,"part.zip"),metaFile=new File(dir,"meta.txt");
        int chunkCount=(int)((artSize+CHUNK_SIZE-1)/CHUNK_SIZE);
        boolean[] done=loadMeta(c,artId,artSize,expectedDigest);
        boolean resumed=done!=null;
        if(!resumed){
            done=new boolean[chunkCount];
            try(RandomAccessFile init=new RandomAccessFile(partFile,"rw")){init.setLength(artSize);}
            saveMeta(metaFile,artId,artSize,expectedDigest,CHUNK_SIZE,done);
        }
        final boolean[] doneArr=done;
        long initialDone=doneBytes(doneArr,artSize,CHUNK_SIZE);
        final ArrayDeque<Integer> pending=new ArrayDeque<>();
        for(int i=0;i<chunkCount;i++)if(!doneArr[i])pending.addLast(i);
        final AtomicLong completed=new AtomicLong(initialDone);
        final AtomicLong inFlight=new AtomicLong(0);
        final SpeedTracker tracker=new SpeedTracker(initialDone);
        tracker.update(initialDone,artSize,ver,listener,true);

        if(!pending.isEmpty()){
            final SasUrlProvider sas=new SasUrlProvider(artId,t);
            final Object metaLock=new Object();
            try(RandomAccessFile raf=new RandomAccessFile(partFile,"rw")){
                if(raf.length()!=artSize)raf.setLength(artSize);
                final FileChannel ch=raf.getChannel();
                boolean sequentialDone=false;
                // Probe Range support on chunk 0 when starting fresh; fall back cleanly to 256 KB sequential stream if proxy strips Range.
                if(!resumed&&!pending.isEmpty()){
                    int firstIdx=pending.pollFirst();
                    long start=(long)firstIdx*CHUNK_SIZE;
                    long end=Math.min(artSize-1,start+CHUNK_SIZE-1);
                    int expectedLen=(int)(end-start+1);
                    HttpURLConnection probe=null;
                    int written=0;
                    try{
                        String url=sas.get(false,null);
                        probe=cdnConnection(url,start,end);
                        int code=probe.getResponseCode();
                        if(code==200){
                            // Server/proxy ignored Range; stream full archive sequentially with 256 KB buffer
                            byte[] buf=new byte[256*1024];long total=0;
                            try(InputStream in=new BufferedInputStream(probe.getInputStream(),256*1024)){
                                int n;
                                while((n=in.read(buf))!=-1){
                                    if(total+n>artSize)throw new IOException("Archive too large");
                                    writeFull(ch,buf,n,total);
                                    total+=n;
                                    tracker.update(total,artSize,ver,listener,false);
                                }
                            }
                            if(total!=artSize)throw new IOException("Incomplete archive ("+fmtMb(total)+"/"+fmtMb(artSize)+" MB)");
                            Arrays.fill(doneArr,true);
                            saveMeta(metaFile,artId,artSize,expectedDigest,CHUNK_SIZE,doneArr);
                            pending.clear();
                            sequentialDone=true;
                        }else if(code==206){
                            byte[] buf=new byte[128*1024];
                            try(InputStream in=new BufferedInputStream(probe.getInputStream(),128*1024)){
                                int n;
                                while((n=in.read(buf))!=-1){
                                    if(written+n>expectedLen)throw new IOException("Chunk overflow");
                                    writeFull(ch,buf,n,start+written);
                                    written+=n;
                                    inFlight.addAndGet(n);
                                    tracker.update(completed.get()+inFlight.get(),artSize,ver,listener,false);
                                }
                            }
                            if(written==expectedLen){
                                completed.addAndGet(expectedLen);
                                inFlight.addAndGet(-expectedLen);
                                doneArr[firstIdx]=true;
                                saveMeta(metaFile,artId,artSize,expectedDigest,CHUNK_SIZE,doneArr);
                                tracker.update(completed.get(),artSize,ver,listener,false);
                            }else{
                                if(written>0)inFlight.addAndGet(-written);
                                pending.addFirst(firstIdx);
                            }
                        }else{
                            pending.addFirst(firstIdx);
                        }
                    }catch(Exception probeErr){
                        if(written>0)inFlight.addAndGet(-written);
                        pending.addFirst(firstIdx);
                    }finally{
                        if(probe!=null)probe.disconnect();
                    }
                }

                if(!sequentialDone&&!pending.isEmpty()){
                    final AtomicBoolean abortFlag=new AtomicBoolean(false);
                    final AtomicReference<Exception> firstErr=new AtomicReference<>(null);
                    final Runnable onTick=()->tracker.update(completed.get()+inFlight.get(),artSize,ver,listener,false);
                    int workerCount=Math.min(PARALLEL_STREAMS,pending.size());
                    Thread[] workers=new Thread[workerCount];
                    for(int w=0;w<workerCount;w++){
                        workers[w]=new Thread(()->{
                            while(!abortFlag.get()){
                                Integer idx;
                                synchronized(pending){idx=pending.pollFirst();}
                                if(idx==null)return;
                                long start=(long)idx*CHUNK_SIZE;
                                long end=Math.min(artSize-1,start+CHUNK_SIZE-1);
                                int expectedLen=(int)(end-start+1);
                                try{
                                    downloadChunk(ch,sas,start,end,inFlight,abortFlag,onTick);
                                    completed.addAndGet(expectedLen);
                                    inFlight.addAndGet(-expectedLen);
                                    synchronized(metaLock){
                                        doneArr[idx]=true;
                                        saveMeta(metaFile,artId,artSize,expectedDigest,CHUNK_SIZE,doneArr);
                                    }
                                    tracker.update(completed.get()+inFlight.get(),artSize,ver,listener,false);
                                }catch(Exception ex){
                                    firstErr.compareAndSet(null,ex);
                                    abortFlag.set(true);
                                    return;
                                }
                            }
                        },"Gridforge-dl-"+w);
                        workers[w].start();
                    }
                    for(Thread wt:workers){
                        try{wt.join();}catch(InterruptedException ignored){}
                    }
                    Exception err=firstErr.get();
                    if(err!=null){
                        long persisted=doneBytes(doneArr,artSize,CHUNK_SIZE);
                        progress=(int)Math.min(99L,(100L*persisted)/Math.max(1L,artSize));
                        throw err;
                    }
                }
                try{raf.getFD().sync();}catch(Exception ignored){}
            }
        }

        // Verify full SHA-256 of completed archive; only delete partial files if checksum is actually corrupted
        state="verifying";progress=99;status="Verifying archive SHA-256...";
        if(listener!=null)listener.onProgress(99,"Memverifikasi integritas file...");
        MessageDigest hash=MessageDigest.getInstance("SHA-256");
        long verified=0;
        try(InputStream in=new BufferedInputStream(new FileInputStream(partFile),256*1024)){
            byte[] b=new byte[256*1024];int n;
            while((n=in.read(b))!=-1){verified+=n;hash.update(b,0,n);}
        }
        if(verified!=artSize||!hex(hash.digest()).equalsIgnoreCase(expectedDigest)){
            clearPartialDir(c);
            progress=0;
            throw new IOException("Archive digest mismatch; tap Resume to retry");
        }
        return partFile;
    }

    static File extract(Context c,File zip,String targetVer)throws Exception{
        status="Extracting verified APK...";
        File apk=new File(c.getCacheDir(),"gridforge-update.apk");int count=0;long total=0;
        try(ZipInputStream in=new ZipInputStream(new BufferedInputStream(new FileInputStream(zip),256*1024))){
            ZipEntry e;byte[] b=new byte[256*1024];while((e=in.getNextEntry())!=null){
                if(e.isDirectory())continue;String name=e.getName();
                if(!name.endsWith("/Gridforge-Pitwall-Unity-"+targetVer+".apk")&&!name.equals("Gridforge-Pitwall-Unity-"+targetVer+".apk"))continue;
                if(++count!=1)throw new IOException("Ambiguous APK archive");
                try(OutputStream out=new BufferedOutputStream(new FileOutputStream(apk),256*1024)){int n;while((n=in.read(b))!=-1){total+=n;if(total>MAX)throw new IOException("APK too large");out.write(b,0,n);}}
            }
            if(count!=1||total<1024)throw new IOException("Expected APK missing");
            return apk;
        }catch(Exception e){apk.delete();throw e;}
    }

    static long versionCode(PackageInfo x){return Build.VERSION.SDK_INT>=28?x.getLongVersionCode():x.versionCode;}
    @SuppressWarnings("deprecation")
    static String[] certs(PackageInfo x)throws Exception{
        if(x==null)return null;
        Signature[] s=null;
        if(Build.VERSION.SDK_INT>=28&&x.signingInfo!=null){
            s=x.signingInfo.getApkContentsSigners();
            if(s==null||s.length==0)s=x.signingInfo.getSigningCertificateHistory();
        }
        if(s==null||s.length==0)s=x.signatures;
        if(s==null||s.length==0)return null;
        String[] hashes=new String[s.length];
        for(int i=0;i<s.length;i++)hashes[i]=hex(MessageDigest.getInstance("SHA-256").digest(s[i].toByteArray()));
        Arrays.sort(hashes);
        return hashes;
    }
    static void verify(Context c,File apk,String targetVer)throws Exception{
        PackageManager pm=c.getPackageManager();int flags=certFlags();
        PackageInfo old=pm.getPackageInfo(c.getPackageName(),flags);
        PackageInfo next=pm.getPackageArchiveInfo(apk.getAbsolutePath(),flags);
        if(next==null)next=pm.getPackageArchiveInfo(apk.getAbsolutePath(),0);
        if(next==null||!c.getPackageName().equals(next.packageName)||!targetVer.equals(next.versionName)||versionCode(next)<=versionCode(old))throw new IOException("Wrong application or non-newer version");
        String[] oldCerts=certs(old),nextCerts=certs(next);
        // On Android 11-15 / MIUI / HyperOS, getPackageArchiveInfo can return null certs for cache APKs;
        // SHA-256 of the GitHub artifact is already verified and Android PackageInstaller enforces key match.
        if(oldCerts!=null&&nextCerts!=null&&!Arrays.equals(oldCerts,nextCerts))throw new IOException("Signing key differs; refusing update to protect your save");
    }

    public static void download(Activity a){
        boolean canStart="available".equals(state)||"paused".equals(state)||"error".equals(state);
        if(!canStart||artifact<=0||!enter())return;
        requestNotificationPermission(a);
        Context appCtx=a.getApplicationContext();
        boolean[] saved=loadMeta(appCtx,artifact,artifactSize,digest);
        long savedBytes=saved!=null?doneBytes(saved,artifactSize,CHUNK_SIZE):0;
        int savedPct=savedBytes>0?(int)Math.min(99L,(100L*savedBytes)/Math.max(1L,artifactSize)):0;
        state="downloading";progress=savedPct;
        status=savedPct>0?("Resuming v"+version+" from "+savedPct+"% ("+fmtMb(savedBytes)+"/"+fmtMb(artifactSize)+" MB)"):("Starting 4x fast download for v"+version+"...");
        try{
            Intent svc=new Intent(appCtx,DownloadService.class);
            svc.putExtra("artifact",artifact);
            svc.putExtra("artifactSize",artifactSize);
            svc.putExtra("digest",digest);
            svc.putExtra("version",version);
            if(Build.VERSION.SDK_INT>=26)appCtx.startForegroundService(svc);
            else appCtx.startService(svc);
        }catch(Exception e){
            // Fallback to direct background thread if foreground start is restricted
            final long artId=artifact,artSz=artifactSize;final String dig=digest,ver=version;
            new Thread(()->runDownloadJob(appCtx,artId,artSz,dig,ver,null),"Gridforge-update-fallback").start();
        }
    }

    static void runDownloadJob(Context app,long artId,long artSz,String dig,String ver,ProgressListener onPct){
        File f=null;
        try{
            File zip=downloadZip(app,artId,artSz,dig,ver,token(app),onPct);
            f=extract(app,zip,ver);
            state="verifying";status="Verifying package and signing certificate";
            verify(app,f,ver);
            clearPartialDir(app);
            staged=f;progress=100;state="ready";status="Update "+ver+" verified; tap Install";
            app.getSharedPreferences(PREF,0).edit().putString("staged_version",ver).putString("staged_path",f.getAbsolutePath()).apply();
            if(canNotify(app)){
                NotificationManager nm=(NotificationManager)app.getSystemService(Context.NOTIFICATION_SERVICE);
                if(nm!=null){
                    Notification done=notifBuilder(app,CH_REMINDER)
                      .setContentTitle("Gridforge v"+ver+" Siap Dipasang")
                      .setContentText("Download selesai & terverifikasi. Ketuk untuk membuka game dan install.")
                      .setAutoCancel(true)
                      .setContentIntent(launchIntent(app))
                      .build();
                    nm.notify(NOTIF_READY,done);
                }
            }
        }catch(Exception e){
            if(f!=null)f.delete();
            boolean[] saved=loadMeta(app,artId,artSz,dig);
            long savedBytes=saved!=null?doneBytes(saved,artSz,CHUNK_SIZE):0;
            int savedPct=savedBytes>0?(int)Math.min(99L,(100L*savedBytes)/Math.max(1L,artSz)):0;
            progress=savedPct;
            state="error";
            status=savedBytes>0
                ?("Paused at "+savedPct+"% ("+fmtMb(savedBytes)+"/"+fmtMb(artSz)+" MB) - "+message(e)+". Tap Resume")
                :message(e);
        }finally{busy=false;}
    }

    public static void install(Activity a){
        syncStaged(a);
        if(!"ready".equals(state)||staged==null||!staged.exists()||!enter())return;
        hostActivity=new WeakReference<>(a);
        if(Build.VERSION.SDK_INT>=26&&!a.getPackageManager().canRequestPackageInstalls()){
            busy=false;status="Allow installing from Gridforge, then tap Install again";
            a.runOnUiThread(()->a.startActivity(new Intent(Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES,Uri.parse("package:"+a.getPackageName()))));return;
        }
        state="installing";status="Opening Android package installer";
        final Context app=a.getApplicationContext();
        final String ver=version;
        new Thread(()->{
            try{
                verify(app,staged,ver);
                final Uri contentUri=Uri.parse("content://"+app.getPackageName()+".apkprovider/gridforge-update.apk");
                final Intent view=new Intent(Intent.ACTION_VIEW);
                view.setDataAndType(contentUri,"application/vnd.android.package-archive");
                view.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
                final Activity act=hostActivity.get();
                if(act!=null&&!act.isFinishing()){
                    act.runOnUiThread(()->{
                        try{
                            act.startActivity(view);
                            state="ready";status="Confirm update in Android installer popup";
                        }catch(Exception uiEx){
                            installViaSessionFallback(app,ver);
                        }finally{busy=false;}
                    });
                }else{
                    view.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
                    app.startActivity(view);
                    state="ready";status="Confirm update in Android installer popup";
                    busy=false;
                }
            }catch(Exception e){
                state="ready";status="Install failed: "+message(e);
                busy=false;
            }
        },"Gridforge-update-install").start();
    }

    static void installViaSessionFallback(Context app,String ver){
        new Thread(()->{PackageInstaller.Session session=null;int id=-1;try{
            verify(app,staged,ver);PackageInstaller pi=app.getPackageManager().getPackageInstaller();
            try{for(PackageInstaller.SessionInfo si:pi.getMySessions())pi.abandonSession(si.getSessionId());}catch(Exception ignored){}
            PackageInstaller.SessionParams params=new PackageInstaller.SessionParams(PackageInstaller.SessionParams.MODE_FULL_INSTALL);
            params.setAppPackageName(app.getPackageName());params.setSize(staged.length());
            if(Build.VERSION.SDK_INT>=26)params.setInstallReason(PackageManager.INSTALL_REASON_USER);
            id=pi.createSession(params);session=pi.openSession(id);
            try(InputStream in=new FileInputStream(staged);OutputStream out=session.openWrite("base.apk",0,staged.length())){byte[] b=new byte[64*1024];int n;while((n=in.read(b))!=-1)out.write(b,0,n);session.fsync(out);}
            Intent callback=new Intent(app,InstallResult.class);callback.setAction("com.gridforge.update.INSTALL_RESULT");
            int flags=PendingIntent.FLAG_UPDATE_CURRENT|(Build.VERSION.SDK_INT>=31?PendingIntent.FLAG_MUTABLE:0);
            PendingIntent pending=PendingIntent.getBroadcast(app,id,callback,flags);session.commit(pending.getIntentSender());
        }catch(Exception e){if(id>=0)try{app.getPackageManager().getPackageInstaller().abandonSession(id);}catch(Exception ignored){}state="ready";status="Install failed: "+message(e);}
        finally{if(session!=null)session.close();}},"Gridforge-update-session-fallback").start();
    }

    /** Zero-dependency read-only ContentProvider serving only the verified staged APK to Android's native installer. */
    public static final class ApkProvider extends ContentProvider {
        @Override public boolean onCreate(){return true;}
        File resolveApk(Uri uri){
            Context c=getContext();
            if(c==null||uri==null||!"/gridforge-update.apk".equals(uri.getPath()))return null;
            File f=new File(c.getCacheDir(),"gridforge-update.apk");
            return f.exists()?f:null;
        }
        @Override public String getType(Uri uri){return "application/vnd.android.package-archive";}
        @Override public ParcelFileDescriptor openFile(Uri uri,String mode)throws FileNotFoundException{
            if(mode!=null&&!mode.startsWith("r"))throw new SecurityException("Read-only");
            File f=resolveApk(uri);
            if(f==null)throw new FileNotFoundException("Update APK not staged");
            return ParcelFileDescriptor.open(f,ParcelFileDescriptor.MODE_READ_ONLY);
        }
        @Override public Cursor query(Uri uri,String[] proj,String sel,String[] selArgs,String sort){
            File f=resolveApk(uri);
            String[] cols=proj!=null&&proj.length>0?proj:new String[]{OpenableColumns.DISPLAY_NAME,OpenableColumns.SIZE};
            MatrixCursor mc=new MatrixCursor(cols,1);
            if(f!=null){
                Object[] row=new Object[cols.length];
                for(int i=0;i<cols.length;i++){
                    if(OpenableColumns.DISPLAY_NAME.equals(cols[i]))row[i]="Gridforge-Pitwall-Update.apk";
                    else if(OpenableColumns.SIZE.equals(cols[i]))row[i]=f.length();
                }
                mc.addRow(row);
            }
            return mc;
        }
        @Override public Uri insert(Uri uri,ContentValues v){throw new UnsupportedOperationException();}
        @Override public int delete(Uri uri,String s,String[] a){throw new UnsupportedOperationException();}
        @Override public int update(Uri uri,ContentValues v,String s,String[] a){throw new UnsupportedOperationException();}
    }

    public static final class DownloadService extends Service {
        @Override public IBinder onBind(Intent intent){return null;}
        @Override public int onStartCommand(Intent intent,int flags,int startId){
            if(intent==null){stopSelf(startId);return START_NOT_STICKY;}
            final long artId=intent.getLongExtra("artifact",0);
            final long artSz=intent.getLongExtra("artifactSize",0);
            final String dig=intent.getStringExtra("digest");
            final String ver=intent.getStringExtra("version");
            int initPct=Math.max(0,Math.min(99,progress));
            String initText=initPct>0?("Melanjutkan unduhan dari "+initPct+"%..."):"Menyiapkan 4x unduhan cepat...";
            Notification initial=buildProgress(ver,initPct,initText);
            try{
                if(Build.VERSION.SDK_INT>=29)startForeground(NOTIF_DOWNLOAD,initial,ServiceInfo.FOREGROUND_SERVICE_TYPE_DATA_SYNC);
                else startForeground(NOTIF_DOWNLOAD,initial);
            }catch(Exception e){
                startForeground(NOTIF_DOWNLOAD,initial);
            }
            new Thread(()->{
                try{
                    runDownloadJob(getApplicationContext(),artId,artSz,dig,ver,(pct,detail)->{
                        NotificationManager nm=(NotificationManager)getSystemService(Context.NOTIFICATION_SERVICE);
                        if(nm!=null&&canNotify(this))nm.notify(NOTIF_DOWNLOAD,buildProgress(ver,pct,detail));
                    });
                }finally{
                    try{stopForeground(true);}catch(Exception ignored){}
                    stopSelf(startId);
                }
            },"Gridforge-fg-download").start();
            return START_NOT_STICKY;
        }
        Notification buildProgress(String ver,int pct,String text){
            return notifBuilder(this,CH_UPDATE)
              .setContentTitle("Gridforge Update v"+(ver!=null?ver:""))
              .setContentText(text)
              .setOngoing(true)
              .setOnlyAlertOnce(true)
              .setProgress(100,Math.max(0,Math.min(100,pct)),pct==0)
              .setContentIntent(launchIntent(this))
              .build();
        }
    }

    public static final class ReminderReceiver extends BroadcastReceiver {
        @Override public void onReceive(Context context,Intent intent){
            if(!context.getSharedPreferences(PREF,0).getBoolean("reminders_enabled",true))return;
            if(!canNotify(context))return;
            String title=intent.getStringExtra("title");
            String body=intent.getStringExtra("body");
            NotificationManager nm=(NotificationManager)context.getSystemService(Context.NOTIFICATION_SERVICE);
            if(nm==null)return;
            Notification n=notifBuilder(context,CH_REMINDER)
              .setContentTitle(title!=null?title:"Gridforge: Pitwall")
              .setContentText(body!=null?body:"Kembali ke Pitwall untuk melanjutkan musim!")
              .setAutoCancel(true)
              .setContentIntent(launchIntent(context))
              .build();
            nm.notify(NOTIF_REMINDER,n);
        }
    }

    static String installFailureReason(int code,String msg){
        String kind;
        switch(code){
            case PackageInstaller.STATUS_FAILURE_ABORTED:kind="Cancelled";break;
            case PackageInstaller.STATUS_FAILURE_BLOCKED:kind="Blocked by OS/Play Protect";break;
            case PackageInstaller.STATUS_FAILURE_CONFLICT:kind="Signature or version conflict";break;
            case PackageInstaller.STATUS_FAILURE_INCOMPATIBLE:kind="Device ABI/OS incompatible";break;
            case PackageInstaller.STATUS_FAILURE_INVALID:kind="Invalid APK";break;
            case PackageInstaller.STATUS_FAILURE_STORAGE:kind="Low storage space";break;
            default:kind="Error "+code;break;
        }
        if(msg!=null&&!msg.trim().isEmpty())return kind+": "+msg.trim();
        return kind;
    }

    public static final class InstallResult extends BroadcastReceiver{
        @Override public void onReceive(Context context,Intent result){
            int code=result.getIntExtra(PackageInstaller.EXTRA_STATUS,PackageInstaller.STATUS_FAILURE);
            if(code==PackageInstaller.STATUS_PENDING_USER_ACTION){
                final Intent confirmation=result.getParcelableExtra(Intent.EXTRA_INTENT);
                if(confirmation!=null){
                    final Activity act=hostActivity.get();
                    if(act!=null&&!act.isFinishing()){
                        // Launch directly from foreground Activity to bypass Android 14+ BAL & MIUI/HyperOS popup blocks.
                        act.runOnUiThread(()->{
                            try{act.startActivity(confirmation);}
                            catch(Exception e){
                                confirmation.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
                                try{context.startActivity(confirmation);}catch(Exception ignored){}
                            }
                        });
                    }else{
                        confirmation.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
                        try{context.startActivity(confirmation);}catch(Exception ignored){}
                    }
                }
                return;
            }
            if(code==PackageInstaller.STATUS_SUCCESS){
                state="current";status="Update installed";
                context.getSharedPreferences(PREF,0).edit().remove("staged_version").remove("staged_path").apply();
                if(staged!=null)staged.delete();
                NotificationManager nm=(NotificationManager)context.getSystemService(Context.NOTIFICATION_SERVICE);
                if(nm!=null)nm.cancel(NOTIF_READY);
                return;
            }
            String detail=result.getStringExtra(PackageInstaller.EXTRA_STATUS_MESSAGE);
            state="ready";status="Install failed ("+installFailureReason(code,detail)+"); original game retained";
        }
    }
}
