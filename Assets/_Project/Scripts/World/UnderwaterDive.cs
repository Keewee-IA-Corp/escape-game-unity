using System;
using System.Collections;
using System.Collections.Generic;
using KiriNoShima.Audio;
using KiriNoShima.Core;
using KiriNoShima.Player;
using UnityEngine;

namespace KiriNoShima.World
{
    /// <summary>
    /// Épreuve de l'Eau, seconde partie : sous le ponton.
    /// - <see cref="Dive"/> : une tornade d'eau (effets du pack Namu grossis à l'extrême + entonnoir tourbillonnant) se lève,
    ///   happe le joueur, l'emporte quelques mètres en arrière et le jette dans l'eau. Il se retrouve sous l'eau, face au ponton.
    /// - Sous l'eau : décor activé (coraux, poissons, algues, rayons, reflets), brouillard bleu-vert, sons étouffés.
    ///   Le joueur flotte sur place et regarde autour de lui (<see cref="FirstPersonController.Floating"/>).
    /// - <see cref="Surface"/> : gerbe de bulles, remontée, puis retour debout au bout du ponton (position de départ), face à l'île.
    /// </summary>
    [DefaultExecutionOrder(500)]
    public class UnderwaterDive : MonoBehaviour
    {
        /// <summary>Le joueur est sous l'eau.</summary>
        public static bool Active { get; private set; }
        public static UnderwaterDive Instance { get; private set; }

        [SerializeField] private GameObject content;              // décor sous-marin, inactif en surface
        [SerializeField] private Transform floatPoint;            // œil du joueur sous l'eau (position, orientation)
        [SerializeField] private Transform dropPoint;             // point de chute dans l'eau
        [SerializeField] private Transform spawnPoint;            // retour : bout du ponton (position de départ)
        [SerializeField] private Transform lookTarget;            // retour : regard vers la lanterne runique de l'Eau

        [Header("Tornade (effets du pack, grossis)")]
        [SerializeField] private GameObject beamFx;
        [SerializeField] private GameObject bubblesFx;
        [SerializeField] private GameObject splashFx;
        [SerializeField] private GameObject burstFx;
        [SerializeField] private ParticleSystem bubbleBurst;       // bulles maison (sous l'eau, les effets du pack « à distorsion » noircissent)
        [SerializeField] private Material funnelMaterial;
        [SerializeField] private float beamScale = 1.6f;

        [Header("Ambiance sous-marine")]
        [SerializeField] private Color fogColor = new Color(0.09f, 0.33f, 0.4f);
        [SerializeField] private float fogStart = 0.5f, fogEnd = 19f;
        [SerializeField] private float farClip = 45f;
        [SerializeField] private Color sunTint = new Color(0.55f, 0.86f, 1f);
        [SerializeField] private Color fadeColor = new Color(0.78f, 0.92f, 0.96f);

        public bool Busy { get; private set; }

        private FirstPersonController player;
        private AudioSource loop;
        private Color savedFog, savedBg, savedSun;
        private CameraClearFlags savedClear;
        private float savedFar;
        private float eyeHeight = 1.62f;
        private float bobT;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Active = false; Instance = null; }

        private void Awake()
        {
            Instance = this;
            Active = false;
            if (content != null) content.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            if (Active) { Active = false; AudioManager.WorldDuck = 1f; AudioManager.MusicDuck = 1f; }
        }

        private FirstPersonController Player => player != null ? player : player = FindAnyObjectByType<FirstPersonController>();

        /// <summary>Position du joueur (pieds) sous l'eau.</summary>
        private Vector3 FloatFeet => floatPoint.position - Vector3.up * eyeHeight;

        // ------------------------------------------------------------------ plongée

        /// <summary>La tornade se lève en « from » et emporte le joueur sous l'eau.</summary>
        public void Dive(Vector3 from, Action onUnder = null)
        {
            if (Busy || Active || Player == null) return;
            StartCoroutine(DiveRoutine(from, onUnder));
        }

