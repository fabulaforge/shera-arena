using UnityEngine;

/// <summary>Visual-only timing for the Goblin. ArenaEnemy remains the sole damage authority.</summary>
[DisallowMultipleComponent]
public sealed class GoblinArenaVisual : MonoBehaviour, IArenaVisual
{
    [SerializeField, Min(.1f)] float recoverySeconds = .45f;
    [SerializeField] Vector3 stickLocalPosition = Vector3.zero;
    [SerializeField] Vector3 stickLocalEuler = new Vector3(0f, 0f, 90f);

    Transform model;
    string propPath, colorPath;
    bool isClub;
    Transform stick;
    Transform upperArm, forearm, handBone;
    Transform indexBase, littleBase;
    bool importedProp;
    Quaternion upperRest, foreRest;
    Vector3 restPosition;
    Quaternion restRotation;
    Quaternion stickRestRotation;
    Material wood;
    enum Phase { Rest, Warning, Recovery }
    Phase phase;
    float elapsed, duration, recoveryStart;
    float currentPose;

    /// <summary>Bind the imported visual root and optionally an explicit hand anchor.</summary>
    public void Bind(Transform visualRoot, Transform hand = null, string propResource = "Goblin/HachaGoblin", string textureResource = "Goblin/HachaGoblin_Color", bool club = false)
    {
        if (stick) Destroy(stick.gameObject);
        if (wood) Destroy(wood);
        wood = null;
        stick = null;
        model = visualRoot;
        propPath = propResource; colorPath = textureResource; isClub = club;
        phase = Phase.Rest;
        currentPose = 0f;
        if (!model) return;
        restPosition = model.localPosition;
        restRotation = model.localRotation;
        if (!hand) hand = FindHand(model);
        if (hand)
        {
            handBone = hand;
            forearm = FindBone(model, "rightlowerarm", "rightforearm", "rightelbow");
            upperArm = FindBone(model, "rightupperarm", "rightarm");
            if (forearm) foreRest = forearm.localRotation;
            if (upperArm) upperRest = upperArm.localRotation;
            var animator = model.GetComponentInChildren<Animator>(true);
            if (animator && animator.avatar && animator.avatar.isHuman)
            {
                indexBase = animator.GetBoneTransform(HumanBodyBones.RightIndexProximal);
                littleBase = animator.GetBoneTransform(HumanBodyBones.RightLittleProximal);
            }
            if (!indexBase) indexBase = FindBone(model, "rightindexproximal", "righthandindex1", "rightindex1", "rightindexfinger1");
            if (!littleBase) littleBase = FindBone(model, "rightlittleproximal", "rightpinkyproximal", "righthandpinky1", "righthandlittle1", "rightpinky1", "rightlittle1", "rightpinkyfinger1");
            CreateStick(hand);
        }
    }

    /// <summary>Call when ArenaEnemy begins its existing telegraph.</summary>
    public void BeginTelegraph(float seconds)
    {
        if (!model) return;
        phase = Phase.Warning;
        elapsed = 0f;
        duration = Mathf.Max(.1f, seconds);
    }

    /// <summary>Call exactly when ArenaEnemy resolves the hit, including a miss.</summary>
    public void Impact()
    {
        if (!model) return;
        // Resolve the visual pose in the same frame as the gameplay hit.
        currentPose = 1f;
        ApplyPose(currentPose);
        recoveryStart = currentPose;
        phase = Phase.Recovery;
        elapsed = 0f;
        duration = Mathf.Max(.1f, recoverySeconds);
    }

