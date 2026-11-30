package com.gridforge.race;
import android.os.Bundle;
import com.badlogic.gdx.backends.android.AndroidApplication;
import com.badlogic.gdx.backends.android.AndroidApplicationConfiguration;
public class AndroidLauncher extends AndroidApplication {
    @Override public void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        AndroidApplicationConfiguration c = new AndroidApplicationConfiguration();
        c.useGL30 = true; c.useImmersiveMode = true; c.useWakelock = true; c.useAccelerometer = false; c.useCompass = false;
        c.r=8; c.g=8; c.b=8; c.a=8; c.depth=24; c.stencil=0; c.numSamples=0;
        initialize(new PitwallGame(false), c);
    }
}
