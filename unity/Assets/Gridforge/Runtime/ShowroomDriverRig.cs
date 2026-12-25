using System;
using UnityEngine;

namespace Gridforge.UnityApp {
/// <summary>Rigged 3D F1 showroom driver powered by the 67-bone humanoid avatar (driver_rpm.glb)
/// with real-time skeletal idle/hero motion, team racing-suit colouring, and per-driver identity.</summary>
public sealed class ShowroomDriverRig {
    public readonly GameObject root;
    public readonly bool hasSkeleton;

    readonly Transform hips, spine, spine1, spine2, neck, head;
    readonly Transform shoulderL, armL, foreArmL, shoulderR, armR, foreArmR;
    readonly Quaternion bHips, bSpine, bSpine1, bSpine2, bNeck, bHead;
    readonly Quaternion bShL, bArmL, bForeL, bShR, bArmR, bForeR;
    readonly Vector3 bHipsPos;
    readonly GameObject headwearObj;
    readonly GameObject beardObj;
    readonly GameObject helmetObj;

    static readonly Color[] SkinTints = {
        new Color(1.00f, .96f, .92f, 1f),
        new Color(.95f, .86f, .78f, 1f),
        new Color(.98f, .92f, .86f, 1f),
        new Color(.78f, .62f, .50f, 1f),
        new Color(.90f, .78f, .68f, 1f),
        new Color(.84f, .68f, .56f, 1f),
        new Color(.68f, .52f, .40f, 1f),
        new Color(.96f, .88f, .82f, 1f),
    };
    static readonly Color[] HairTints = {
        new Color(.16f, .12f, .09f, 1f),
        new Color(.34f, .24f, .15f, 1f),
        new Color(.08f, .08f, .09f, 1f),
        new Color(.52f, .40f, .22f, 1f),
        new Color(.26f, .17f, .11f, 1f),
    };

    static Transform FindBone(Transform root, string name) {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (string.Equals(t.name, name, StringComparison.OrdinalIgnoreCase)) return t;
        return null;
    }

    public ShowroomDriverRig(Transform parent, string instanceName) {
        GameObject spawned = null;
        try {
            spawned = PitVisualArt.Spawn("driver_rpm", parent);
        } catch (Exception) {
            spawned = PitVisualArt.Spawn("driver_figure", parent);
        }
        root = spawned;
        root.name = instanceName;

        hips = FindBone(root.transform, "Hips");
        spine = FindBone(root.transform, "Spine");
        spine1 = FindBone(root.transform, "Spine1");
        spine2 = FindBone(root.transform, "Spine2");
        neck = FindBone(root.transform, "Neck");
        head = FindBone(root.transform, "Head");
        shoulderL = FindBone(root.transform, "LeftShoulder");
        armL = FindBone(root.transform, "LeftArm");
        foreArmL = FindBone(root.transform, "LeftForeArm");
        shoulderR = FindBone(root.transform, "RightShoulder");
        armR = FindBone(root.transform, "RightArm");
        foreArmR = FindBone(root.transform, "RightForeArm");

        hasSkeleton = hips != null && spine != null && head != null;
        if (hips) { bHips = hips.localRotation; bHipsPos = hips.localPosition; }
        if (spine) bSpine = spine.localRotation;
        if (spine1) bSpine1 = spine1.localRotation;
        if (spine2) bSpine2 = spine2.localRotation;
        if (neck) bNeck = neck.localRotation;
        if (head) bHead = head.localRotation;
        if (shoulderL) bShL = shoulderL.localRotation;
        if (armL) bArmL = armL.localRotation;
        if (foreArmL) bForeL = foreArmL.localRotation;
        if (shoulderR) bShR = shoulderR.localRotation;
        if (armR) bArmR = armR.localRotation;
        if (foreArmR) bForeR = foreArmR.localRotation;

        foreach (var r in root.transform.GetComponentsInChildren<Renderer>(true)) {
            string gName = r.gameObject.name ?? "";
            if (gName.IndexOf("Beard", StringComparison.OrdinalIgnoreCase) >= 0) {
                beardObj = r.gameObject;
                beardObj.SetActive(false); // Clean-shaven F1 drivers by default!
            }
            if (r.sharedMaterials == null) continue;
            foreach (var m in r.sharedMaterials) {
                if (!m) continue;
                if (m.name.IndexOf("Headwear", StringComparison.OrdinalIgnoreCase) >= 0) headwearObj = r.gameObject;
                if (m.name.IndexOf("Beard", StringComparison.OrdinalIgnoreCase) >= 0) {
                    beardObj = r.gameObject;
                    beardObj.SetActive(false);
                }
            }
        }

        // Mount real 3D F1 racing helmet onto Head bone so drivers can wear authentic F1 helmets!
        if (head) {
            try {
                helmetObj = PitVisualArt.Spawn("driver_helmet", head);
                helmetObj.name = "F1 Racing Helmet";
                helmetObj.transform.localPosition = new Vector3(0f, .095f, .012f);
                helmetObj.transform.localRotation = Quaternion.identity;
                helmetObj.transform.localScale = new Vector3(1.16f, 1.16f, 1.16f);
                helmetObj.SetActive(false);
            } catch (Exception) {
                helmetObj = null;
            }
        }
    }