    void Update()
    {
        if (!model || phase == Phase.Rest) return;
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);
        if (phase == Phase.Warning)
        {
            // A long, readable windup followed by a short visual release.
            currentPose = t < .72f
                ? -0.75f * Smooth(t / .72f)
                : Mathf.Lerp(-.75f, 1f, Smooth((t - .72f) / .28f));
        }
        else
        {
            currentPose = Mathf.Lerp(recoveryStart, 0f, Smooth(t));
            if (t >= 1f) phase = Phase.Rest;
        }
    }

    void LateUpdate()
    {
        if (model) ApplyPose(currentPose);
    }

    void ApplyPose(float pose)
    {
        if (upperArm) upperArm.localRotation = upperRest;
        if (forearm) forearm.localRotation = foreRest;
        if (model)
        {
            model.localRotation = restRotation * Quaternion.Euler(16f * pose, 12f * pose, 0f);
            model.localPosition = restPosition + Vector3.up * (-.035f * Mathf.Abs(pose));
            if (upperArm && forearm && handBone)
            {
                // Solve the arm toward a readable guard, windup and forward release.
                float a = Vector3.Distance(upperArm.position, forearm.position);
                float b = Vector3.Distance(forearm.position, handBone.position);
                if (a > .001f && b > .001f)
                {
                    Vector3 direction = (transform.forward * (.60f + .32f * pose)
                        + Vector3.up * (-.55f - 1.35f * pose) - transform.right * .25f).normalized;
                    float length = (a + b) * .88f;
                    float along = (a*a + length*length - b*b) / (2f * length);
                    Vector3 pole = Vector3.ProjectOnPlane(transform.right - Vector3.up * .4f, direction).normalized;
                    Vector3 elbow = upperArm.position + direction * along
                        + pole * Mathf.Sqrt(Mathf.Max(0f, a*a - along*along));
                    Vector3 target = upperArm.position + direction * length;
                    upperArm.rotation = Quaternion.FromToRotation(forearm.position - upperArm.position,
                        elbow - upperArm.position) * upperArm.rotation;
                    forearm.rotation = Quaternion.FromToRotation(handBone.position - forearm.position,
                        target - forearm.position) * forearm.rotation;
                }
            }
        }
        if (stick && handBone)
        {
            // The imported prop origin is its grip. Follow the palm rather than the wrist.
            if (indexBase && littleBase)
                stick.position = Vector3.Lerp(handBone.position, (indexBase.position + littleBase.position) * .5f, .75f);
            else
                stick.localPosition = stickLocalPosition;

            Quaternion local = stickRestRotation * Quaternion.Euler(18f * pose, 0f, 0f);
            stick.localRotation = local;
            if (importedProp && !isClub)
            {
                // FBX axe: +Z follows the shaft, +X points toward the cutting edge.
                // Keep the edge in the visible swing plane, with no twist about the shaft.
                Vector3 shaft = stick.rotation * Vector3.forward;
                Vector3 edge = Vector3.Cross(transform.right, shaft);
                if (edge.sqrMagnitude > .0001f)
                    stick.rotation = Quaternion.LookRotation(shaft, Vector3.Cross(shaft, edge));
            }
            // The round club has no preferred roll around its shaft.
        }
    }

    void OnDisable()
    {
        phase = Phase.Rest;
        currentPose = 0f;
        if (model)
        {
            model.localPosition = restPosition;
            model.localRotation = restRotation;
        }
        if (stick) stick.localRotation = stickRestRotation;
        if (upperArm) upperArm.localRotation = upperRest;
        if (forearm) forearm.localRotation = foreRest;
    }

    static float Smooth(float t) => t * t * (3f - 2f * t);

    static Transform FindHand(Transform root)
    {
        Animator animator = root.GetComponentInChildren<Animator>(true);
        if (animator && animator.avatar && animator.avatar.isHuman)
        {
            Transform hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (hand) return hand;
        }
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            string name = child.name.ToLowerInvariant().Replace("_", "").Replace(".", "").Replace(" ", "");
            if (name.EndsWith("righthand") || name.EndsWith("handr")) return child;
        }
        return null;
    }

    static Transform FindBone(Transform root, params string[] names)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            string normalized = child.name.ToLowerInvariant().Replace("_", "").Replace(".", "").Replace(" ", "");
            foreach (string name in names)
                if (normalized.EndsWith(name)) return child;
        }
        return null;
    }

    void CreateStick(Transform hand)
    {
        importedProp = false;
        GameObject axe = Resources.Load<GameObject>(propPath);
        if (axe)
        {
            GameObject equipped = Object.Instantiate(axe, hand, false);
            equipped.name = isClub ? "Garrote Kobold equipado" : "Hacha Goblin equipada";
            equipped.transform.localPosition = stickLocalPosition;
            equipped.transform.localRotation = Quaternion.Euler(stickLocalEuler) * Quaternion.FromToRotation(Vector3.forward, Vector3.up);
            Vector3 axeHandScale = hand.lossyScale;
            equipped.transform.localScale = Vector3.Scale(axe.transform.localScale, new Vector3(1f / Mathf.Max(.001f, Mathf.Abs(axeHandScale.x)),
                1f / Mathf.Max(.001f, Mathf.Abs(axeHandScale.y)), 1f / Mathf.Max(.001f, Mathf.Abs(axeHandScale.z))));
            Texture2D color = Resources.Load<Texture2D>(colorPath);
            if (color)
            {
                var block = new MaterialPropertyBlock();
                foreach (Renderer r in equipped.GetComponentsInChildren<Renderer>(true))
                {
                    r.GetPropertyBlock(block);
                    if (isClub && r.name.ToLowerInvariant().Contains("cintas"))
                    { block.SetColor("_BaseColor", new Color(.24f, .11f, .055f)); }
                    else { block.SetColor("_BaseColor", Color.white); block.SetTexture("_BaseMap", color); block.SetTexture("_MainTex", color); }
                    block.SetTexture("_MainTex", color);
                    r.SetPropertyBlock(block);
                    block.Clear();
                }
            }
            stickRestRotation = equipped.transform.localRotation;
            stick = equipped.transform;
            importedProp = true;
            return;
        }
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        obj.name = "Palo provisional";
        Collider collider = obj.GetComponent<Collider>();
        if (collider) { collider.enabled = false; Destroy(collider); }
        obj.transform.SetParent(hand, false);
        obj.transform.localPosition = stickLocalPosition;
        obj.transform.localRotation = Quaternion.Euler(stickLocalEuler);
        stickRestRotation = obj.transform.localRotation;
        Vector3 handScale = hand.lossyScale;
        obj.transform.localScale = new Vector3(
            .035f / Mathf.Max(.001f, Mathf.Abs(handScale.x)),
            .42f / Mathf.Max(.001f, Mathf.Abs(handScale.y)),
            .035f / Mathf.Max(.001f, Mathf.Abs(handScale.z)));
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) shader = Shader.Find("Standard");
        if (shader)
        {
            wood = new Material(shader);
            wood.color = new Color(.29f, .16f, .075f);
            obj.GetComponent<Renderer>().sharedMaterial = wood;
        }
        stick = obj.transform;
    }

    void OnDestroy()
    {
        if (stick) Destroy(stick.gameObject);
        if (wood) Destroy(wood);
    }
}
