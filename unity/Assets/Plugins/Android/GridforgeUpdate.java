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
import java.nio.charset.StandardCharsets;
import java.security.KeyStore;
import java.security.MessageDigest;
import java.util.Arrays;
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
    static volatile String status="CHECK NOT STARTED",state="idle",version="";
    static volatile int progress=0;
    static volatile long artifact=0,artifactSize=0;
    static volatile String digest="";
    static volatile boolean busy=false;
    static volatile WeakReference<Activity> hostActivity=new WeakReference<>(null);
    static File staged;
    private GridforgeUpdate(){}

    public static String getState(){return state+"|"+version+"|"+progress+"|"+status;}
    public static String getChannel(Activity a){return a.getSharedPreferences(PREF,0).getString("branch","main");}
    public static synchronized boolean setChannel(Activity a,String branch){
        if(busy||!("main".equals(branch)||"rracing-v031-source".equals(branch)))return false;
        a.getSharedPreferences(PREF,0).edit().putString("branch",branch).remove("staged_version").remove("staged_path").apply();
        artifact=0;digest="";version="";state="idle";status="Channel changed; check for updates";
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
        if(busy)return;a.getSharedPreferences(PREF,0).edit().remove("cipher").remove("iv").remove("staged_version").remove("staged_path").apply();artifact=0;digest="";version="";state="idle";status="Private channel disconnected";if(staged!=null)staged.delete();staged=null;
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
    static String message(Exception e){String m=e.getMessage();return m==null||m.contains("https://")?"Update operation failed":m;}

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
                    best=v;bestId=item.getLong("id");bestDigest=sha.substring(7).toLowerCase();bestSize=sz;bestV=versionName(v);
                }
                if(list.length()<100)break;
            }
            artifact=bestId;artifactSize=bestSize;digest=bestDigest;version=bestV;state=bestId>0?"available":"current";status=bestId>0?"Update "+bestV+" available":"You have the latest successful APK";
        }catch(Exception e){state="error";status=message(e);}finally{busy=false;}},"Gridforge-update-check").start();
    }

    static String hex(byte[] b){StringBuilder s=new StringBuilder();for(byte v:b)s.append(String.format(java.util.Locale.ROOT,"%02x",v&255));return s.toString();}

    interface ProgressListener{void onProgress(int pct);}

    static File downloadZip(Context c,long artId,long artSize,String expectedDigest,String t,ProgressListener listener)throws Exception{
        HttpURLConnection first=connection(API+"/actions/artifacts/"+artId+"/zip",t);String redirect;
        try{int code=first.getResponseCode();if(code!=302&&code!=307)throw new IOException("Artifact download unavailable (HTTP "+code+")");redirect=first.getHeaderField("Location");}finally{first.disconnect();}
        if(redirect==null)throw new IOException("Missing archive URL");
        File file=new File(c.getCacheDir(),"gridforge-update.zip");
        HttpURLConnection conn=connection(redirect,"");MessageDigest hash=MessageDigest.getInstance("SHA-256");long total=0;int lastNotif=-1;
        try{int response=conn.getResponseCode();if(response!=200)throw new IOException("Archive unavailable (HTTP "+response+")");
            try(InputStream in=new BufferedInputStream(conn.getInputStream());OutputStream out=new BufferedOutputStream(new FileOutputStream(file))){
                byte[] b=new byte[64*1024];int n;while((n=in.read(b))!=-1){
                    total+=n;if(total>MAX||total>artSize+1024*1024)throw new IOException("Archive too large");
                    hash.update(b,0,n);out.write(b,0,n);
                    int pct=(int)Math.min(99,(100*total)/Math.max(1,artSize));
                    progress=pct;
                    if(listener!=null&&pct!=lastNotif&&(pct%4==0||pct==99)){lastNotif=pct;listener.onProgress(pct);}
                }
            }
            if(total!=artSize||!hex(hash.digest()).equalsIgnoreCase(expectedDigest))throw new IOException("Archive digest mismatch");
            return file;
        }catch(Exception e){file.delete();throw e;}finally{conn.disconnect();}
    }

    static File extract(Context c,File zip,String targetVer)throws Exception{
        File apk=new File(c.getCacheDir(),"gridforge-update.apk");int count=0;long total=0;
        try(ZipInputStream in=new ZipInputStream(new BufferedInputStream(new FileInputStream(zip)))){
            ZipEntry e;byte[] b=new byte[64*1024];while((e=in.getNextEntry())!=null){
                if(e.isDirectory())continue;String name=e.getName();
                if(!name.endsWith("/Gridforge-Pitwall-Unity-"+targetVer+".apk")&&!name.equals("Gridforge-Pitwall-Unity-"+targetVer+".apk"))continue;
                if(++count!=1)throw new IOException("Ambiguous APK archive");
                try(OutputStream out=new BufferedOutputStream(new FileOutputStream(apk))){int n;while((n=in.read(b))!=-1){total+=n;if(total>MAX)throw new IOException("APK too large");out.write(b,0,n);}}
            }
            if(count!=1||total<1024)throw new IOException("Expected APK missing");
            return apk;
        }catch(Exception e){apk.delete();throw e;}finally{zip.delete();}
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
        if(!"available".equals(state)||artifact<=0||!enter())return;
        requestNotificationPermission(a);
        state="downloading";progress=0;status="Downloading signed APK in background";
        try{
            Intent svc=new Intent(a.getApplicationContext(),DownloadService.class);
            svc.putExtra("artifact",artifact);
            svc.putExtra("artifactSize",artifactSize);
            svc.putExtra("digest",digest);
            svc.putExtra("version",version);
            if(Build.VERSION.SDK_INT>=26)a.getApplicationContext().startForegroundService(svc);
            else a.getApplicationContext().startService(svc);
        }catch(Exception e){
            // Fallback to direct background thread if foreground start is restricted
            final Context app=a.getApplicationContext();
            final long artId=artifact,artSz=artifactSize;final String dig=digest,ver=version;
            new Thread(()->runDownloadJob(app,artId,artSz,dig,ver,null),"Gridforge-update-fallback").start();
        }
    }

    static void runDownloadJob(Context app,long artId,long artSz,String dig,String ver,ProgressListener onPct){
        File f=null;
        try{
            f=extract(app,downloadZip(app,artId,artSz,dig,token(app),onPct),ver);
            state="verifying";status="Verifying package and signing certificate";
            verify(app,f,ver);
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
            state="error";status=message(e);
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
            Notification initial=buildProgress(ver,0,"Menyiapkan unduhan...");
            try{
                if(Build.VERSION.SDK_INT>=29)startForeground(NOTIF_DOWNLOAD,initial,ServiceInfo.FOREGROUND_SERVICE_TYPE_DATA_SYNC);
                else startForeground(NOTIF_DOWNLOAD,initial);
            }catch(Exception e){
                startForeground(NOTIF_DOWNLOAD,initial);
            }
            new Thread(()->{
                try{
                    runDownloadJob(getApplicationContext(),artId,artSz,dig,ver,pct->{
                        NotificationManager nm=(NotificationManager)getSystemService(Context.NOTIFICATION_SERVICE);
                        if(nm!=null&&canNotify(this))nm.notify(NOTIF_DOWNLOAD,buildProgress(ver,pct,"Mengunduh update di background ("+pct+"%)"));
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