    public void Paint(Color suitPrimary, Color suitSecondary, Color suitAccent, int driverSeed, bool wearHelmet) {
        if (!root) return;
        int s = Math.Abs(driverSeed);

        // Always hide the identical thick cartoon mustache/beard!
        if (beardObj) beardObj.SetActive(false);

        // Alternate authentic 3D F1 helmet vs team racing cap for visual variety
        bool showHelmet = wearHelmet && helmetObj != null;
        if (helmetObj) {
            helmetObj.SetActive(showHelmet);
            if (showHelmet) {
                Color hPrimary = (s % 2 == 0) ? suitPrimary : Color.Lerp(suitAccent, Color.white, .25f);
                Color hAccent = (s % 2 == 0) ? suitAccent : suitPrimary;
                PitVisualArt.Paint(helmetObj.transform, hPrimary, hAccent);
            }
        }
        if (headwearObj) headwearObj.SetActive(!showHelmet && (s % 3 != 0));
        foreach (var r in root.transform.GetComponentsInChildren<Renderer>(true)) {
            if (helmetObj && r.transform.IsChildOf(helmetObj.transform)) continue;
            string gName = (r.gameObject.name ?? "").ToLowerInvariant();
            if (gName.Contains("wolf3d_head") || gName.Contains("eyeleft") || gName.Contains("eyeright") || gName.Contains("teeth")) {
                r.enabled = !showHelmet;
            }
        }

        // Subtle natural per-driver height/build variation (0.97..1.04) so teammates aren't identical clones
        float heightScale = .975f + (s % 5) * .015f;
        float widthScale = .97f + ((s / 3) % 4) * .018f;
        root.transform.localScale = new Vector3(widthScale, heightScale, widthScale);

        Color skin = SkinTints[s % SkinTints.Length];
        Color hair = HairTints[(s / 2) % HairTints.Length];
        Color bootCol = new Color(.08f, .09f, .12f, 1f);
        Color capCol = (s % 2 == 0) ? suitPrimary : Color.Lerp(suitSecondary, suitAccent, .35f);
        // Contrast suit top & trousers so Driver 1 and Driver 2 have distinct race-suit styling
        Color topCol = (s % 2 == 0) ? suitPrimary : Color.Lerp(suitPrimary, suitSecondary, .30f);
        Color botCol = (s % 2 == 0) ? Color.Lerp(suitPrimary, suitSecondary, .55f) : Color.Lerp(suitSecondary, suitPrimary, .35f);

        // Apply fallback PitVisualArt.Paint for non-RPM fallback assets
        PitVisualArt.Paint(root.transform, topCol, suitAccent);

        var block = new MaterialPropertyBlock();
        foreach (var r in root.transform.GetComponentsInChildren<Renderer>(true)) {
            if (helmetObj && r.transform.IsChildOf(helmetObj.transform)) continue;
            var mats = r.sharedMaterials;
            if (mats == null) continue;
            for (int i = 0; i < mats.Length; i++) {
                var m = mats[i];
                if (!m) continue;
                string nm = m.name;
                Color c;
                if (nm.IndexOf("Outfit_Top", StringComparison.OrdinalIgnoreCase) >= 0) c = topCol;
                else if (nm.IndexOf("Outfit_Bottom", StringComparison.OrdinalIgnoreCase) >= 0) c = botCol;
                else if (nm.IndexOf("Outfit_Footwear", StringComparison.OrdinalIgnoreCase) >= 0) c = bootCol;
                else if (nm.IndexOf("Headwear", StringComparison.OrdinalIgnoreCase) >= 0) c = capCol;
                else if (nm.IndexOf("Wolf3D_Skin", StringComparison.OrdinalIgnoreCase) >= 0 || nm.StartsWith("skin_head", StringComparison.OrdinalIgnoreCase)) c = skin;
                else if (nm.IndexOf("Wolf3D_Beard", StringComparison.OrdinalIgnoreCase) >= 0 || nm.StartsWith("hair_cap", StringComparison.OrdinalIgnoreCase)) c = hair;
                else continue;

                block.Clear();
                block.SetColor("_Color", c);
                block.SetColor("_BaseColor", c);
                block.SetColor("baseColorFactor", c);
                r.SetPropertyBlock(block, i);
            }
        }
    }

