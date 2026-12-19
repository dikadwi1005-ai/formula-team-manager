using System;
using System.Collections.Generic;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gridforge.UnityApp {
public enum StudioMode {
    ChooseTeam,
    CreateBranding,
    CreatePrincipal,
    HqGarage,
    RacePrep
}

/// <summary>Live 3D showroom & character showcase powered by the game's actual
/// rigged 3D F1 car chassis (VehicleRig), articulated 3D race-suit & helmet
/// figures (PitMechanicRig), and pit garage equipment (pit_equipment).</summary>
public sealed class StudioShowcase : MonoBehaviour {
    const int Layer = 28;

    public RenderTexture Texture { get; private set; }

    readonly List<Material> ownedMaterials = new List<Material>();
    readonly List<GameObject> propObjects = new List<GameObject>();

    Transform stageRoot, turntableRoot;
    Camera studioCam;
    Light keyLight, fillLight, rimLight, accentLight, dirLight;
    Material floorMat, wallMat, backPanelMat, glowStripMat, trimMat;

    VehicleRig carRig;
    string currentModelKey = "";
    PitMechanicRig actorA, actorB;
    GameObject trolleyProp, cartProp;

    StudioMode mode = StudioMode.ChooseTeam;
    int subMode;
    float clock, userYaw, targetYaw;
    Color primaryCol = new Color(.92f, .47f, .05f, 1f);
    Color secondaryCol = new Color(.10f, .12f, .16f, 1f);
    Color accentCol = new Color(.95f, .96f, .98f, 1f);
    bool built;

    static void DisposeObj(UnityEngine.Object o) {
        if (!o) return;
        if (Application.isPlaying) Destroy(o);
        else DestroyImmediate(o);
    }

    Material MakeMat(string name, Color c, float metallic = 0f, float smooth = .35f, Color? emission = null) {
        var src = Resources.Load<Material>("Gridforge/RoadMaterial");
        var shader = src ? src.shader : Shader.Find("Standard");
        var m = new Material(shader) { name = name, color = c };
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        if (emission.HasValue && m.HasProperty("_EmissionColor")) {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
        }
        ownedMaterials.Add(m);
        return m;
    }

    GameObject MakeBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, Vector3? euler = null) {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        if (euler.HasValue) go.transform.localRotation = Quaternion.Euler(euler.Value);
        go.layer = Layer;
        var r = go.GetComponent<Renderer>();
        if (r) {
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
        var col = go.GetComponent<Collider>();
        if (col) DisposeObj(col);
        return go;
    }

    Light MakeSpot(Transform parent, string name, Vector3 pos, Vector3 aim, float intensity, Color color, float range, float angle) {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.LookAt(parent.TransformPoint(aim));
        var l = go.AddComponent<Light>();
        l.type = LightType.Spot;
        l.cullingMask = 1 << Layer;
        l.intensity = intensity;
        l.color = color;
        l.range = range;
        l.spotAngle = angle;
        l.shadows = LightShadows.None;
        return l;
    }

    public void EnsureBuilt() {
        if (built) return;
        built = true;
        transform.position = new Vector3(9200f, 0f, 9200f);

        stageRoot = new GameObject("Studio Stage").transform;
        stageRoot.SetParent(transform, false);
        stageRoot.gameObject.layer = Layer;

        turntableRoot = new GameObject("Turntable").transform;
        turntableRoot.SetParent(stageRoot, false);
        turntableRoot.gameObject.layer = Layer;

        // Shared Studio Materials (tinted dynamically per mode & selected team)
        floorMat = MakeMat("Studio Floor", new Color(.22f, .24f, .28f, 1f), .28f, .68f);
        wallMat = MakeMat("Studio Wall", new Color(.14f, .16f, .21f, 1f), .12f, .34f);
        backPanelMat = MakeMat("Studio Back Panel", new Color(.10f, .12f, .17f, 1f), .16f, .42f);
        glowStripMat = MakeMat("Studio Team Glow", Color.white, 0f, .2f, new Color(1.4f, 1.4f, 1.4f));
        trimMat = MakeMat("Studio Metal Trim", new Color(.34f, .38f, .44f, 1f), .62f, .54f);
        var ceilingLed = MakeMat("Studio Softbox", new Color(.94f, .96f, 1f, 1f), 0f, .2f, new Color(2.4f, 2.55f, 2.75f));

        // Architectural Studio Envelope
        MakeBox(stageRoot, "Floor", new Vector3(0f, -.12f, 0f), new Vector3(22f, .24f, 22f), floorMat);
        MakeBox(stageRoot, "Rear Wall", new Vector3(0f, 3.0f, -5.6f), new Vector3(22f, 6.4f, .25f), wallMat);
        MakeBox(stageRoot, "Rear Accent Panel", new Vector3(0f, 2.4f, -5.38f), new Vector3(14f, 3.4f, .14f), backPanelMat);
        MakeBox(stageRoot, "Left Wall", new Vector3(-7.2f, 3.0f, 0f), new Vector3(.25f, 6.4f, 18f), wallMat);
        MakeBox(stageRoot, "Right Wall", new Vector3(7.2f, 3.0f, 0f), new Vector3(.25f, 6.4f, 18f), wallMat);
        MakeBox(stageRoot, "Ceiling", new Vector3(0f, 5.4f, 0f), new Vector3(20f, .2f, 18f), wallMat);

        // Sleek Illuminated Studio Arches & Wall Accent Strips (matches F1M24 garage & launch bay!)
        MakeBox(stageRoot, "Top Team Strip", new Vector3(0f, 3.85f, -5.25f), new Vector3(13.6f, .22f, .08f), glowStripMat);
        MakeBox(stageRoot, "Mid Team Strip", new Vector3(0f, 1.65f, -5.25f), new Vector3(13.6f, .09f, .08f), glowStripMat);
        MakeBox(stageRoot, "Floor Guide Left", new Vector3(-1.55f, .004f, 0f), new Vector3(.07f, .008f, 6.8f), glowStripMat);
        MakeBox(stageRoot, "Floor Guide Right", new Vector3(1.55f, .004f, 0f), new Vector3(.07f, .008f, 6.8f), glowStripMat);
        MakeBox(stageRoot, "Floor Guide Front", new Vector3(0f, .004f, 3.4f), new Vector3(3.17f, .008f, .07f), trimMat);

        for (int i = 0; i < 5; i++) {
            float z = -4.2f + i * 2.1f;
            MakeBox(stageRoot, "Overhead LED " + i, new Vector3(0f, 5.18f, z), new Vector3(8.5f, .08f, .24f), ceilingLed);
        }
        for (int i = 0; i < 3; i++) {
            float x = -3.6f + i * 3.6f;
            MakeBox(stageRoot, "Wall Pillar " + i, new Vector3(x, 2.7f, -5.20f), new Vector3(.22f, 5.4f, .22f), trimMat);
        }

        // Real 3D Pit Equipment Props (from pit_equipment.glb)
        try {
            trolleyProp = PitVisualArt.Spawn("pit_equipment", stageRoot, "tyre_trolley");
            trolleyProp.transform.localPosition = new Vector3(-3.2f, 0f, -2.5f);
            trolleyProp.transform.localRotation = Quaternion.Euler(0f, 26f, 0f);
            SetLayerRecursive(trolleyProp.transform);
            propObjects.Add(trolleyProp);

            cartProp = PitVisualArt.Spawn("pit_equipment", stageRoot, "garage_cart");
            cartProp.transform.localPosition = new Vector3(3.35f, 0f, -2.85f);
            cartProp.transform.localRotation = Quaternion.Euler(0f, -22f, 0f);
            SetLayerRecursive(cartProp.transform);
            propObjects.Add(cartProp);
        } catch (Exception) {
            // Gracefully continue if equipment asset unavailable in headless editor test
        }

        // Two Real Articulated 3D Characters in Full Race Suits & Visored F1 Helmets
        try {
            actorA = new PitMechanicRig(stageRoot, false);
            SetLayerRecursive(actorA.root);
            actorB = new PitMechanicRig(stageRoot, false);
            SetLayerRecursive(actorB.root);
        } catch (Exception) {
            actorA = actorB = null;
        }

        // Balanced Multi-Point Studio Lighting (isolated strictly to Layer 28)
        keyLight = MakeSpot(stageRoot, "Key Light", new Vector3(3.8f, 4.7f, 4.6f), new Vector3(0f, .7f, .4f), 4.4f, new Color(.97f, .98f, 1f), 20f, 92f);
        fillLight = MakeSpot(stageRoot, "Fill Light", new Vector3(-4.2f, 3.8f, 3.6f), new Vector3(0f, .7f, .2f), 2.9f, new Color(.84f, .90f, 1f), 18f, 96f);
        rimLight = MakeSpot(stageRoot, "Rim Light", new Vector3(0.4f, 4.5f, -4.4f), new Vector3(0f, .9f, .6f), 4.6f, new Color(1f, .92f, .86f), 18f, 88f);
        accentLight = MakeSpot(stageRoot, "Team Accent Light", new Vector3(0f, 3.8f, -2.0f), new Vector3(0f, 1.8f, -5.2f), 3.6f, primaryCol, 14f, 110f);

        var dGo = new GameObject("Studio Overhead Fill");
        dGo.transform.SetParent(stageRoot, false);
        dGo.transform.rotation = Quaternion.Euler(58f, 24f, 0f);
        dirLight = dGo.AddComponent<Light>();
        dirLight.type = LightType.Directional;
        dirLight.intensity = .85f;
        dirLight.color = new Color(.90f, .93f, 1f);
        dirLight.cullingMask = 1 << Layer;
        dirLight.shadows = LightShadows.None;

        // Dedicated Off-Screen Studio Camera + RenderTexture
        var camGo = new GameObject("Studio Showcase Camera");
        camGo.transform.SetParent(stageRoot, false);
        studioCam = camGo.AddComponent<Camera>();
        studioCam.cullingMask = 1 << Layer;
        studioCam.clearFlags = CameraClearFlags.SolidColor;
        studioCam.backgroundColor = new Color(.08f, .10f, .14f, 1f);
        studioCam.fieldOfView = 38f;
        studioCam.nearClipPlane = .10f;
        studioCam.farClipPlane = 32f;
        studioCam.allowHDR = false;
        studioCam.enabled = false;

        Texture = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32) {
            name = "Studio Showcase RT",
            antiAliasing = 2
        };
        if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null) {
            Texture.Create();
            studioCam.targetTexture = Texture;
        }
    }

    static void SetLayerRecursive(Transform root) {
        if (!root) return;
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
    }

    public void RotateBy(float degrees) {
        targetYaw += degrees;
    }

    public void Configure(
        StudioMode newMode,
        string teamId,
        Color primary,
        Color secondary,
        Color accent,
        int driverNum1,
        int driverNum2,
        bool customPaint = false,
        int compound = 0,
        int subView = 0) {
        EnsureBuilt();

        bool modeChanged = mode != newMode || subMode != subView;
        mode = newMode;
        subMode = subView;
        primaryCol = primary;
        secondaryCol = secondary;
        accentCol = accent;
        if (modeChanged) { userYaw = 0f; targetYaw = 0f; }

        // 1. Load or Reuse the Team's Real 3D F1 Chassis
        string wantedModel = ChassisCatalog.ForTeam(teamId);
        if (carRig == null || currentModelKey != wantedModel) {
            if (carRig != null) DisposeObj(carRig.root.gameObject);
            carRig = null;
            currentModelKey = wantedModel;
            var prefab = Resources.Load<GameObject>("Gridforge/" + wantedModel);
            if (prefab) {
                carRig = new VehicleRig(prefab, turntableRoot, "Showcase Car " + wantedModel, wantedModel);
                carRig.root.localPosition = new Vector3(0f, -carRig.groundBind + .012f, 0f);
                carRig.SetAero(0f);
                for (int k = 0; k < 4; k++) carRig.SetWheelPose(k, 0f, 0f, 0f);
                SetLayerRecursive(carRig.root);
            }
        }

        if (carRig != null) {
            if (customPaint) carRig.PaintCustom(primary, secondary, accent, Math.Max(1, driverNum1), teamId);
            else carRig.Paint(primary, teamId, Math.Max(1, driverNum1));
            carRig.SetCompound(Mathf.Clamp(compound, 0, 4));
            SetLayerRecursive(carRig.root);
        }

        // 2. Paint 3D Characters (Full Race Suit + Visored Helmet) & Pit Props in Team Colors
        Color suitPrimary = customPaint ? secondary : Color.Lerp(primary, new Color(.14f, .16f, .21f, 1f), .22f);
        Color suitAccentA = customPaint ? primary : accent;
        Color suitAccentB = customPaint ? accent : PitVisualArt.Accent(primary, driverNum2);
        if (actorA != null) PitVisualArt.Paint(actorA.root, suitPrimary, suitAccentA);
        if (actorB != null) PitVisualArt.Paint(actorB.root, suitPrimary, suitAccentB);
        if (trolleyProp) PitVisualArt.Paint(trolleyProp.transform, primary, Color.white);
        if (cartProp) PitVisualArt.Paint(cartProp.transform, primary, Color.white);

        // 3. Tune Studio Architecture Palette & Mood to Match Each F1M24 Screen 1:1
        ApplyStudioPalette(primary, accent);
        LayoutStage();
        PoseScene(clock);
        RenderNow();
    }

    void ApplyStudioPalette(Color primary, Color accent) {
        Color glowCol = Color.Lerp(primary, Color.white, .22f);
        if (mode == StudioMode.CreateBranding) {
            // Sleek dark glossy futuristic launch hall with glowing neon arches (Exact Batch 1 image_8!)
            floorMat.color = new Color(.08f, .09f, .12f, 1f);
            wallMat.color = new Color(.06f, .07f, .10f, 1f);
            backPanelMat.color = new Color(.04f, .06f, .09f, 1f);
            studioCam.backgroundColor = new Color(.04f, .05f, .08f, 1f);
            glowStripMat.color = glowCol;
            glowStripMat.SetColor("_EmissionColor", glowCol * 2.2f);
            accentLight.color = glowCol;
            accentLight.intensity = 4.6f;
            keyLight.intensity = 4.6f;
            dirLight.intensity = .78f;
        } else if (mode == StudioMode.CreatePrincipal) {
            // Bold team-accented backlit portrait backdrop (Exact Batch 1 image_10!)
            floorMat.color = new Color(.07f, .08f, .11f, 1f);
            wallMat.color = Color.Lerp(primary, new Color(.06f, .08f, .10f, 1f), .45f);
            backPanelMat.color = Color.Lerp(primary, Color.white, .10f);
            studioCam.backgroundColor = Color.Lerp(primary, new Color(.05f, .07f, .10f, 1f), .55f);
            glowStripMat.color = Color.Lerp(primary, accent, .5f);
            glowStripMat.SetColor("_EmissionColor", Color.Lerp(primary, accent, .5f) * 2.5f);
            accentLight.color = primary;
            accentLight.intensity = 5.5f;
            keyLight.intensity = 4.2f;
            dirLight.intensity = .85f;
        } else {
            // Bright architectural modern F1M24 garage showroom (Choose Team, HQ Garage, Race Prep!)
            floorMat.color = new Color(.36f, .39f, .44f, 1f);
            wallMat.color = new Color(.22f, .25f, .30f, 1f);
            backPanelMat.color = new Color(.14f, .17f, .22f, 1f);
            studioCam.backgroundColor = new Color(.24f, .27f, .33f, 1f);
            glowStripMat.color = glowCol;
            glowStripMat.SetColor("_EmissionColor", glowCol * 1.9f);
            accentLight.color = glowCol;
            accentLight.intensity = 3.8f;
            keyLight.intensity = 4.8f;
            dirLight.intensity = 1.15f;
        }
    }

    void LayoutStage() {
        bool showProps = mode != StudioMode.CreatePrincipal;
        if (trolleyProp) trolleyProp.SetActive(showProps);
        if (cartProp) cartProp.SetActive(showProps);

        if (carRig != null) {
            carRig.root.gameObject.SetActive(mode != StudioMode.CreatePrincipal);
            turntableRoot.localPosition = Vector3.zero;
        }

        if (actorA == null || actorB == null) return;

        if (mode == StudioMode.ChooseTeam) {
            actorA.root.gameObject.SetActive(true);
            actorB.root.gameObject.SetActive(true);
            if (subMode == 2) {
                // Drivers Sub-Tab: Both drivers heroically front-and-center in front of the car!
                actorA.root.localPosition = new Vector3(-.68f, 0f, 2.35f);
                actorA.root.localRotation = Quaternion.Euler(0f, 14f, 0f);
                actorB.root.localPosition = new Vector3(.74f, 0f, 2.25f);
                actorB.root.localRotation = Quaternion.Euler(0f, -14f, 0f);
            } else {
                // Team Overview / Car / Info: Driver 1 standing beside front-right, Driver 2 near rear-left
                actorA.root.localPosition = new Vector3(1.62f, 0f, .85f);
                actorA.root.localRotation = Quaternion.Euler(0f, 28f, 0f);
                actorB.root.localPosition = new Vector3(-1.72f, 0f, -.80f);
                actorB.root.localRotation = Quaternion.Euler(0f, -26f, 0f);
            }
        } else if (mode == StudioMode.CreateBranding) {
            // Exact Batch 1 image_8: Car center-right flanked closely by 2 helmeted drivers in race suits!
            actorA.root.gameObject.SetActive(true);
            actorB.root.gameObject.SetActive(true);
            actorA.root.localPosition = new Vector3(-1.12f, 0f, 1.92f);
            actorA.root.localRotation = Quaternion.Euler(0f, 14f, 0f);
            actorB.root.localPosition = new Vector3(1.62f, 0f, 1.66f);
            actorB.root.localRotation = Quaternion.Euler(0f, -18f, 0f);
        } else if (mode == StudioMode.CreatePrincipal) {
            // Exact Batch 1 image_10: Single hero 3D character center-right against lit studio wall!
            actorA.root.gameObject.SetActive(true);
            actorB.root.gameObject.SetActive(false);
            actorA.root.localPosition = new Vector3(.22f, 0f, 1.80f);
            actorA.root.localRotation = Quaternion.Euler(0f, 12f, 0f);
        } else if (mode == StudioMode.HqGarage) {
            actorA.root.gameObject.SetActive(true);
            actorB.root.gameObject.SetActive(true);
            if (subMode == 1) {
                // Drivers HQ focus
                actorA.root.localPosition = new Vector3(-.55f, 0f, 2.35f);
                actorA.root.localRotation = Quaternion.Euler(0f, 16f, 0f);
                actorB.root.localPosition = new Vector3(.85f, 0f, 2.25f);
                actorB.root.localRotation = Quaternion.Euler(0f, -18f, 0f);
            } else {
                actorA.root.localPosition = new Vector3(1.78f, 0f, .65f);
                actorA.root.localRotation = Quaternion.Euler(0f, -68f, 0f);
                actorB.root.localPosition = new Vector3(-1.82f, 0f, -.95f);
                actorB.root.localRotation = Quaternion.Euler(0f, 64f, 0f);
            }
        } else {
            // RacePrep pit garage: 2 crew members flanking the car actively
            actorA.root.gameObject.SetActive(true);
            actorB.root.gameObject.SetActive(true);
            actorA.root.localPosition = new Vector3(1.72f, 0f, .80f);
            actorA.root.localRotation = Quaternion.Euler(0f, -90f, 0f);
            actorB.root.localPosition = new Vector3(-1.72f, 0f, -.65f);
            actorB.root.localRotation = Quaternion.Euler(0f, 90f, 0f);
        }
    }

    static void PoseHeroStanding(PitMechanicRig rig, float t, float seed, bool handsWide = false) {
        if (rig == null) return;
        float breath = Mathf.Sin(t * 1.9f + seed);
        float sway = Mathf.Sin(t * .85f + seed * 1.7f);
        float look = Mathf.Sin(t * .65f + seed * 2.3f);

        rig.hips.localPosition = new Vector3(sway * .012f, .868f + breath * .005f, 0f);
        rig.hips.localRotation = Quaternion.Euler(0f, sway * 2.2f, sway * .8f);
        rig.thighL.localRotation = Quaternion.Euler(-2f, 0f, -4.5f);
        rig.thighR.localRotation = Quaternion.Euler(2f, 0f, 4.5f);
        rig.shinL.localRotation = Quaternion.Euler(3f, 0f, 0f);
        rig.shinR.localRotation = Quaternion.Euler(3f, 0f, 0f);

        float armOut = handsWide ? 24f : 11f;
        rig.upperL.localRotation = Quaternion.Euler(-6f + breath * 1.6f, 0f, armOut + breath * 1.2f);
        rig.upperR.localRotation = Quaternion.Euler(-8f - breath * 1.4f, 0f, -armOut - breath * 1.2f);
        rig.elbowL.localRotation = Quaternion.Euler(handsWide ? -10f : -18f, 0f, 0f);
        rig.elbowR.localRotation = Quaternion.Euler(handsWide ? -10f : -22f, 0f, 0f);
        rig.head.localRotation = Quaternion.Euler(1.5f * breath, look * 9f, sway * 1.5f);
    }

    void PoseScene(float t) {
        userYaw = Mathf.Lerp(userYaw, targetYaw, Math.Min(1f, Time.unscaledDeltaTime * 7f));

        // Subtle live car turntable angle, aero DRS flap showcase, and steering micro-pose
        if (carRig != null && carRig.root.gameObject.activeSelf) {
            float baseYaw = mode == StudioMode.CreateBranding ? 26f : mode == StudioMode.ChooseTeam ? 20f : mode == StudioMode.HqGarage ? -22f : 14f;
            float gentleDrift = mode == StudioMode.ChooseTeam ? Mathf.Sin(t * .26f) * 7f : 0f;
            turntableRoot.localRotation = Quaternion.Euler(0f, baseYaw + userYaw + gentleDrift, 0f);

            // Periodic smooth DRS rear-wing showcase animation
            float drsWave = Mathf.Clamp01((Mathf.Sin(t * .65f) - .45f) * 2.2f);
            carRig.SetAero(drsWave);
            float steerWave = Mathf.Sin(t * .45f) * 3.5f;
            for (int k = 0; k < 4; k++) carRig.SetWheelPose(k, k < 2 ? steerWave : 0f, 0f, 0f);
            carRig.SetDriverLook(steerWave * .8f, 0f);
        }

        // Smooth real-time character animations
        if (mode == StudioMode.RacePrep) {
            if (actorA != null) actorA.Pose(.18f + .06f * Mathf.Sin(t * 1.3f), t * .7f, Vector3.zero, false);
            if (actorB != null) actorB.Pose(.08f, t * .6f + 1.4f, Vector3.zero, false);
        } else if (mode == StudioMode.CreatePrincipal) {
            PoseHeroStanding(actorA, t, .4f, true);
        } else {
            PoseHeroStanding(actorA, t, .2f, false);
            PoseHeroStanding(actorB, t, 2.1f, false);
        }

        // Camera Framing (shifted optically left so 3D Car & Characters sit cleanly in the open right half!)
        Vector3 camPos, lookAt;
        float fov = 38f;
        float sweep = Mathf.Sin(t * .24f);

        if (mode == StudioMode.ChooseTeam) {
            if (subMode == 1) {
                // Car Performance tab: dramatic low 3/4 aero close-up
                camPos = new Vector3(2.85f + sweep * .45f, 1.12f, 3.65f + Mathf.Cos(t * .24f) * .35f);
                lookAt = new Vector3(-.55f, .62f, .25f);
                fov = 36f;
            } else if (subMode == 2) {
                // Drivers tab: hero medium shot of BOTH 3D drivers with the car right behind them
                camPos = new Vector3(.15f + sweep * .25f, 1.38f, 5.15f);
                lookAt = new Vector3(-.55f, 1.05f, 1.85f);
                fov = 38f;
            } else {
                // Overview / Info: classic sweeping F1M24 Choose Team 3/4 showroom pan
                camPos = new Vector3(3.15f + sweep * .65f, 1.48f + Mathf.Sin(t * .18f) * .12f, 4.75f);
                lookAt = new Vector3(-.68f, .76f, .35f);
                fov = 39f;
            }
        } else if (mode == StudioMode.CreateBranding) {
            // Exact Batch 1 image_8 framing: 2 standing drivers + custom car filling the right 62%!
            camPos = new Vector3(.55f + sweep * .22f, 1.44f, 5.55f);
            lookAt = new Vector3(-.72f, .86f, .72f);
            fov = 38f;
        } else if (mode == StudioMode.CreatePrincipal) {
            // Exact Batch 1 image_10 framing: hero waist-up 3D character on right side!
            camPos = new Vector3(.18f + sweep * .08f, 1.36f, 3.72f);
            lookAt = new Vector3(-.36f, 1.18f, 1.80f);
            fov = 34f;
        } else if (mode == StudioMode.HqGarage) {
            if (subMode == 1) {
                camPos = new Vector3(.30f + sweep * .25f, 1.40f, 5.20f);
                lookAt = new Vector3(-.45f, 1.02f, 1.75f);
                fov = 39f;
            } else {
                camPos = new Vector3(3.35f + sweep * .55f, 1.72f, 5.10f);
                lookAt = new Vector3(-.62f, .74f, .10f);
                fov = 40f;
            }
        } else {
            // RacePrep: pit box inspection view
            camPos = new Vector3(2.95f + sweep * .35f, 1.82f, 5.45f);
            lookAt = new Vector3(-.30f, .76f, .10f);
            fov = 42f;
        }

        studioCam.transform.position = stageRoot.TransformPoint(camPos);
        studioCam.transform.LookAt(stageRoot.TransformPoint(lookAt));
        studioCam.fieldOfView = fov;
    }

    public void RenderNow() {
        if (!studioCam || !Texture || !Texture.IsCreated()) return;
        studioCam.Render();
    }

    void LateUpdate() {
        if (!built || !studioCam || !Texture || !Texture.IsCreated()) return;
        clock += Math.Min(Time.unscaledDeltaTime, .08f);
        PoseScene(clock);
        studioCam.Render();
    }

    void OnDestroy() {
        if (studioCam) studioCam.targetTexture = null;
        if (Texture) {
            Texture.Release();
            DisposeObj(Texture);
            Texture = null;
        }
        foreach (var m in ownedMaterials) if (m) DisposeObj(m);
        ownedMaterials.Clear();
    }
}
}