        private IEnumerator DiveRoutine(Vector3 at, Action onUnder)
        {
            Busy = true;
            var p = Player;
            p.Block();
            eyeHeight = p.CameraPivot.position.y - p.transform.position.y - p.CameraOffset.y;
            at.y = 0f;
            Vector3 start = p.transform.position;
            float yaw0 = p.Yaw, pitch0 = p.Pitch;
            var tornado = new Tornado(this, at);
            var cam = Camera.main != null ? Camera.main.transform : null;
            AudioManager.PlayAt(SynthAudio.Vortex(), at + Vector3.up * 1.5f, 1f, 0f, 45f);

            // 1. La trombe se lève : le joueur se tourne vers elle
            float yawT = YawTo(start, at);
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 1.5f);
                tornado.Update(Mathf.SmoothStep(0f, 1f, t / 1.2f));
                p.SetView(Mathf.LerpAngle(yaw0, yawT, k), Mathf.Lerp(pitch0, -14f, k));
                Shake(p, 0.01f * k);
                yield return null;
            }
            // 2. Elle avance sur le ponton
            Vector3 a = at, b = new Vector3(start.x, 0f, start.z);
            for (float t = 0f; t < 0.9f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 0.9f);
                tornado.Move(Vector3.Lerp(a, b, k)); tornado.Update(1f, cam);
                p.SetView(yawT, Mathf.Lerp(-14f, -24f, k));
                Shake(p, Mathf.Lerp(0.01f, 0.05f, k));
                yield return null;
            }
            // Happé : on est dans la trombe, l'eau tourne tout autour (voile léger)
            EventBus.Publish(new ScreenFadeEvent(fadeColor, 0.35f, 0.3f));
            // 3. Le joueur est soulevé, tourne sur lui-même, et emporté en arrière au-dessus de l'eau
            var drop = dropPoint != null ? dropPoint.position : start + Vector3.back * 4f; drop.y = 0f;
            const float carry = 1.9f;
            for (float t = 0f; t < carry; t += Time.deltaTime)
            {
                float k = t / carry, s = Mathf.SmoothStep(0f, 1f, k);
                var pos = Vector3.Lerp(start, new Vector3(drop.x, start.y, drop.z), s) + Vector3.up * (Mathf.Sin(Mathf.PI * Mathf.Min(1f, k * 1.15f)) * 2.1f);
                p.Place(pos, yawT + 420f * s * s, Mathf.Lerp(-24f, 10f, s));
                tornado.Move(new Vector3(pos.x, 0f, pos.z)); tornado.Update(1f, cam);
                Shake(p, 0.06f);
                yield return null;
            }
            // 4. Chute dans l'eau : gerbe, écran voilé
            Vector3 fallFrom = p.transform.position, fallTo = new Vector3(drop.x, -eyeHeight - 0.3f, drop.z);
            for (float t = 0f; t < 0.35f; t += Time.deltaTime)
            {
                p.Place(Vector3.Lerp(fallFrom, fallTo, (t / 0.35f) * (t / 0.35f)), p.Yaw, Mathf.Lerp(10f, 35f, t / 0.35f));
                yield return null;
            }
            Spawn(splashFx, drop, 3.2f, 6f, clean: true); Spawn(burstFx, drop + Vector3.up * 0.3f, 2.2f, 6f, clean: true);
            AudioManager.PlayAt(SynthAudio.BigSplash(), drop, 1f, 0f, 40f);
            EventBus.Publish(new ScreenFadeEvent(fadeColor, 1f, 0.18f));
            yield return new WaitForSeconds(0.3f);
            tornado.Stop();

            // 5. Sous l'eau, face au ponton
            SetUnderwater(true);
            p.CameraOffset = Vector3.zero;
            p.SetFloating(true);
            p.Place(FloatFeet + Vector3.up * 0.6f, floatPoint.eulerAngles.y, -20f);
            Bubbles(floatPoint.position + floatPoint.forward * 0.6f + Vector3.down * 0.4f, 70);
            AudioManager.PlayAt(SynthAudio.BubbleRise(), floatPoint.position, 0.6f, 0f);
            EventBus.Publish(new ScreenFadeEvent(fadeColor, 0f, 1.6f));
            var from = p.transform.position;
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 2f);
                p.Place(Vector3.Lerp(from, FloatFeet, k), floatPoint.eulerAngles.y, Mathf.Lerp(-20f, floatPoint.eulerAngles.x > 180f ? floatPoint.eulerAngles.x - 360f : floatPoint.eulerAngles.x, k));
                yield return null;
            }
            EventBus.Publish(new ShowMessageEvent("msg.water.under"));
            p.Unblock();
            Busy = false;
            onUnder?.Invoke();
        }

        // ------------------------------------------------------------------ remontée

        /// <summary>Remonte à la surface : le joueur se retrouve debout au bout du ponton, face à l'île.</summary>
        public void Surface(Action onArrived = null)
        {
            if (Busy || !Active || Player == null) return;
            StartCoroutine(SurfaceRoutine(onArrived));
        }

        private IEnumerator SurfaceRoutine(Action onArrived)
        {
            Busy = true;
            var p = Player;
            p.Block();
            Bubbles(p.transform.position + Vector3.up * 0.6f, 90);
            AudioManager.Play2D(SynthAudio.BubbleRise(), 0.8f);
            Vector3 start = p.transform.position;
            float pitch0 = p.Pitch;
            bool faded = false;
            for (float t = 0f; t < 1.7f; t += Time.deltaTime)
            {
                float k = t / 1.7f;
                p.Place(start + Vector3.up * (1.3f * k * k), p.Yaw, Mathf.Lerp(pitch0, -45f, Mathf.SmoothStep(0f, 1f, k)));
                if (!faded && t > 1.1f) { faded = true; EventBus.Publish(new ScreenFadeEvent(fadeColor, 1f, 0.55f)); }
                yield return null;
            }
            yield return new WaitForSeconds(0.2f);
            SetUnderwater(false);
            p.CameraOffset = Vector3.zero;
            p.SetFloating(false);
            var spawn = spawnPoint != null ? spawnPoint.position : start;
            float yaw = lookTarget != null ? YawTo(spawn, lookTarget.position) : 90f;
            p.Teleport(spawn, yaw, -4f);
            AudioManager.PlayAt(SynthAudio.WaterPlop(), spawn + Vector3.down * 0.5f, 0.7f, 0.1f);
            yield return new WaitForSeconds(0.45f);
            EventBus.Publish(new ScreenFadeEvent(fadeColor, 0f, 1.4f));
            yield return new WaitForSeconds(1.2f);
            p.Unblock();
            Busy = false;
            onArrived?.Invoke();
        }

        // ------------------------------------------------------------------ ambiance

        private void SetUnderwater(bool on)
        {
            if (Active == on) return;
            Active = on;
            if (content != null) content.SetActive(on);
            var cam = Camera.main;
            var sun = RenderSettings.sun;
            if (on)
            {
                savedFog = RenderSettings.fogColor;
                if (cam != null) { savedClear = cam.clearFlags; savedBg = cam.backgroundColor; savedFar = cam.farClipPlane; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = fogColor; cam.farClipPlane = farClip; }
                if (sun != null) { savedSun = sun.color; sun.color = savedSun * sunTint; }
                AudioManager.WorldDuck = 0.18f; AudioManager.MusicDuck = 0.6f;
                if (loop == null)
                {
                    loop = gameObject.AddComponent<AudioSource>();
                    loop.clip = SynthAudio.UnderwaterLoop(); loop.loop = true; loop.spatialBlend = 0f; loop.playOnAwake = false;
                }
                loop.volume = 0.75f * AudioManager.CategoryVolume(SoundCategory.Sfx);
                loop.Play();
                ApplyFog();
            }
            else
            {
                RenderSettings.fogColor = savedFog;
                if (cam != null) { cam.clearFlags = savedClear; cam.backgroundColor = savedBg; cam.farClipPlane = savedFar; }
                if (sun != null) sun.color = savedSun;
                AudioManager.WorldDuck = 1f; AudioManager.MusicDuck = 1f;
                if (loop != null) loop.Stop();
            }
        }

        private void ApplyFog()
        {
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;
        }

        private void LateUpdate()
        {
            if (!Active) return;
            ApplyFog();   // après le brouillard de l'île (FogController)
            if (loop != null) loop.volume = 0.75f * AudioManager.CategoryVolume(SoundCategory.Sfx);
            // Flottaison : le joueur ondule doucement
            if (!Busy && Player != null)
            {
                bobT += Time.deltaTime;
                Player.CameraOffset = new Vector3(Mathf.Sin(bobT * 0.53f) * 0.03f, Mathf.Sin(bobT * 0.9f) * 0.05f, 0f);
            }
        }

        // ------------------------------------------------------------------ outils

        private static float YawTo(Vector3 from, Vector3 to) { var d = to - from; return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }

        private static void Shake(FirstPersonController p, float amp)
        {
            float t = Time.time;
            p.CameraOffset = new Vector3((Mathf.PerlinNoise(3.1f, t * 17f) - 0.5f) * 2f * amp, (Mathf.PerlinNoise(8.7f, t * 19f) - 0.5f) * 2f * amp, 0f);
        }

        private void Bubbles(Vector3 at, int count)
        {
            if (bubbleBurst == null) return;
            bubbleBurst.transform.position = at;
            bubbleBurst.Emit(count);
        }

        /// <summary>
        /// Effet du pack, à l'échelle voulue (échelle de référence du pack : 0,3). « clean » : sans les particules
        /// « à distorsion », qui grossies à l'extrême laissent des éclats noirs.
        /// </summary>
        private GameObject Spawn(GameObject prefab, Vector3 pos, float scale, float life = 6f, bool clean = false)
        {
            if (prefab == null) return null;
            var go = Instantiate(prefab, pos, Quaternion.identity);
            go.transform.localScale = Vector3.one * 0.3f * scale;
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>())
            {
                var m = ps.main; m.scalingMode = ParticleSystemScalingMode.Hierarchy;
                var r = ps.GetComponent<ParticleSystemRenderer>();
                if (clean && r != null && r.sharedMaterial != null && r.sharedMaterial.name.Contains("Distortion")) r.enabled = false;
            }
            if (life > 0f) Destroy(go, life);
            return go;
        }

        /// <summary>
        /// Trombe d'eau : entonnoir torsadé qui tourne (maillage fait par code), colonnes d'eau du pack relancées
        /// en boucle et grossies, bulles et éclaboussures au pied.
        /// </summary>
        private class Tornado
        {
            private readonly UnderwaterDive owner;
            private readonly Transform root, funnel, funnel2;
            private readonly Material m1, m2;
            private float nextBeam, nextSplash;
            private readonly List<GameObject> spawned = new List<GameObject>();

            public Tornado(UnderwaterDive owner, Vector3 at)
            {
                this.owner = owner;
                root = new GameObject("WaterTornado").transform;
                root.position = at;
                funnel = MakeFunnel("Funnel", root, 8f, 0.5f, 2.8f, 3, owner.funnelMaterial, out m1);
                funnel2 = MakeFunnel("Funnel_Inner", root, 7f, 0.3f, 1.9f, 4, owner.funnelMaterial, out m2);
                root.localScale = Vector3.one * 0.01f;
            }

            public void Move(Vector3 p) => root.position = p;

            public void Update(float g, Transform cam = null)
            {
                g = Mathf.Max(0.01f, g);
                root.localScale = new Vector3(g, g, g);
                funnel.Rotate(0f, -400f * Time.deltaTime, 0f, Space.Self);
                funnel2.Rotate(0f, -650f * Time.deltaTime, 0f, Space.Self);
                float t = Time.time;
                if (m1 != null) m1.SetTextureOffset("_BaseMap", new Vector2(t * 0.9f, -t * 1.6f));
                if (m2 != null) m2.SetTextureOffset("_BaseMap", new Vector2(-t * 1.3f, -t * 2.2f));
                // Colonnes d'eau du pack, grossies : seulement quand la caméra n'est pas dedans (sinon tout l'écran blanchit)
                bool far = cam == null || new Vector2(cam.position.x - root.position.x, cam.position.z - root.position.z).magnitude > 2.5f;
                if (g > 0.3f && far && t >= nextBeam)
                {
                    nextBeam = t + 0.5f;
                    var b = owner.Spawn(owner.beamFx, root.position, owner.beamScale * g, 3f, clean: true);
                    if (b != null) spawned.Add(b);
                }
                if (g > 0.3f && t >= nextSplash)
                {
                    nextSplash = t + 0.3f;
                    var s = owner.Spawn(owner.splashFx, root.position + new Vector3(UnityEngine.Random.Range(-1.2f, 1.2f), 0f, UnityEngine.Random.Range(-1.2f, 1.2f)), 1.8f * g, 2f, clean: true);
                    if (s != null) spawned.Add(s);
                }
            }

            public void Stop()
            {
                foreach (var s in spawned)
                    if (s != null) foreach (var ps in s.GetComponentsInChildren<ParticleSystem>()) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                UnityEngine.Object.Destroy(root.gameObject, 2.5f);
                funnel.gameObject.SetActive(false); funnel2.gameObject.SetActive(false);
                if (m1 != null) UnityEngine.Object.Destroy(m1, 3f);
                if (m2 != null) UnityEngine.Object.Destroy(m2, 3f);
            }

            /// <summary>Entonnoir ouvert, plus large en haut, strié de spirales ; texture de filets d'eau qui défile.</summary>
            private static Transform MakeFunnel(string name, Transform parent, float height, float r0, float r1, int bands, Material mat, out Material inst)
            {
                const int Sides = 32, Rings = 28;
                var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>(); var col = new List<Color>();
                for (int j = 0; j <= Rings; j++)
                {
                    float h = j / (float)Rings;
                    float r = Mathf.Lerp(r0, r1, h * h);
                    for (int i = 0; i <= Sides; i++)
                    {
                        float a = i / (float)Sides * Mathf.PI * 2f + h * 2.2f;      // torsadé
                        float rr = r * (1f + 0.12f * Mathf.Sin(bands * a + h * 9f));
                        v.Add(new Vector3(Mathf.Cos(a) * rr, h * height - 0.3f, Mathf.Sin(a) * rr));
                        uv.Add(new Vector2(i / (float)Sides * 2f, h * 3f));
                        col.Add(new Color(1f, 1f, 1f, Mathf.Clamp01(h * 5f) * Mathf.Clamp01((1f - h) * 2.5f)));
                    }
                }
                for (int j = 0; j < Rings; j++)
                    for (int i = 0; i < Sides; i++)
                    {
                        int o = j * (Sides + 1) + i, o2 = o + Sides + 1;
                        tri.Add(o); tri.Add(o2); tri.Add(o + 1); tri.Add(o + 1); tri.Add(o2); tri.Add(o2 + 1);
                    }
                var m = new Mesh { name = name };
                m.SetVertices(v); m.SetUVs(0, uv); m.SetColors(col); m.SetTriangles(tri, 0); m.RecalculateNormals();
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = m;
                var mr = go.AddComponent<MeshRenderer>(); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                inst = mat != null ? new Material(mat) : null;
                mr.sharedMaterial = inst;
                return go.transform;
            }
        }
    }
}
