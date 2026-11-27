using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Attach to one empty GameObject in a new 3D scene. Unity 6.
public class KickingSniperGame : MonoBehaviour
{
    [Header("Game")]
    [Min(1)] public int rounds = 5;
    [Min(1)] public int ballsPerRound = 3;
    [Min(0.1f)] public float conveyorSpeed = 1.1f;
    [Min(5f)] public float roundSeconds = 13f;
    [Header("Shot")]
    public float minimumSpeed = 18f;
    public float maximumSpeed = 28f;
    public float chargeSeconds = 1.2f;
    [Header("Third Person")]
    [Range(0.03f, 0.4f)] public float mouseSensitivity = 0.12f;
    [Range(55f, 85f)] public float fieldOfView = 70f;
    [Range(0.35f, 1f)] public float kickDuration = 0.6f;
    [Header("Feedback")]
    [Range(0f, 1f)] public float soundVolume = 0.65f;
    public bool showEffects = true;
    [Tooltip("Optional. A sound is generated automatically when left empty.")]
    public AudioClip kickSound;
    public AudioClip hitSound;
    public AudioClip perfectSound;

    class Can
    {
        public Rigidbody body;
        public Vector3 offset;
        public bool red, scored;
    }
    readonly List<Can> cans = new List<Can>();
    readonly List<Material> materials = new List<Material>();
    readonly List<GameObject> balls = new List<GameObject>();
    class ScorePopup
    {
        public Vector3 position;
        public float started;
    }
    readonly List<ScorePopup> popups = new List<ScorePopup>();
    readonly List<AudioClip> generatedClips = new List<AudioClip>();
    AudioSource soundPlayer;
    float nextHitSoundTime, perfectStarted = -100f;
    Transform world, wave;
    Rigidbody carrier;
    Camera gameCamera;
    LineRenderer preview;
    Material red, silver, blue, dark, white, yellow;
    int score, round, shots;
    bool running, charging, hasShot, perfect;
    float charge, remaining, nextShotTime;
    string message = "";
    Coroutine session;
    Vector3 aimPoint = new Vector3(0, 2, 12);
    readonly Vector3 kickPosition = new Vector3(0, 0.4f, 0);
    Transform thigh, shin, boot;
    GameObject readyBall;
    Coroutine kickRoutine;
    bool kicking;
    float lookYaw;
    Vector3 currentKnee, currentFoot;
    float currentToePitch;
    Vector3 pendingVelocity;
    CursorLockMode previousCursorLock;
    bool previousCursorVisible;
    readonly Vector3 hipPosition = new Vector3(0.4f, 1.05f, -1.35f);
    readonly Vector3 restKnee = new Vector3(0.44f, 0.62f, -1.1f);
    readonly Vector3 restFoot = new Vector3(0.46f, 0.18f, -0.8f);
    readonly Vector3 windKnee = new Vector3(0.47f, 0.72f, -1.2f);
    readonly Vector3 windFoot = new Vector3(0.5f, 0.48f, -1.95f);

    void Start()
    {
        BuildStage();
        BuildSounds();
        BuildLeg();
        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        CaptureMouse();
        session = StartCoroutine(PlaySession());
    }

    void CaptureMouse()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    Transform Decoration(string label, PrimitiveType type, Vector3 scale, Material material)
    {
        GameObject go = Shape(label, type, Vector3.zero, scale, material, world);
        Collider collider = go.GetComponent<Collider>();
        collider.enabled = false;
        Destroy(collider);
        return go.transform;
    }

