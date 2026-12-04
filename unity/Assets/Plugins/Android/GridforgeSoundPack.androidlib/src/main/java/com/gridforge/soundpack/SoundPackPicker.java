package com.gridforge.soundpack;

import android.app.Activity;
import android.os.Bundle;
import android.content.Intent;
import android.net.Uri;
import java.io.*;
import java.nio.charset.StandardCharsets;

public final class SoundPackPicker extends Activity {
    private static final int PICK = 47;
    private static final long MAX = 8L * 1024 * 1024;
    private File root;

    @Override public void onCreate(Bundle b) {
        super.onCreate(b);
        root = getExternalFilesDir(null);
        if (root == null) { finish(); return; }
        if (b == null) {
            status("PICKING");
            Intent i = new Intent(Intent.ACTION_OPEN_DOCUMENT);
            i.addCategory(Intent.CATEGORY_OPENABLE);
            i.setType("*/*");
            try { startActivityForResult(i, PICK); }
            catch (Exception ex) { status("ERROR: Unable to open Android file picker"); finish(); }
        }
    }
    private void status(String s) {
        try (FileOutputStream o = new FileOutputStream(new File(root,"soundpack-picker.txt"))) {
            o.write(s.getBytes(StandardCharsets.UTF_8));
        } catch (IOException ignored) {}
    }
    @Override protected void onActivityResult(int requestCode, int resultCode, Intent result) {
        super.onActivityResult(requestCode,resultCode,result);
        if (requestCode != PICK) return;
        if (resultCode != RESULT_OK || result == null || result.getData() == null) {
            status("CANCELLED"); finish(); return;
        }
        final Uri uri = result.getData();
        status("COPYING");
        new Thread(() -> {
            File partial = new File(root,"soundpack-inbox.partial");
            File complete = new File(root,"soundpack-inbox.zip");
            try (InputStream in = getContentResolver().openInputStream(uri);
                 OutputStream out = new BufferedOutputStream(new FileOutputStream(partial))) {
                if(in == null) throw new IOException("Unable to read selected file");
                byte[] buffer = new byte[64*1024];
                long total = 0;
                int n;
                while ((n = in.read(buffer)) != -1) {
                    total += n;
                    if (total > MAX) throw new IOException("Choose the mobile V2 sound pack (maximum 8 MiB)");
                    out.write(buffer,0,n);
                }
                out.flush();
            } catch(Exception ex) {
                partial.delete(); status("ERROR: "+ex.getMessage()); runOnUiThread(this::finish); return;
            }
            if(complete.exists() && !complete.delete()) {partial.delete();status("ERROR: Cannot replace import inbox");}
            else if(!partial.renameTo(complete)) {partial.delete();status("ERROR: Cannot open import inbox");}
            else status("READY");
            runOnUiThread(this::finish);
        },"GridforgeSoundPackImport").start();
    }
}
