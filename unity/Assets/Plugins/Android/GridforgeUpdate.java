package com.gridforge.update;

import android.app.Activity;
import android.app.PendingIntent;
import android.content.BroadcastReceiver;
import android.content.Context;
import android.content.Intent;
import android.content.pm.PackageInfo;
import android.content.pm.PackageInstaller;
import android.content.pm.PackageManager;
import android.content.pm.Signature;
import android.net.Uri;
import android.os.Build;
import android.provider.Settings;
import android.security.keystore.KeyGenParameterSpec;
import android.security.keystore.KeyProperties;
import android.util.Base64;
import org.json.JSONArray;
import org.json.JSONObject;

import java.io.*;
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

/** Private channel: user-owned, Actions read-only fine-grained token. Never store
 * a token in the APK or Unity save. Download and validate before Android install. */
public final class GridforgeUpdate {
    static final String API="https://api.github.com/repos/dikadwi1005-ai/formula-team-manager";
    static final String KEY="gridforge.update.aes",PREF="gridforge-private-update";
    static final Pattern VERSION=Pattern.compile("^gridforge-unity-android-(\\d+)\\.(\\d+)\\.(\\d+)$");
    static final long MAX=1500L*1024*1024;
    static volatile String status="CHECK NOT STARTED",state="idle",version="";
    static volatile int progress=0;
    static volatile long artifact=0,artifactSize=0;
    static volatile String digest="";
    static volatile boolean busy=false;
    static File staged;
    private GridforgeUpdate(){}
    public static String getState(){return state+"|"+version+"|"+progress+"|"+status;}
    public static String getChannel(Activity a){return a.getSharedPreferences(PREF,0).getString("branch","main");}
    public static synchronized boolean setChannel(Activity a,String branch){
        if(busy||!("main".equals(branch)||"rracing-v031-source".equals(branch)))return false;
        a.getSharedPreferences(PREF,0).edit().putString("branch",branch).apply();
        artifact=0;digest="";version="";state="idle";status="Channel changed; check for updates";
        if(staged!=null)staged.delete();staged=null;return true;
    }
    public static boolean hasToken(Activity a){return a.getSharedPreferences(PREF,0).contains("cipher");}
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
        if(busy)return;a.getSharedPreferences(PREF,0).edit().clear().apply();artifact=0;digest="";version="";state="idle";status="Private channel disconnected";if(staged!=null)staged.delete();staged=null;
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
        if(!enter())return;state="checking";status="Checking private update channel";progress=0;
        new Thread(()->{try{
            String t=token(a);if(t.isEmpty()){state="disconnected";status="Connect private channel in settings";return;}
            PackageInfo installed=a.getPackageManager().getPackageInfo(a.getPackageName(),0);
            int[] current=parse("gridforge-unity-android-"+installed.versionName),best=current;
            if(current==null)throw new IOException("Installed version cannot be compared safely");
            long bestId=0,bestSize=0;String bestDigest="";String bestV="";
            for(int page=1;page<=4;page++){
                JSONArray list=json("/actions/artifacts?per_page=100&page="+page,t).getJSONArray("artifacts");
                for(int i=0;i<list.length();i++){
                    JSONObject item=list.getJSONObject(i);int[] v=parse(item.optString("name"));if(!newer(v,best)||item.optBoolean("expired"))continue;
                    JSONObject run=item.optJSONObject("workflow_run");if(run==null||!getChannel(a).equals(run.optString("head_branch")))continue;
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
    static File downloadZip(Activity a,String t)throws Exception{
        HttpURLConnection first=connection(API+"/actions/artifacts/"+artifact+"/zip",t);String redirect;
        try{int code=first.getResponseCode();if(code!=302&&code!=307)throw new IOException("Artifact download unavailable (HTTP "+code+")");redirect=first.getHeaderField("Location");}finally{first.disconnect();}
        // GitHub returns a temporary signed archive URL. Never send the token to it.
        if(redirect==null)throw new IOException("Missing archive URL");
        File file=new File(a.getCacheDir(),"gridforge-update.zip");
        HttpURLConnection c=connection(redirect,"");MessageDigest hash=MessageDigest.getInstance("SHA-256");long total=0;
        try{int response=c.getResponseCode();if(response!=200)throw new IOException("Archive unavailable (HTTP "+response+")");
            try(InputStream in=new BufferedInputStream(c.getInputStream());OutputStream out=new BufferedOutputStream(new FileOutputStream(file))){
                byte[] b=new byte[64*1024];int n;while((n=in.read(b))!=-1){total+=n;if(total>MAX||total>artifactSize+1024*1024)throw new IOException("Archive too large");hash.update(b,0,n);out.write(b,0,n);progress=(int)Math.min(99,(100*total)/artifactSize);}
            }
            if(total!=artifactSize||!hex(hash.digest()).equalsIgnoreCase(digest))throw new IOException("Archive digest mismatch");
            return file;
        }catch(Exception e){file.delete();throw e;}finally{c.disconnect();}
    }
    static File extract(Activity a,File zip)throws Exception{
        File apk=new File(a.getCacheDir(),"gridforge-update.apk");int count=0;long total=0;
        try(ZipInputStream in=new ZipInputStream(new BufferedInputStream(new FileInputStream(zip)))){
            ZipEntry e;byte[] b=new byte[64*1024];while((e=in.getNextEntry())!=null){
                if(e.isDirectory())continue;String name=e.getName();
                if(!name.endsWith("/Gridforge-Pitwall-Unity-"+version+".apk")&&!name.equals("Gridforge-Pitwall-Unity-"+version+".apk"))continue;
                if(++count!=1)throw new IOException("Ambiguous APK archive");
                try(OutputStream out=new BufferedOutputStream(new FileOutputStream(apk))){int n;while((n=in.read(b))!=-1){total+=n;if(total>MAX)throw new IOException("APK too large");out.write(b,0,n);}}
            }
            if(count!=1||total<1024)throw new IOException("Expected APK missing");
            return apk;
        }catch(Exception e){apk.delete();throw e;}finally{zip.delete();}
    }
    static long versionCode(PackageInfo x){return Build.VERSION.SDK_INT>=28?x.getLongVersionCode():x.versionCode;}
    static String[] certs(PackageInfo x)throws Exception{
        Signature[] s=Build.VERSION.SDK_INT>=28&&x.signingInfo!=null?x.signingInfo.getApkContentsSigners():x.signatures;
        if(s==null||s.length==0)throw new IOException("APK signing certificate unavailable");String[] hashes=new String[s.length];for(int i=0;i<s.length;i++)hashes[i]=hex(MessageDigest.getInstance("SHA-256").digest(s[i].toByteArray()));Arrays.sort(hashes);return hashes;
    }
    static void verify(Activity a,File apk)throws Exception{
        PackageManager pm=a.getPackageManager();int flags=Build.VERSION.SDK_INT>=28?PackageManager.GET_SIGNING_CERTIFICATES:PackageManager.GET_SIGNATURES;
        PackageInfo old=pm.getPackageInfo(a.getPackageName(),flags),next=pm.getPackageArchiveInfo(apk.getAbsolutePath(),flags);
        if(next==null||!a.getPackageName().equals(next.packageName)||!version.equals(next.versionName)||versionCode(next)<=versionCode(old))throw new IOException("Wrong application or non-newer version");
        if(!Arrays.equals(certs(old),certs(next)))throw new IOException("Signing key differs; refusing update to protect your save");
    }
    public static void download(Activity a){
        if(!"available".equals(state)||artifact<=0||!enter())return;state="downloading";progress=0;status="Downloading signed APK";
        new Thread(()->{File f=null;try{
            f=extract(a,downloadZip(a,token(a)));state="verifying";status="Verifying package and signing certificate";verify(a,f);
            staged=f;progress=100;state="ready";status="Verified update; install without uninstalling";
        }catch(Exception e){if(f!=null)f.delete();state="error";status=message(e);}finally{busy=false;}},"Gridforge-update-download").start();
    }
    public static void install(Activity a){
        if(!"ready".equals(state)||staged==null||!staged.exists()||!enter())return;
        if(Build.VERSION.SDK_INT>=26&&!a.getPackageManager().canRequestPackageInstalls()){
            busy=false;status="Allow installing from Gridforge, then tap Install again";
            a.runOnUiThread(()->a.startActivity(new Intent(Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES,Uri.parse("package:"+a.getPackageName()))));return;
        }
        state="installing";status="Waiting for Android installer";
        new Thread(()->{PackageInstaller.Session session=null;int id=-1;try{
            verify(a,staged);PackageInstaller pi=a.getPackageManager().getPackageInstaller();
            PackageInstaller.SessionParams params=new PackageInstaller.SessionParams(PackageInstaller.SessionParams.MODE_FULL_INSTALL);params.setAppPackageName(a.getPackageName());params.setSize(staged.length());
            if(Build.VERSION.SDK_INT>=31)params.setRequireUserAction(PackageInstaller.SessionParams.USER_ACTION_REQUIRED);
            id=pi.createSession(params);session=pi.openSession(id);
            try(InputStream in=new FileInputStream(staged);OutputStream out=session.openWrite("base.apk",0,staged.length())){byte[] b=new byte[64*1024];int n;while((n=in.read(b))!=-1)out.write(b,0,n);session.fsync(out);}
            Intent callback=new Intent(a,InstallResult.class);callback.setAction("com.gridforge.update.INSTALL_RESULT");
            int flags=PendingIntent.FLAG_UPDATE_CURRENT|(Build.VERSION.SDK_INT>=31?PendingIntent.FLAG_MUTABLE:0);
            PendingIntent pending=PendingIntent.getBroadcast(a,id,callback,flags);session.commit(pending.getIntentSender());
        }catch(Exception e){if(id>=0)try{a.getPackageManager().getPackageInstaller().abandonSession(id);}catch(Exception ignored){}state="ready";status="Install failed: "+message(e);}
        finally{if(session!=null)session.close();busy=false;}},"Gridforge-update-install").start();
    }
    public static final class InstallResult extends BroadcastReceiver{
        @Override public void onReceive(Context context,Intent result){
            int code=result.getIntExtra(PackageInstaller.EXTRA_STATUS,PackageInstaller.STATUS_FAILURE);
            if(code==PackageInstaller.STATUS_PENDING_USER_ACTION){
                Intent confirmation=result.getParcelableExtra(Intent.EXTRA_INTENT);
                if(confirmation!=null){confirmation.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);context.startActivity(confirmation);}return;
            }
            if(code==PackageInstaller.STATUS_SUCCESS){state="current";status="Update installed";if(staged!=null)staged.delete();return;}
            state="ready";status="Install cancelled or unsuccessful; original game retained";
        }
    }
}