    void BuildLeg()
    {
        Transform torso = Decoration("Player Shirt", PrimitiveType.Capsule,
            new Vector3(0.85f, 0.44f, 0.46f), blue);
        torso.position = new Vector3(0, 1.48f, -1.35f);
        Transform head = Decoration("Player Head", PrimitiveType.Sphere,
            new Vector3(0.4f, 0.43f, 0.4f), MakeMaterial(new Color(0.85f, 0.64f, 0.46f)));
        head.position = new Vector3(0, 2.12f, -1.35f);
        Transform leftArm = Decoration("Left Sleeve", PrimitiveType.Capsule, Vector3.one, blue);
        Transform rightArm = Decoration("Right Sleeve", PrimitiveType.Capsule, Vector3.one, blue);
        SetLimb(leftArm, new Vector3(-0.42f, 1.75f, -1.35f), new Vector3(-0.65f, 1.15f, -1.2f), 0.18f);
        SetLimb(rightArm, new Vector3(0.42f, 1.75f, -1.35f), new Vector3(0.65f, 1.15f, -1.2f), 0.18f);
        thigh = Decoration("Right Trouser Leg", PrimitiveType.Capsule, Vector3.one, blue);
        shin = Decoration("Right Sock", PrimitiveType.Capsule, Vector3.one, white);
        boot = Decoration("Right Football Boot", PrimitiveType.Cube,
            new Vector3(0.3f, 0.22f, 0.65f), yellow);
        Transform supportBoot = Decoration("Left Boot", PrimitiveType.Cube,
            new Vector3(0.3f, 0.22f, 0.65f), dark);
        supportBoot.position = new Vector3(-0.45f, 0.16f, -0.6f);
        Transform supportLeg = Decoration("Left Sock", PrimitiveType.Capsule, Vector3.one, white);
        SetLimb(supportLeg, new Vector3(-0.45f, 0.95f, -1.1f),
            new Vector3(-0.45f, 0.25f, -0.8f), 0.2f);
        readyBall = Decoration("Ball Ready To Kick", PrimitiveType.Sphere,
            Vector3.one * 0.7f, white).gameObject;
        readyBall.transform.position = kickPosition;
        PoseLeg(restKnee, restFoot, 0);
    }

    void SetLimb(Transform limb, Vector3 from, Vector3 to, float width)
    {
        limb.position = (from + to) * 0.5f;
        limb.rotation = Quaternion.FromToRotation(Vector3.up, to - from);
        limb.localScale = new Vector3(width, Vector3.Distance(from, to) * 0.5f, width);
    }

    void PoseLeg(Vector3 knee, Vector3 foot, float toePitch)
    {
        currentKnee = knee;
        currentFoot = foot;
        currentToePitch = toePitch;
        SetLimb(thigh, hipPosition, knee, 0.25f);
        SetLimb(shin, knee, foot + Vector3.up * 0.08f, 0.18f);
        boot.position = foot;
        boot.rotation = Quaternion.Euler(toePitch, lookYaw * 0.35f, 0);
    }

    IEnumerator KickAnimation()
    {
        kicking = true;
        pendingVelocity = ShotVelocity(charge);
        float duration = Mathf.Clamp(kickDuration, 0.35f, 1);
        // Start exactly at the charged pose, even after a short click.
        Vector3 startKnee = currentKnee;
        Vector3 startFoot = currentFoot;
        float startToePitch = currentToePitch;
        Vector3 hitFoot = new Vector3(0, 0.26f, -0.5f);
        Vector3 hitKnee = new Vector3(0.25f, 0.67f, -0.8f);
        Vector3 followFoot = new Vector3(pendingVelocity.normalized.x * 0.5f, 0.8f, 0.2f);
        Vector3 followKnee = new Vector3(0.24f, 0.87f, -0.65f);
        bool fired = false;
        float elapsed = 0;
        while (elapsed < duration)
        {
            if (!running && !fired) break;
            float t = elapsed / duration;
            if (t < 0.25f)
            {
                float blend = Mathf.SmoothStep(0, 1, t / 0.25f);
                PoseLeg(Vector3.Lerp(startKnee, hitKnee, blend), Vector3.Lerp(startFoot, hitFoot, blend), Mathf.Lerp(startToePitch, 0, blend));
            }
            else
            {
                if (!fired)
                {
                    // Put the shoe at contact before releasing the physical ball.
                    PoseLeg(hitKnee, hitFoot, 0);
                    Shoot(pendingVelocity);
                    readyBall.SetActive(false);
                    fired = true;
                    yield return null;
                }
                if (t < 0.6f)
                {
                    float blend = Mathf.SmoothStep(0, 1, (t - 0.25f) / 0.35f);
                    PoseLeg(Vector3.Lerp(hitKnee, followKnee, blend), Vector3.Lerp(hitFoot, followFoot, blend), -25 * blend);
                }
                else
                {
                    float blend = Mathf.SmoothStep(0, 1, (t - 0.6f) / 0.4f);
                    PoseLeg(Vector3.Lerp(followKnee, restKnee, blend), Vector3.Lerp(followFoot, restFoot, blend), -25 * (1 - blend));
                }
            }
            elapsed += Time.deltaTime;
            yield return null;
        }
        PoseLeg(restKnee, restFoot, 0);
        kicking = false;
        kickRoutine = null;
        readyBall.SetActive(running && shots > 0);
    }

