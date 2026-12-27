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

/// <summary>Glitch-free live 3D showroom & character showcase powered by the game's
/// rigged 3D F1 car chassis (VehicleRig), high-detail athletic 3D showroom drivers
/// (studio_driver), and pit garage equipment (pit_equipment).</summary>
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
    readonly Dictionary<string, VehicleRig> rigCache = new Dictionary<string, VehicleRig>();
    GameObject customCarObj;
    string currentOverrideKey = "";
    readonly Dictionary<string, GameObject> overrideCache = new Dictionary<string, GameObject>();
    ShowroomDriverRig driverA, driverB, portraitRig;
    Camera portraitCam;
    RenderTexture portraitRt;
    readonly Dictionary<string, Texture2D> portraitCache = new Dictionary<string, Texture2D>();
    PitMechanicRig actorA, actorB;
    GameObject trolleyProp, cartProp;

    StudioMode mode = StudioMode.ChooseTeam;
    int subMode;
    float clock, userYaw, targetYaw, nextRenderTime;
    int qualityLevel = 1;
    Color primaryCol = new Color(.92f, .47f, .05f, 1f);
    Color secondaryCol = new Color(.10f, .12f, .16f, 1f);
    Color accentCol = new Color(.95f, .96f, .98f, 1f);
    bool built, hasRenderedOnce, dirtyRender;

    static void DisposeObj(UnityEngine.Object o) {
        if (!o) return;
        if (Application.isPlaying) Destroy(o);
        else DestroyImmediate(o);
    }

    Material MakeMat(string name, Color c, float metallic = 0f, float smooth = .35f, Color? emission = null) {
        var shader = Shader.Find("Standard");
        if (!shader) {
            var src = Resources.Load<Material>("Gridforge/RoadMaterial");
            shader = src ? src.shader : Shader.Find("Mobile/Diffuse");
        }
        var m = new Material(shader) { name = name, color = c };
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", null);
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
        // Close to origin (isolated on Layer 28) to avoid mobile fp32 vertex/depth jitter glitching!
        transform.position = new Vector3(280f, -160f, 0f);

        stageRoot = new GameObject("Studio Stage").transform;
        stageRoot.SetParent(transform, false);
        stageRoot.gameObject.layer = Layer;

        turntableRoot = new GameObject("Turntable").transform;
        turntableRoot.SetParent(stageRoot, false);
        turntableRoot.gameObject.layer = Layer;

        // Shared Studio Materials (tinted dynamically per mode & selected team)
        floorMat = MakeMat("Studio Floor", new Color(.22f, .24f, .28f, 1f), .24f, .64f);
        wallMat = MakeMat("Studio Wall", new Color(.14f, .16f, .21f, 1f), .10f, .32f);
        backPanelMat = MakeMat("Studio Back Panel", new Color(.10f, .12f, .17f, 1f), .14f, .40f);
        glowStripMat = MakeMat("Studio Team Glow", Color.white, 0f, .2f, new Color(1.4f, 1.4f, 1.4f));
        trimMat = MakeMat("Studio Metal Trim", new Color(.34f, .38f, .44f, 1f), .60f, .52f);
        var ceilingLed = MakeMat("Studio Softbox", new Color(.94f, .96f, 1f, 1f), 0f, .2f, new Color(2.2f, 2.35f, 2.55f));

        // Architectural Studio Envelope (strictly non-overlapping offsets to prevent Z-fighting)
        MakeBox(stageRoot, "Floor", new Vector3(0f, -.15f, 0f), new Vector3(22f, .30f, 22f), floorMat);
        MakeBox(stageRoot, "Rear Wall", new Vector3(0f, 3.0f, -5.80f), new Vector3(22f, 6.4f, .24f), wallMat);
        MakeBox(stageRoot, "Rear Accent Panel", new Vector3(0f, 2.4f, -5.52f), new Vector3(14f, 3.4f, .14f), backPanelMat);
        MakeBox(stageRoot, "Left Wall", new Vector3(-7.4f, 3.0f, 0f), new Vector3(.24f, 6.4f, 18f), wallMat);
        MakeBox(stageRoot, "Right Wall", new Vector3(7.4f, 3.0f, 0f), new Vector3(.24f, 6.4f, 18f), wallMat);
        MakeBox(stageRoot, "Ceiling", new Vector3(0f, 5.5f, 0f), new Vector3(20f, .20f, 18f), wallMat);

        // Sleek Illuminated Studio Arches & Wall Accent Strips (cleanly offset from walls/floor)
        MakeBox(stageRoot, "Top Team Strip", new Vector3(0f, 3.85f, -5.32f), new Vector3(13.6f, .18f, .06f), glowStripMat);
        MakeBox(stageRoot, "Mid Team Strip", new Vector3(0f, 1.65f, -5.32f), new Vector3(13.6f, .08f, .06f), glowStripMat);
        MakeBox(stageRoot, "Floor Guide Left", new Vector3(-1.62f, .016f, 0f), new Vector3(.06f, .012f, 6.8f), glowStripMat);
        MakeBox(stageRoot, "Floor Guide Right", new Vector3(1.62f, .016f, 0f), new Vector3(.06f, .012f, 6.8f), glowStripMat);
        MakeBox(stageRoot, "Floor Guide Front", new Vector3(0f, .016f, 3.45f), new Vector3(3.16f, .012f, .06f), trimMat);

        for (int i = 0; i < 5; i++) {
            float z = -4.2f + i * 2.1f;
            MakeBox(stageRoot, "Overhead LED " + i, new Vector3(0f, 5.26f, z), new Vector3(8.5f, .07f, .24f), ceilingLed);
        }
        for (int i = 0; i < 3; i++) {
            float x = -3.6f + i * 3.6f;
            MakeBox(stageRoot, "Wall Pillar " + i, new Vector3(x, 2.7f, -5.12f), new Vector3(.20f, 5.4f, .20f), trimMat);
        }

        // Real 3D Pit Equipment Props (from pit_equipment.glb)
        try {
            trolleyProp = PitVisualArt.Spawn("pit_equipment", stageRoot, "tyre_trolley");
            trolleyProp.transform.localPosition = new Vector3(-3.35f, 0f, -2.55f);
            trolleyProp.transform.localRotation = Quaternion.Euler(0f, 26f, 0f);
            SetLayerRecursive(trolleyProp.transform);
            propObjects.Add(trolleyProp);

            cartProp = PitVisualArt.Spawn("pit_equipment", stageRoot, "garage_cart");
            cartProp.transform.localPosition = new Vector3(3.45f, 0f, -2.85f);
            cartProp.transform.localRotation = Quaternion.Euler(0f, -22f, 0f);
            SetLayerRecursive(cartProp.transform);
            propObjects.Add(cartProp);
        } catch (Exception) {
            // Gracefully continue if equipment asset unavailable in headless editor test
        }

        // Realistic Rigged & Animated 3D Standing F1 Drivers (driver_rpm.glb with skeletal motion)
        try {
            driverA = new ShowroomDriverRig(stageRoot, "Showroom Driver 1");
            SetLayerRecursive(driverA.root.transform);
            driverB = new ShowroomDriverRig(stageRoot, "Showroom Driver 2");
            SetLayerRecursive(driverB.root.transform);
            portraitRig = new ShowroomDriverRig(stageRoot, "Portrait Driver Booth");
            portraitRig.root.transform.localPosition = new Vector3(18f, 0f, 0f);
            portraitRig.root.transform.localRotation = Quaternion.Euler(0f, 168f, 0f);
            SetLayerRecursive(portraitRig.root.transform);
            portraitRig.root.SetActive(false);

            var pCamGo = new GameObject("Portrait Studio Camera");
            pCamGo.transform.SetParent(stageRoot, false);
            pCamGo.transform.localPosition = new Vector3(18.08f, 1.66f, -0.78f);
            pCamGo.transform.LookAt(stageRoot.TransformPoint(new Vector3(18f, 1.63f, 0f)));
            portraitCam = pCamGo.AddComponent<Camera>();
            portraitCam.cullingMask = 1 << Layer;
            portraitCam.clearFlags = CameraClearFlags.SolidColor;
            portraitCam.backgroundColor = new Color(.12f, .14f, .20f, 1f);
            portraitCam.fieldOfView = 30f;
            portraitCam.nearClipPlane = .15f;
            portraitCam.farClipPlane = 4f;
            portraitCam.allowHDR = false;
            portraitCam.allowMSAA = false;
            portraitCam.enabled = false;

            MakeSpot(stageRoot, "Portrait Key", new Vector3(18.9f, 2.2f, -1.2f), new Vector3(18f, 1.65f, 0f), 4.2f, Color.white, 6f, 65f);
            MakeSpot(stageRoot, "Portrait Rim", new Vector3(17.1f, 2.1f, .9f), new Vector3(18f, 1.65f, 0f), 3.4f, new Color(.85f, .92f, 1f), 6f, 65f);

            portraitRt = new RenderTexture(160, 160, 16, RenderTextureFormat.ARGB32) {
                name = "Driver Portrait RT",
                antiAliasing = 1
            };
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null) {
                portraitRt.Create();
                portraitCam.targetTexture = portraitRt;
            }
        } catch (Exception) {
            driverA = driverB = portraitRig = null;
        }

        // Articulated Pit Crew / Fallback Showroom Drivers (used in RacePrep or if driver_figure unavailable)
        try {
            actorA = new PitMechanicRig(stageRoot, false, "studio_driver");
            SetLayerRecursive(actorA.root);
            actorB = new PitMechanicRig(stageRoot, false, "studio_driver");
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
        dirLight.intensity = .90f;
        dirLight.color = new Color(.92f, .94f, 1f);
        dirLight.cullingMask = 1 << Layer;
        dirLight.shadows = LightShadows.None;

        // Dedicated Off-Screen Studio Camera + Crisp 16:9 RenderTexture (tight clip planes eliminate Z-fighting)
        var camGo = new GameObject("Studio Showcase Camera");
        camGo.transform.SetParent(stageRoot, false);
        studioCam = camGo.AddComponent<Camera>();
        studioCam.cullingMask = 1 << Layer;
        studioCam.clearFlags = CameraClearFlags.SolidColor;
        studioCam.backgroundColor = new Color(.08f, .10f, .14f, 1f);
        studioCam.fieldOfView = 38f;
        studioCam.nearClipPlane = .35f;
        studioCam.farClipPlane = 26f;
        studioCam.allowHDR = false;
        studioCam.allowMSAA = false;
        studioCam.enabled = false;

        ApplyQuality(PlayerPrefs.GetInt("quality", 1));
    }

    static void SetLayerRecursive(Transform root) {
        if (!root) return;
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
    }

    public void RotateBy(float degrees) {
        targetYaw += degrees;
    }

    public static string ResolveDriveVehicle(string tid) {
        if (string.IsNullOrEmpty(tid)) return null;
        if (tid == "team-mercedes") return "f1_w17_drive";
        if (tid == "team-cadillac") return "f1_cadillac_drive";
        if (tid == "team-aston-martin") return "f1_amr26_drive";
        if (tid == "team-audi") return "f1_r26_drive";
        if (tid == "team-mclaren") return "f1_mcl40_drive";
        if (tid == "team-red-bull-racing" || tid == "team-red-bull") return "f1_rb22_drive";
        if (tid.StartsWith("f2-")) return "f2_2024";
        if (tid.StartsWith("wec-gt3-")) {
            if (tid.Contains("mclarren")) return "wec_720s_gt3";
            if (tid.Contains("ferrar")) return "wec_296_gt3";
            if (tid.Contains("porsche")) return "wec_911_gt3";
            if (tid.Contains("bmw")) return "wec_m4_gt3";
            return "safety_car_amg";
        }
        if (tid.StartsWith("wec-")) {
            if (tid.Contains("ferrar")) return "wec_499p_lmdh";
            if (tid.Contains("bmw") || tid.Contains("porscha") || tid.Contains("cadilac") || tid.Contains("alpyne")) return "wec_bmw_lmdh";
            return "wec_sc63_lmdh";
        }
        return null;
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
        int subView = 0,
        string vehicleOverride = null) {
        EnsureBuilt();

        bool modeChanged = mode != newMode || subMode != subView;
        mode = newMode;
        subMode = subView;
        primaryCol = primary;
        secondaryCol = secondary;
        accentCol = accent;
        if (modeChanged) { userYaw = 0f; targetYaw = 0f; }

        // 1. Load or Reuse Cached Custom Vehicle Override or Team's Real 3D F1 Chassis (zero destroy/reload hitch!)
        // Always reset turntableRoot rotation before measuring world-space Renderer.bounds!
        turntableRoot.localRotation = Quaternion.identity;
        string effectiveOverride = vehicleOverride;
        if (string.IsNullOrEmpty(effectiveOverride) && !customPaint) {
            effectiveOverride = ResolveDriveVehicle(teamId);
        }
        bool useOverride = !string.IsNullOrEmpty(effectiveOverride);
        if (useOverride) {
            if (carRig != null) carRig.root.gameObject.SetActive(false);
            if (!customCarObj || currentOverrideKey != effectiveOverride) {
                if (customCarObj) customCarObj.SetActive(false);
                currentOverrideKey = effectiveOverride;
                if (!overrideCache.TryGetValue(effectiveOverride, out customCarObj) || !customCarObj) {
                    try {
                        var prefab = Resources.Load<GameObject>("Gridforge/" + effectiveOverride);
                        if (prefab) {
                            customCarObj = Instantiate(prefab, turntableRoot);
                            customCarObj.name = "Showcase Override " + effectiveOverride;
                            customCarObj.transform.localPosition = new Vector3(0f, .018f, 0f);
                            customCarObj.transform.localRotation = Quaternion.identity;
                            customCarObj.transform.localScale = Vector3.one;
                            bool isAmg = effectiveOverride == "safety_car_amg";
                            bool preNormalized = effectiveOverride != "wec_hypercar";
                            bool hasB = false; Bounds b = default;
                            foreach (var r in customCarObj.GetComponentsInChildren<Renderer>(true)) {
                                r.shadowCastingMode = ShadowCastingMode.Off;
                                r.receiveShadows = false;
                                string rn = (r.gameObject.name ?? "").ToLowerInvariant();
                                if (isAmg && (rn.Contains("beacon") || rn.Contains("lightbar") || rn.Contains("roof_light") || rn.Contains("siren"))) {
                                    r.gameObject.SetActive(false);
                                    continue;
                                }
                                if (!preNormalized) {
                                    if (!hasB) { b = r.bounds; hasB = true; } else b.Encapsulate(r.bounds);
                                }
                            }
                            if (!preNormalized && hasB) {
                                float maxLen = Math.Max(b.size.x, b.size.z);
                                float targetLen = (effectiveOverride.StartsWith("f1_") || effectiveOverride == "f2_2024") ? 5.35f : 4.75f;
                                if (maxLen > .001f && (maxLen < 3.6f || maxLen > 5.9f)) {
                                    float s = targetLen / maxLen;
                                    customCarObj.transform.localScale = Vector3.one * s;
                                    hasB = false;
                                    foreach (var r in customCarObj.GetComponentsInChildren<Renderer>(true)) {
                                        if (!r.gameObject.activeInHierarchy) continue;
                                        if (!hasB) { b = r.bounds; hasB = true; } else b.Encapsulate(r.bounds);
                                    }
                                }
                                var centerLocal = turntableRoot.InverseTransformPoint(b.center);
                                var minLocal = turntableRoot.InverseTransformPoint(b.min);
                                customCarObj.transform.localPosition = new Vector3(-centerLocal.x, -minLocal.y + .018f, -centerLocal.z);
                            }
                            if (effectiveOverride.StartsWith("f1_") || effectiveOverride == "f2_2024") {
                                var drvPrefab = Resources.Load<GameObject>("Gridforge/driver_f1_bell");
                                if (drvPrefab) {
                                    var drv = Instantiate(drvPrefab, customCarObj.transform);
                                    drv.name = "ShowcaseCockpitDriver";
                                    bool isF2 = effectiveOverride == "f2_2024";
                                    drv.transform.localPosition = isF2 ? new Vector3(0f, .14f, .16f) : new Vector3(0f, .10f, .08f);
                                    drv.transform.localRotation = Quaternion.identity;
                                    drv.transform.localScale = Vector3.one * (isF2 ? .86f : .88f);
                                    foreach (var dr in drv.GetComponentsInChildren<Renderer>(true)) {
                                        dr.shadowCastingMode = ShadowCastingMode.Off;
                                        dr.receiveShadows = false;
                                    }
                                }
                            }
                            SetLayerRecursive(customCarObj.transform);
                            overrideCache[effectiveOverride] = customCarObj;
                        }
                    } catch (Exception ex) {
                        Debug.LogWarning("StudioShowcase override load failed (" + effectiveOverride + "): " + ex.Message);
                    }
                }
            }
            if (customCarObj) {
                customCarObj.SetActive(mode != StudioMode.CreatePrincipal);
                // Preserve authentic real PBR textures on Drive models; only tint procedural/neutral models
                if (effectiveOverride == "wec_hypercar" || effectiveOverride == "safety_car_amg")
                    PaintCustomVehicle(customCarObj, primary, secondary, accent);
                SetLayerRecursive(customCarObj.transform);
            }
        } else {
            if (customCarObj) customCarObj.SetActive(false);
            string wantedModel = ChassisCatalog.ForTeam(teamId);
            if (carRig == null || currentModelKey != wantedModel) {
                if (carRig != null) carRig.root.gameObject.SetActive(false);
                currentModelKey = wantedModel;
                if (!rigCache.TryGetValue(wantedModel, out carRig) || carRig == null || !carRig.root) {
                    carRig = null;
                    try {
                        var prefab = Resources.Load<GameObject>("Gridforge/" + wantedModel);
                        if (prefab) {
                            carRig = new VehicleRig(prefab, turntableRoot, "Showcase Car " + wantedModel, wantedModel);
                            carRig.root.localPosition = new Vector3(0f, -carRig.groundBind + .018f, 0f);
                            carRig.SetAero(0f);
                            for (int k = 0; k < 4; k++) carRig.SetWheelPose(k, 0f, 0f, 0f);
                            SetLayerRecursive(carRig.root);
                            rigCache[wantedModel] = carRig;
                        }
                    } catch (Exception ex) {
                        Debug.LogWarning("StudioShowcase VehicleRig load failed (" + wantedModel + "): " + ex.Message);
                    }
                }
            }

            if (carRig != null) {
                carRig.root.gameObject.SetActive(mode != StudioMode.CreatePrincipal);
                try {
                    if (customPaint) carRig.PaintCustom(primary, secondary, accent, Math.Max(1, driverNum1), teamId);
                    else carRig.Paint(primary, teamId, Math.Max(1, driverNum1));
                    carRig.SetCompound(Mathf.Clamp(compound, 0, 4));
                } catch (Exception ex) {
                    Debug.LogWarning("StudioShowcase VehicleRig paint failed: " + ex.Message);
                }
                SetLayerRecursive(carRig.root);
            }
        }

        // 2. Paint Rigged 3D Showroom Drivers & Pit Props in Team Colors (no identical mustache, helmet variety!)
        Color suitPrimary = customPaint ? secondary : Color.Lerp(primary, new Color(.12f, .14f, .18f, 1f), .18f);
        Color suitAccentA = customPaint ? primary : accent;
        Color suitAccentB = customPaint ? accent : PitVisualArt.Accent(primary, driverNum2);
        if (driverA != null) { driverA.Paint(suitPrimary, secondary, suitAccentA, driverNum1, false); SetLayerRecursive(driverA.root.transform); }
        if (driverB != null) { driverB.Paint(suitPrimary, secondary, suitAccentB, driverNum2 + 7, true); SetLayerRecursive(driverB.root.transform); }
        if (actorA != null) PitVisualArt.Paint(actorA.root, suitPrimary, suitAccentA);
        if (actorB != null) PitVisualArt.Paint(actorB.root, suitPrimary, suitAccentB);
        if (trolleyProp) PitVisualArt.Paint(trolleyProp.transform, primary, Color.white);
        if (cartProp) PitVisualArt.Paint(cartProp.transform, primary, Color.white);

        // 3. Tune Studio Architecture Palette & Mood to Match Each F1M24 Screen 1:1
        ApplyStudioPalette(primary, accent);
        LayoutStage();
        PoseScene(clock);
        dirtyRender = true;
        if (!hasRenderedOnce) RenderNow();
    }

    /// <summary>Renders and caches a crisp 160x160 3D headshot portrait directly from the
    /// exact same 3D driver model (driver_rpm.glb) so every driver card matches 1:1.</summary>
    public Texture2D GetDriverPortrait(string cacheKey, Color primary, Color secondary, Color accent, int driverSeed, bool wearCap = false) {
        EnsureBuilt();
        if (portraitCache.TryGetValue(cacheKey, out var cached) && cached) return cached;
        if (portraitRig == null || !portraitCam || !portraitRt || !portraitRt.IsCreated()) return null;

        portraitRig.root.SetActive(true);
        portraitRig.Paint(primary, secondary, accent, driverSeed, wearCap);
        SetLayerRecursive(portraitRig.root.transform);
        portraitRig.Animate(.6f + (driverSeed % 5) * .35f, driverSeed * .7f, false);
        portraitCam.backgroundColor = Color.Lerp(primary, new Color(.08f, .10f, .15f, 1f), .68f);

        var prev = RenderTexture.active;
        portraitCam.Render();
        RenderTexture.active = portraitRt;
        var tex = new Texture2D(portraitRt.width, portraitRt.height, TextureFormat.RGBA32, false) {
            name = "DriverPortrait_" + cacheKey,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        tex.ReadPixels(new Rect(0, 0, portraitRt.width, portraitRt.height), 0, 0);
        tex.Apply(false, false);
        RenderTexture.active = prev;
        portraitRig.root.SetActive(false);

        portraitCache[cacheKey] = tex;
        return tex;
    }

    void ApplyStudioPalette(Color primary, Color accent) {
        Color glowCol = Color.Lerp(primary, Color.white, .22f);
        if (mode == StudioMode.CreateBranding) {
            floorMat.color = new Color(.08f, .09f, .12f, 1f);
            wallMat.color = new Color(.06f, .07f, .10f, 1f);
            backPanelMat.color = new Color(.04f, .06f, .09f, 1f);
            studioCam.backgroundColor = new Color(.04f, .05f, .08f, 1f);
            glowStripMat.color = glowCol;
            glowStripMat.SetColor("_EmissionColor", glowCol * 2.1f);
            accentLight.color = glowCol;
            accentLight.intensity = 4.6f;
            keyLight.intensity = 4.6f;
            dirLight.intensity = .82f;
        } else if (mode == StudioMode.CreatePrincipal) {
            floorMat.color = new Color(.07f, .08f, .11f, 1f);
            wallMat.color = Color.Lerp(primary, new Color(.06f, .08f, .10f, 1f), .45f);
            backPanelMat.color = Color.Lerp(primary, Color.white, .10f);
            studioCam.backgroundColor = Color.Lerp(primary, new Color(.05f, .07f, .10f, 1f), .55f);
            glowStripMat.color = Color.Lerp(primary, accent, .5f);
            glowStripMat.SetColor("_EmissionColor", Color.Lerp(primary, accent, .5f) * 2.4f);
            accentLight.color = primary;
            accentLight.intensity = 5.4f;
            keyLight.intensity = 4.2f;
            dirLight.intensity = .88f;
        } else {
            floorMat.color = new Color(.34f, .37f, .42f, 1f);
            wallMat.color = new Color(.21f, .24f, .29f, 1f);
            backPanelMat.color = new Color(.14f, .17f, .22f, 1f);
            studioCam.backgroundColor = new Color(.22f, .25f, .31f, 1f);
            glowStripMat.color = glowCol;
            glowStripMat.SetColor("_EmissionColor", glowCol * 1.8f);
            accentLight.color = glowCol;
            accentLight.intensity = 3.8f;
            keyLight.intensity = 4.8f;
            dirLight.intensity = 1.15f;
        }
    }

    Transform ActiveActorA => (mode == StudioMode.RacePrep || driverA == null) ? (actorA != null ? actorA.root : null) : driverA.root.transform;
    Transform ActiveActorB => (mode == StudioMode.RacePrep || driverB == null) ? (actorB != null ? actorB.root : null) : driverB.root.transform;

    Vector3 driverBasePosA, driverBasePosB;
    float driverBaseYawA, driverBaseYawB;

    static void PaintCustomVehicle(GameObject go, Color primary, Color secondary, Color accent) {
        if (!go) return;
        var mpb = new MaterialPropertyBlock();
        foreach (var r in go.GetComponentsInChildren<Renderer>(true)) {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) {
                var m = mats[i];
                if (!m) continue;
                string n = (m.name ?? "").ToLowerInvariant();
                Color? tint = null;
                if (n.Contains("paint_primary") || n.Contains("_ext") || n.Contains("body")) tint = primary;
                else if (n.Contains("paint_secondary")) tint = secondary;
                else if (n.Contains("paint_accent")) tint = accent;
                else if (n.Contains("wheel_metal")) tint = Color.Lerp(new Color(.82f, .84f, .88f, 1f), accent, .25f);
                if (!tint.HasValue) continue;
                r.GetPropertyBlock(mpb, i);
                mpb.SetColor("_Color", tint.Value);
                mpb.SetColor("_BaseColor", tint.Value);
                r.SetPropertyBlock(mpb, i);
            }
        }
    }

    void LayoutStage() {
        bool showProps = mode != StudioMode.CreatePrincipal;
        if (trolleyProp) trolleyProp.SetActive(showProps);
        if (cartProp) cartProp.SetActive(showProps);

        bool usingCustomCar = customCarObj && customCarObj.activeSelf;
        if (carRig != null) {
            carRig.root.gameObject.SetActive(!usingCustomCar && mode != StudioMode.CreatePrincipal);
            turntableRoot.localPosition = Vector3.zero;
        }
        if (customCarObj) {
            customCarObj.SetActive(usingCustomCar && mode != StudioMode.CreatePrincipal);
            turntableRoot.localPosition = Vector3.zero;
        }

        bool useCrew = mode == StudioMode.RacePrep || driverA == null || driverB == null;
        if (driverA != null) driverA.root.SetActive(!useCrew);
        if (driverB != null) driverB.root.SetActive(!useCrew);
        if (actorA != null) actorA.root.gameObject.SetActive(useCrew);
        if (actorB != null) actorB.root.gameObject.SetActive(useCrew);

        var a = ActiveActorA;
        var b = ActiveActorB;
        if (!a || !b) return;

        if (mode == StudioMode.ChooseTeam) {
            a.gameObject.SetActive(true);
            b.gameObject.SetActive(true);
            if (subMode == 2) {
                driverBasePosA = new Vector3(-.66f, 0f, 2.38f); driverBaseYawA = 14f;
                driverBasePosB = new Vector3(.72f, 0f, 2.28f); driverBaseYawB = -14f;
            } else {
                driverBasePosA = new Vector3(1.78f, 0f, 1.05f); driverBaseYawA = 24f;
                driverBasePosB = new Vector3(-1.82f, 0f, -.72f); driverBaseYawB = -22f;
            }
        } else if (mode == StudioMode.CreateBranding) {
            a.gameObject.SetActive(true);
            b.gameObject.SetActive(true);
            driverBasePosA = new Vector3(-1.26f, 0f, 2.02f); driverBaseYawA = 14f;
            driverBasePosB = new Vector3(1.68f, 0f, 1.72f); driverBaseYawB = -18f;
        } else if (mode == StudioMode.CreatePrincipal) {
            a.gameObject.SetActive(true);
            b.gameObject.SetActive(false);
            driverBasePosA = new Vector3(.22f, 0f, 1.80f); driverBaseYawA = 12f;
            driverBasePosB = Vector3.zero; driverBaseYawB = 0f;
        } else if (mode == StudioMode.HqGarage) {
            a.gameObject.SetActive(true);
            b.gameObject.SetActive(true);
            if (subMode == 1) {
                driverBasePosA = new Vector3(-.55f, 0f, 2.38f); driverBaseYawA = 16f;
                driverBasePosB = new Vector3(.85f, 0f, 2.28f); driverBaseYawB = -18f;
            } else {
                driverBasePosA = new Vector3(1.86f, 0f, .72f); driverBaseYawA = -32f;
                driverBasePosB = new Vector3(-1.88f, 0f, -.92f); driverBaseYawB = 32f;
            }
        } else {
            a.gameObject.SetActive(true);
            b.gameObject.SetActive(true);
            driverBasePosA = new Vector3(1.82f, 0f, .82f); driverBaseYawA = -86f;
            driverBasePosB = new Vector3(-1.82f, 0f, -.65f); driverBaseYawB = 86f;
        }

        a.localPosition = driverBasePosA;
        a.localRotation = Quaternion.Euler(0f, driverBaseYawA, 0f);
        if (useCrew) a.localScale = Vector3.one;
        b.localPosition = driverBasePosB;
        b.localRotation = Quaternion.Euler(0f, driverBaseYawB, 0f);
        if (useCrew) b.localScale = Vector3.one;
    }

    static void PoseHeroStanding(PitMechanicRig rig, float t, float seed, bool armsCrossed = false) {
        if (rig == null) return;
        float breath = Mathf.Sin(t * 1.6f + seed);
        float sway = Mathf.Sin(t * .75f + seed * 1.7f);
        float look = Mathf.Sin(t * .55f + seed * 2.3f);

        rig.hips.localPosition = new Vector3(sway * .008f, .940f + breath * .004f, 0f);
        rig.hips.localRotation = Quaternion.Euler(0f, sway * 1.8f, sway * .6f);
        rig.thighL.localRotation = Quaternion.Euler(-2.5f, 0f, -4.2f);
        rig.thighR.localRotation = Quaternion.Euler(2.5f, 0f, 4.2f);
        rig.shinL.localRotation = Quaternion.Euler(3.0f, 0f, 0f);
        rig.shinR.localRotation = Quaternion.Euler(2.5f, 0f, 0f);

        if (armsCrossed) {
            rig.upperL.localRotation = Quaternion.Euler(-26f + breath * 1.0f, 22f, 16f);
            rig.upperR.localRotation = Quaternion.Euler(-28f - breath * 1.0f, -22f, -16f);
            rig.elbowL.localRotation = Quaternion.Euler(-78f, 42f, 0f);
            rig.elbowR.localRotation = Quaternion.Euler(-82f, -42f, 0f);
        } else {
            rig.upperL.localRotation = Quaternion.Euler(-4f + breath * 1.2f, 0f, 8.5f + breath * .8f);
            rig.upperR.localRotation = Quaternion.Euler(-6f - breath * 1.0f, 0f, -8.5f - breath * .8f);
            rig.elbowL.localRotation = Quaternion.Euler(-14f, 0f, 0f);
            rig.elbowR.localRotation = Quaternion.Euler(-18f, 0f, 0f);
        }
        rig.head.localRotation = Quaternion.Euler(1.2f * breath, look * 7.5f, sway * 1.0f);
    }

    void PoseScene(float t) {
        userYaw = Mathf.Lerp(userYaw, targetYaw, Math.Min(1f, Time.unscaledDeltaTime * 7f));

        if (customCarObj && customCarObj.activeSelf) {
            turntableRoot.localRotation = Quaternion.Euler(0f, 22f + Mathf.Sin(t * .25f) * 6f, 0f);
        } else if (carRig != null && carRig.root.gameObject.activeSelf) {
            float baseYaw = mode == StudioMode.CreateBranding ? 24f : mode == StudioMode.ChooseTeam ? 20f : mode == StudioMode.HqGarage ? -22f : 14f;
            turntableRoot.localRotation = Quaternion.Euler(0f, baseYaw, 0f);

            float drsWave = Mathf.Clamp01((Mathf.Sin(t * .65f) - .45f) * 2.2f);
            carRig.SetAero(drsWave);
            float steerWave = Mathf.Sin(t * .45f) * 3.0f;
            for (int k = 0; k < 4; k++) carRig.SetWheelPose(k, k < 2 ? steerWave : 0f, 0f, 0f);
            carRig.SetDriverLook(steerWave * .8f, 0f);
        }

        // Real-time skeletal driver animations
        if (mode == StudioMode.RacePrep) {
            if (actorA != null) actorA.Pose(.16f + .05f * Mathf.Sin(t * 1.2f), t * .7f, Vector3.zero, false);
            if (actorB != null) actorB.Pose(.06f, t * .6f + 1.4f, Vector3.zero, false);
        } else if (driverA != null && driverB != null) {
            driverA.Animate(t, .3f, true);
            driverB.Animate(t, 2.2f, false);
        } else if (mode == StudioMode.CreatePrincipal) {
            PoseHeroStanding(actorA, t, .4f, true);
        } else {
            PoseHeroStanding(actorA, t, .2f, true);
            PoseHeroStanding(actorB, t, 2.1f, false);
        }

        // Camera Framing (userYaw orbits the camera around the whole showcase cleanly!)
        Vector3 camPos, lookAt;
        float fov = 38f;
        float sweep = Mathf.Sin(t * .22f);

        if (mode == StudioMode.ChooseTeam) {
            if (subMode == 1) {
                camPos = new Vector3(2.85f + sweep * .40f, 1.14f, 3.70f + Mathf.Cos(t * .22f) * .30f);
                lookAt = new Vector3(-.55f, .64f, .25f);
                fov = 36f;
            } else if (subMode == 2) {
                camPos = new Vector3(.15f + sweep * .22f, 1.46f, 5.25f);
                lookAt = new Vector3(-.52f, 1.12f, 1.85f);
                fov = 38f;
            } else {
                camPos = new Vector3(3.15f + sweep * .55f, 1.50f + Mathf.Sin(t * .18f) * .10f, 4.85f);
                lookAt = new Vector3(-.68f, .78f, .35f);
                fov = 39f;
            }
        } else if (mode == StudioMode.CreateBranding) {
            camPos = new Vector3(.55f + sweep * .20f, 1.48f, 5.60f);
            lookAt = new Vector3(-.70f, .88f, .72f);
            fov = 38f;
        } else if (mode == StudioMode.CreatePrincipal) {
            camPos = new Vector3(.18f + sweep * .08f, 1.44f, 3.75f);
            lookAt = new Vector3(-.36f, 1.24f, 1.80f);
            fov = 34f;
        } else if (mode == StudioMode.HqGarage) {
            if (subMode == 1) {
                camPos = new Vector3(.30f + sweep * .22f, 1.46f, 5.25f);
                lookAt = new Vector3(-.45f, 1.08f, 1.75f);
                fov = 39f;
            } else {
                camPos = new Vector3(3.35f + sweep * .48f, 1.72f, 5.15f);
                lookAt = new Vector3(-.62f, .76f, .10f);
                fov = 40f;
            }
        } else {
            camPos = new Vector3(2.95f + sweep * .32f, 1.82f, 5.45f);
            lookAt = new Vector3(-.30f, .76f, .10f);
            fov = 42f;
        }

        if (Mathf.Abs(userYaw) > .01f) {
            Vector3 offset = camPos - lookAt;
            camPos = lookAt + Quaternion.Euler(0f, userYaw, 0f) * offset;
        }

        studioCam.transform.position = stageRoot.TransformPoint(camPos);
        studioCam.transform.LookAt(stageRoot.TransformPoint(lookAt));
        studioCam.fieldOfView = fov;
    }

    public void RenderNow() {
        if (!studioCam || !Texture || !Texture.IsCreated()) return;
        studioCam.Render();
        hasRenderedOnce = true;
        dirtyRender = false;
    }

    public void ApplyQuality(int q) {
        qualityLevel = Mathf.Clamp(q, 0, 2);
        if (!studioCam) return;
        int rw = qualityLevel == 0 ? 800 : qualityLevel == 1 ? 1280 : 1600;
        int rh = qualityLevel == 0 ? 450 : qualityLevel == 1 ? 720 : 900;
        int aa = qualityLevel == 2 ? 2 : 1;
        if (Texture && Texture.width == rw && Texture.height == rh && Texture.antiAliasing == aa) return;
        if (studioCam) studioCam.targetTexture = null;
        if (Texture) { Texture.Release(); DisposeObj(Texture); Texture = null; }
        Texture = new RenderTexture(rw, rh, 24, RenderTextureFormat.ARGB32) {
            name = "Studio Showcase RT",
            antiAliasing = aa,
            filterMode = FilterMode.Bilinear
        };
        if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null) {
            Texture.Create();
            studioCam.targetTexture = Texture;
            studioCam.Render();
            hasRenderedOnce = true;
            dirtyRender = false;
        }
    }

    void LateUpdate() {
        if (!built || !studioCam || !Texture || !Texture.IsCreated()) return;
        float minInterval = qualityLevel == 0 ? .055f : qualityLevel == 1 ? .033f : 0f;
        if (!dirtyRender && minInterval > 0f && Time.unscaledTime < nextRenderTime) return;
        nextRenderTime = Time.unscaledTime + minInterval;
        clock += Math.Min(Time.unscaledDeltaTime, .08f);
        PoseScene(clock);
        studioCam.Render();
        hasRenderedOnce = true;
        dirtyRender = false;
    }

    void OnDestroy() {
        if (studioCam) studioCam.targetTexture = null;
        if (portraitCam) portraitCam.targetTexture = null;
        if (Texture) {
            Texture.Release();
            DisposeObj(Texture);
            Texture = null;
        }
        if (portraitRt) {
            portraitRt.Release();
            DisposeObj(portraitRt);
            portraitRt = null;
        }
        foreach (var kv in portraitCache) if (kv.Value) DisposeObj(kv.Value);
        portraitCache.Clear();
        foreach (var m in ownedMaterials) if (m) DisposeObj(m);
        ownedMaterials.Clear();
    }
}
}
