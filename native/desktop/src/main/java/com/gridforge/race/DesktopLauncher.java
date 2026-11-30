package com.gridforge.race;
import com.badlogic.gdx.backends.lwjgl3.*;
public class DesktopLauncher {
    public static void main(String[] args) {
        Lwjgl3ApplicationConfiguration c = new Lwjgl3ApplicationConfiguration();
        c.setTitle("Gridforge / Pitwall"); c.setWindowedMode(1600,800);
        c.setBackBufferConfig(8,8,8,8,24,0,0); c.useVsync(true); c.setForegroundFPS(60);
        c.setOpenGLEmulation(Lwjgl3ApplicationConfiguration.GLEmulation.GL30,3,2);
        new Lwjgl3Application(new PitwallGame(args.length>0 && args[0].equals("--preview")), c);
    }
}