    void UpdateThirdPersonAim()
    {
        Vector2 delta = LookDelta() * mouseSensitivity;
        aimPoint.x = Mathf.Clamp(aimPoint.x + delta.x * 0.15f, -11, 11);
        aimPoint.y = Mathf.Clamp(aimPoint.y + delta.y * 0.08f, 0.7f, 5);
        lookYaw = Mathf.Atan2(aimPoint.x, aimPoint.z - kickPosition.z) * Mathf.Rad2Deg;
    }

    void BuildSounds()
    {
        soundPlayer = world.gameObject.AddComponent<AudioSource>();
        soundPlayer.playOnAwake = false;
        soundPlayer.spatialBlend = 0;
        if (kickSound == null) kickSound = GenerateSound("Kick", 0.18f, 0);
        if (hitSound == null) hitSound = GenerateSound("Can Hit", 0.28f, 1);
        if (perfectSound == null) perfectSound = GenerateSound("Perfect", 0.95f, 2);
    }

    AudioClip GenerateSound(string label, float duration, int kind)
    {
        const int sampleRate = 44100;
        float[] samples = new float[Mathf.CeilToInt(sampleRate * duration)];
        System.Random noise = new System.Random(51 + kind);
        float phase = 0;
        float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)sampleRate;
            float value;
            if (kind == 0)
            {
                phase += 2 * Mathf.PI * Mathf.Lerp(150, 48, t / duration) / sampleRate;
                value = (Mathf.Sin(phase) * 0.8f + ((float)noise.NextDouble() * 2 - 1) * 0.2f)
                    * Mathf.Exp(-t * 25);
            }
            else if (kind == 1)
            {
                value = (Mathf.Sin(t * 2 * Mathf.PI * 880) * 0.45f
                    + Mathf.Sin(t * 2 * Mathf.PI * 1437) * 0.3f
                    + ((float)noise.NextDouble() * 2 - 1) * 0.25f) * Mathf.Exp(-t * 18);
            }
            else
            {
                int note = Mathf.Min(3, Mathf.FloorToInt(t / 0.15f));
                float localTime = t - note * 0.15f;
                phase += 2 * Mathf.PI * notes[note] / sampleRate;
                value = (Mathf.Sin(phase) * 0.8f + Mathf.Sin(phase * 2) * 0.2f)
                    * Mathf.Exp(-localTime * 5);
            }
            // Short fades avoid sharp clicks at the boundaries of the generated clip.
            float fade = Mathf.Clamp01(t / 0.004f) * Mathf.Clamp01((duration - t) / 0.025f);
            samples[i] = value * fade * 0.65f;
        }
        AudioClip clip = AudioClip.Create(label, samples.Length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        generatedClips.Add(clip);
        return clip;
    }

    void PlaySound(AudioClip clip, float gain = 1f)
    {
        if (soundPlayer != null && clip != null)
            soundPlayer.PlayOneShot(clip, soundVolume * gain);
    }

    // Called only by a kicked ball, so settling cans do not make impact sounds.
    public void ReportBallImpact(Collision collision)
    {
        if (!hasShot || (!running && message != "CHECKING...")) return;
        if (Time.unscaledTime < nextHitSoundTime || collision.relativeVelocity.sqrMagnitude < 1) return;
        foreach (Can can in cans)
        {
            if (can.body != null && collision.rigidbody == can.body)
            {
                PlaySound(hitSound, 0.75f);
                nextHitSoundTime = Time.unscaledTime + 0.08f;
                break;
            }
        }
    }

    Material MakeMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material material = new Material(shader);
        material.color = color;
        materials.Add(material);
        return material;
    }

    GameObject Shape(string label, PrimitiveType type, Vector3 position,
        Vector3 scale, Material material, Transform parent)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = label;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = material;
        return go;
    }

    void BuildStage()
    {
        world = new GameObject("Generated Kicking Stage").transform;
        red = MakeMaterial(new Color(0.95f, 0.12f, 0.18f));
        silver = MakeMaterial(new Color(0.8f, 0.85f, 0.9f));
        blue = MakeMaterial(new Color(0.04f, 0.4f, 0.65f));
        dark = MakeMaterial(new Color(0.06f, 0.09f, 0.15f));
        white = MakeMaterial(Color.white);
        yellow = MakeMaterial(new Color(1f, 0.75f, 0.1f));
        Shape("Floor", PrimitiveType.Cube, new Vector3(0, -0.25f, 7),
            new Vector3(30, 0.5f, 30), dark, world);
        Shape("Conveyor Base", PrimitiveType.Cube, new Vector3(0, 0.35f, 12),
            new Vector3(24, 0.5f, 3.4f), blue, world);
        Shape("Backstop", PrimitiveType.Cube, new Vector3(0, 3, 16),
            new Vector3(26, 6, 0.4f), blue, world);
        Shape("Kick Mark", PrimitiveType.Cube, new Vector3(0, 0.01f, 0),
            new Vector3(1.4f, 0.02f, 0.15f), yellow, world);

        GameObject cameraObject = new GameObject("Kicking Camera");
        cameraObject.transform.SetParent(world);
        gameCamera = cameraObject.AddComponent<Camera>();
        gameCamera.transform.position = new Vector3(3, 2.8f, -6);
        gameCamera.transform.LookAt(new Vector3(0, 1.3f, 7));
        gameCamera.fieldOfView = fieldOfView;
        gameCamera.nearClipPlane = 0.05f;
        gameCamera.depth = 10;
        gameCamera.clearFlags = CameraClearFlags.SolidColor;
        gameCamera.backgroundColor = new Color(0.025f, 0.04f, 0.08f);
        if (FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length == 0)
            cameraObject.AddComponent<AudioListener>();
        GameObject lightObject = new GameObject("Stage Light");
        lightObject.transform.SetParent(world);
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.5f;
        light.transform.rotation = Quaternion.Euler(45, -30, 0);

        GameObject line = new GameObject("Shot Preview");
        line.transform.SetParent(world);
        preview = line.AddComponent<LineRenderer>();
        preview.sharedMaterial = yellow;
        preview.startWidth = 0.035f;
        preview.endWidth = 0.015f;
        preview.positionCount = 25;
        preview.useWorldSpace = true;
    }

    IEnumerator PlaySession()
    {
        score = 0;
        for (round = 1; round <= rounds; round++)
        {
            ClearWave();
            SpawnWave();
            shots = ballsPerRound;
            readyBall.SetActive(true);
            charging = false;
            hasShot = false;
            perfect = false;
            perfectStarted = -100f;
            nextHitSoundTime = 0;
            remaining = roundSeconds;
            nextShotTime = 0;
            for (int count = 3; count > 0; count--)
            {
                message = "ROUND " + round + "  /  " + count;
                yield return new WaitForSeconds(1);
            }
            message = "";
            remaining = roundSeconds;
            running = true;
            while (remaining > 0 && !perfect)
            {
                remaining -= Time.deltaTime;
                CheckScore();
                yield return null;
            }
            running = false;
            charging = false;
            if (!kicking) PoseLeg(restKnee, restFoot, 0);
            readyBall.SetActive(false);
            // Let the last ball finish knocking cans down before final scoring.
            message = "CHECKING...";
            float settleUntil = Time.time + 2;
            while (Time.time < settleUntil)
            {
                CheckScore();
                yield return null;
            }
            message = perfect ? "PERFECT! +50" : "ROUND CLEAR";
            yield return new WaitForSeconds(2);
        }
        message = "FINISH!   SCORE " + score + "   /   R : RETRY";
    }

    void SpawnWave()
    {
        wave = new GameObject("Round Targets").transform;
        wave.SetParent(world);
        GameObject platform = Shape("Moving Platform", PrimitiveType.Cube,
            new Vector3(-7, 1, 12), new Vector3(4, 0.4f, 2.5f), dark, wave);
        carrier = platform.AddComponent<Rigidbody>();
        carrier.isKinematic = true;
        carrier.interpolation = RigidbodyInterpolation.Interpolate;
        int rows = round % 2 == 0 ? 4 : 3;
        for (int row = 0; row < rows; row++)
        {
            int count = rows - row;
            for (int i = 0; i < count; i++)
            {
                Vector3 offset = new Vector3((i - (count - 1) * 0.5f) * 0.72f,
                    0.6f + row * 0.8f, 0);
                bool isRed = row == rows - 1 || (row == 0 && i == count / 2);
                GameObject can = Shape(isRed ? "Red Can" : "Silver Can",
                    PrimitiveType.Cylinder, carrier.position + offset,
                    new Vector3(0.65f, 0.4f, 0.65f), isRed ? red : silver, wave);
                // A flat box collider prevents the rounded primitive capsule from rocking.
                Collider oldCollider = can.GetComponent<Collider>();
                oldCollider.enabled = false;
                Destroy(oldCollider);
                BoxCollider box = can.AddComponent<BoxCollider>();
                box.size = new Vector3(1, 2, 1);
                Rigidbody body = can.AddComponent<Rigidbody>();
                body.mass = 0.35f;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                body.solverIterations = 12;
                body.solverVelocityIterations = 6;
                cans.Add(new Can { body = body, offset = offset, red = isRed });
            }
        }
    }

    void FixedUpdate()
    {
        if (running && carrier != null)
            carrier.MovePosition(carrier.position + Vector3.right * conveyorSpeed * Time.fixedDeltaTime);
    }

    void CheckScore()
    {
        if (!hasShot || carrier == null) return;
        int down = 0;
        foreach (Can can in cans)
        {
            if (!can.scored && can.body != null)
            {
                Vector3 position = can.body.position;
                Vector3 expected = carrier.position + can.offset;
                bool fallen = Vector3.Dot(can.body.transform.up, Vector3.up) < 0.65f
                    || position.y < expected.y - 0.45f
                    || Mathf.Abs(position.x - expected.x) > 0.9f
                    || Mathf.Abs(position.z - expected.z) > 0.85f;
                if (fallen)
                {
                    can.scored = true;
                    if (can.red)
                    {
                        score += 20;
                        popups.Add(new ScorePopup { position = position + Vector3.up * 0.5f,
                            started = Time.unscaledTime });
                    }
                }
            }
            if (can.scored) down++;
        }
        if (!perfect && cans.Count > 0 && down == cans.Count)
        {
            perfect = true;
            score += 50;
            perfectStarted = Time.unscaledTime;
            PlaySound(perfectSound);
        }
    }

    void Update()
    {
        popups.RemoveAll(p => Time.unscaledTime - p.started > 1.3f);
        if (RetryPressed())
        {
            if (session != null) StopCoroutine(session);
            running = false;
            charging = false;
            if (!kicking) PoseLeg(restKnee, restFoot, 0);
            session = StartCoroutine(PlaySession());
        }
        if (EscapePressed())
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            charging = false;
            if (!kicking) PoseLeg(restKnee, restFoot, 0);
        }
        bool captured = Cursor.lockState == CursorLockMode.Locked;
        if (!captured && MousePressed()) { CaptureMouse(); return; }
        if (captured) UpdateThirdPersonAim();
        preview.enabled = captured && running && !kicking && shots > 0 && Time.time >= nextShotTime;
        if (!running || shots <= 0 || kicking || !captured) return;
        readyBall.SetActive(true);
        if (Time.time >= nextShotTime && MousePressed())
        {
            charging = true;
            charge = 0;
        }
        if (charging)
        {
            charge = Mathf.Clamp01(charge + Time.deltaTime / Mathf.Max(0.1f, chargeSeconds));
            float blend = Mathf.SmoothStep(0, 1, charge);
            PoseLeg(Vector3.Lerp(restKnee, windKnee, blend), Vector3.Lerp(restFoot, windFoot, blend), -35 * blend);
            if (MouseReleased())
            {
                charging = false;
                kickRoutine = StartCoroutine(KickAnimation());
            }
        }
        Vector3 velocity = ShotVelocity(charging ? charge : 0.5f);
        float duration = 12 / velocity.z;
        for (int i = 0; i < preview.positionCount; i++)
        {
            float t = duration * i / (preview.positionCount - 1);
            preview.SetPosition(i, kickPosition + velocity * t + Physics.gravity * (0.5f * t * t));
        }
    }

    Vector3 ShotVelocity(float power)
    {
        float forwardSpeed = Mathf.Max(5, Mathf.Lerp(minimumSpeed, maximumSpeed, power));
        float time = (aimPoint.z - kickPosition.z) / forwardSpeed;
        return (aimPoint - kickPosition - Physics.gravity * (0.5f * time * time)) / time;
    }

    void Shoot(Vector3 velocity)
    {
        GameObject ball = Shape("Kick Ball", PrimitiveType.Sphere, kickPosition,
            Vector3.one * 0.7f, white, world);
        Rigidbody body = ball.AddComponent<Rigidbody>();
        body.mass = 2;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.AddForce(velocity, ForceMode.VelocityChange);
        ball.AddComponent<KickingBallImpact>().game = this;
        PlaySound(kickSound);
        balls.Add(ball);
        Destroy(ball, 8);
        shots--;
        hasShot = true;
        nextShotTime = Time.time + 0.45f;
    }

    void ClearWave()
    {
        if (kickRoutine != null) StopCoroutine(kickRoutine);
        kickRoutine = null;
        kicking = false;
        PoseLeg(restKnee, restFoot, 0);
        popups.Clear();
        if (soundPlayer != null) soundPlayer.Stop();
        if (wave != null)
        {
            wave.gameObject.SetActive(false);
            Destroy(wave.gameObject);
        }
        carrier = null;
        cans.Clear();
        foreach (GameObject ball in balls)
            if (ball != null) { ball.SetActive(false); Destroy(ball); }
        balls.Clear();
    }

    void OnGUI()
    {
        float scale = Mathf.Max(0.6f, Mathf.Min(Screen.width / 1000f, Screen.height / 650f));
        Matrix4x4 previous = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        GUIStyle text = new GUIStyle(GUI.skin.label) { fontSize = 24 };
        text.normal.textColor = Color.white;
        GUI.Box(new Rect(12, 12, 510, 115), "");
        GUI.Label(new Rect(26, 20, 490, 35), "KICKING TARGETS    SCORE : " + score, text);
        GUI.Label(new Rect(26, 59, 490, 35), "ROUND " + Mathf.Min(round, rounds) + "/" + rounds
            + "    BALLS " + shots + "    TIME " + Mathf.CeilToInt(Mathf.Max(0, remaining)), text);
        GUI.Label(new Rect(26, 95, 500, 28), "Red can: 20 pts   /   All cans: +50 pts", new GUIStyle(GUI.skin.label) { fontSize = 17 });
        float h = Screen.height / scale;
        GUI.Box(new Rect(12, h - 96, 330, 84), "");
        GUIStyle help = new GUIStyle(GUI.skin.label) { fontSize = 15 };
        GUI.Label(new Rect(26, h - 91, 310, 25), "Mouse: Aim   /   Hold click: Charge", help);
        GUI.Label(new Rect(26, h - 67, 310, 25), "Release: Kick   /   Esc: Free cursor", help);
        GUI.Label(new Rect(26, h - 43, 310, 25), "R: Restart   /   POWER " + Mathf.RoundToInt((charging ? charge : 0) * 100) + "%", help);
        if (!string.IsNullOrEmpty(message))
        {
            GUIStyle center = new GUIStyle(text) { fontSize = 32, alignment = TextAnchor.MiddleCenter };
            float width = Screen.width / scale;
            bool showingPerfect = showEffects && Time.unscaledTime - perfectStarted < 3;
            if (!showingPerfect)
            {
                GUI.Box(new Rect((width - 720) / 2, h * 0.3f, 720, 75), "");
                GUI.Label(new Rect((width - 720) / 2, h * 0.3f, 720, 75), message, center);
            }
        }
        if (showEffects) DrawFeedback(scale);
        if (running && Cursor.lockState == CursorLockMode.Locked)
        {
            Vector3 targetScreen = gameCamera.WorldToScreenPoint(aimPoint);
            float cx = targetScreen.x / scale, cy = (Screen.height - targetScreen.y) / scale;
            GUI.DrawTexture(new Rect(cx - 8, cy - 1, 16, 2), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - 1, cy - 8, 2, 16), Texture2D.whiteTexture);
        }
        if (Cursor.lockState != CursorLockMode.Locked)
            GUI.Label(new Rect(26, 138, 600, 35), "Click to capture mouse  /  Esc: Release cursor", text);
        GUI.matrix = previous;
    }

    void DrawFeedback(float scale)
    {
        Color oldColor = GUI.color;
        GUIStyle popupStyle = new GUIStyle(GUI.skin.label)
            { fontSize = 32, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        popupStyle.normal.textColor = new Color(1, 0.85f, 0.2f);
        foreach (ScorePopup popup in popups)
        {
            Vector3 screen = gameCamera.WorldToScreenPoint(popup.position);
            if (screen.z <= 0) continue;
            float age = Time.unscaledTime - popup.started;
            GUI.color = new Color(1, 1, 1, Mathf.Clamp01((1.3f - age) / 0.4f));
            float x = screen.x / scale;
            float y = (Screen.height - screen.y) / scale - age * 55;
            GUI.Label(new Rect(x - 65, y - 25, 130, 60), "+20", popupStyle);
        }
        float elapsed = Time.unscaledTime - perfectStarted;
        if (elapsed >= 0 && elapsed < 3)
        {
            float width = Screen.width / scale;
            float height = Screen.height / scale;
            float alpha = Mathf.Clamp01((3 - elapsed) / 0.5f);
            GUI.color = new Color(1, 0.75f, 0.1f, Mathf.Max(0, 0.18f * (1 - elapsed / 0.35f)));
            GUI.DrawTexture(new Rect(0, 0, width, height), Texture2D.whiteTexture);
            for (int i = 0; i < 48; i++)
            {
                float x = Mathf.Repeat(i * 137.3f + Mathf.Sin(i * 2.1f) * elapsed * 75, width);
                float y = -60 - (i % 7) * 35 + elapsed * (110 + i % 5 * 35);
                GUI.color = new Color(i % 3 == 0 ? 1 : 0.3f, i % 3 == 1 ? 1 : 0.7f,
                    i % 3 == 2 ? 1 : 0.15f, alpha);
                GUI.DrawTexture(new Rect(x, y, 7, 13), Texture2D.whiteTexture);
            }
            GUI.color = new Color(1, 1, 1, alpha);
            GUIStyle banner = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold,
                fontSize = Mathf.RoundToInt(54 + 12 * Mathf.Exp(-elapsed * 6)),
                alignment = TextAnchor.MiddleCenter };
            banner.normal.textColor = new Color(1, 0.85f, 0.2f);
            GUI.Box(new Rect((width - 650) / 2, height * 0.28f, 650, 120), "");
            GUI.Label(new Rect((width - 650) / 2, height * 0.28f, 650, 80), "PERFECT!", banner);
            banner.fontSize = 27;
            GUI.Label(new Rect((width - 650) / 2, height * 0.28f + 75, 650, 40), "ALL CANS DOWN   +50", banner);
        }
        GUI.color = oldColor;
    }

    Vector2 LookDelta()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
#else
        return new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 10;
#endif
    }
    bool MousePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0);
#endif
    }
    bool MouseReleased()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame;
#else
        return Input.GetMouseButtonUp(0);
#endif
    }
    bool RetryPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.R);
#endif
    }
    bool EscapePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }
    void OnApplicationFocus(bool focused)
    {
        if (!focused)
        {
            charging = false;
            if (!kicking && boot != null) PoseLeg(restKnee, restFoot, 0);
        }
    }
    void OnDestroy()
    {
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
        if (world != null) Destroy(world.gameObject);
        foreach (Material material in materials) if (material != null) Destroy(material);
        foreach (AudioClip clip in generatedClips) if (clip != null) Destroy(clip);
    }
}