    public void Animate(float t, float seed, bool heroPose = false) {
        if (!root || !root.activeSelf) return;
        float breath = Mathf.Sin(t * 1.85f + seed);
        float sway = Mathf.Sin(t * .70f + seed * 1.6f);
        float glance = Mathf.Sin(t * .48f + seed * 2.4f);
        float nod = Mathf.Sin(t * .92f + seed * 1.1f);

        if (!hasSkeleton) {
            root.transform.localScale = new Vector3(1f + breath * .003f, 1f + breath * .004f, 1f + breath * .003f);
            return;
        }

        // Natural weight shift & torso breathing
        hips.localPosition = bHipsPos + new Vector3(sway * .010f, breath * .003f, 0f);
        hips.localRotation = bHips * Quaternion.Euler(0f, sway * 2.8f, sway * 1.1f);
        if (spine) spine.localRotation = bSpine * Quaternion.Euler(breath * 1.1f, -sway * 1.4f, -sway * .8f);
        if (spine1) spine1.localRotation = bSpine1 * Quaternion.Euler(-breath * 1.4f, sway * .9f, 0f);
        if (spine2) spine2.localRotation = bSpine2 * Quaternion.Euler(-breath * 1.2f, glance * 1.8f, 0f);

        // Lifelike head movement (looking toward camera/car with subtle nods)
        if (neck) neck.localRotation = bNeck * Quaternion.Euler(nod * 1.4f, glance * 4.5f, sway * .8f);
        if (head) head.localRotation = bHead * Quaternion.Euler(-breath * .8f + nod * 1.2f, glance * 6.5f, -sway * 1.0f);

        // Confident relaxed athletic stance with subtle shoulder/arm breathing
        float armDrop = heroPose ? 18f : 22f;
        float elbowBend = heroPose ? 26f : 14f;
        if (shoulderL) shoulderL.localRotation = bShL * Quaternion.Euler(0f, 0f, breath * 1.4f);
        if (shoulderR) shoulderR.localRotation = bShR * Quaternion.Euler(0f, 0f, -breath * 1.4f);
        if (armL) armL.localRotation = bArmL * Quaternion.Euler(4f + breath * 1.2f, heroPose ? 10f : 3f, -armDrop + sway * 1.2f);
        if (armR) armR.localRotation = bArmR * Quaternion.Euler(4f - breath * 1.2f, heroPose ? -10f : -3f, armDrop + sway * 1.2f);
        if (foreArmL) foreArmL.localRotation = bForeL * Quaternion.Euler(0f, 0f, elbowBend + breath * 1.5f);
        if (foreArmR) foreArmR.localRotation = bForeR * Quaternion.Euler(0f, 0f, -elbowBend - breath * 1.5f);
    }
}
}
