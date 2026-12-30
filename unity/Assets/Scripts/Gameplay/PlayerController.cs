using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hexwrath.Gameplay
{
    /// <summary>
    /// Birinci şahıs karakter kontrolcüsü (yatay mobil). CharacterController + kamerapivot.
    /// Girdi: SetMoveInput (joystick), AddLook (sağ taraf sürükleme / nişan sürükleme).
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        public CharacterController Controller;
        public Transform CameraPivot;
        public Camera Cam;
        public CameraShake Shake;

        public Vector2 MoveInput { get; private set; }
        public float Yaw;
        public float Pitch;
        public float MoveSpeed = 5.2f;
        public float BlockSpeedMult = 0.55f;
        public float Gravity = -19.5f;
        public bool IsBlocking { get; set; }
        /// <summary>Faz B: zıplama başlangıç hızı (m/s). v0=7.1, g=19.5 → tepe ≈1.29 m.</summary>
        public const float JumpVel = 7.1f;
        /// <summary>Faz B2: çıkıntıya tutunma — ulaşılabilir çıkıntı yüksekliği aralığı (m, ayak hizasından).</summary>
        public const float ClimbMin = 1.2f, ClimbMax = 2.6f;
        bool mantling;
        float mantleT, mantleDur = 0.38f;
        Vector3 mantleFrom, mantleTo;
        /// <summary>Faz B2: tırmanma sayacı (test/telemetri) ve durumu.</summary>
        public int MantleCount { get; private set; }
        public bool IsMantling => mantling;
        float verticalVel;
        float jumpBuffer;
        public bool IsGrounded => Controller != null && Controller.isGrounded;
        public float VerticalVel => verticalVel;
        /// <summary>Faz B: son zıplama/fırlatma sonrası ulaşılan en yüksek konum (kare hızından bağımsız tepe ölçümü).</summary>
        public float PeakY { get; private set; }
        Vector3 horizVel;
        Vector3 impulse;
        float bobPhase;
        float stepDistance;

        // Görünüm modeli (prosedürel eller) + kamera hissi
        public ViewmodelRig Rig;
        float baseFov = 74f;
        float fovPunch;
        float pitchKick;
        float strafeRoll;
        float dip, dipVel;
        bool wasGrounded = true;
        float eyeHeight = 1.66f;

        public static PlayerController Create(GreyboxPalette palette, Vector3 pos, float yawDeg)
        {
            var go = new GameObject("Player");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.38f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.30f;
            cc.slopeLimit = 50f;
            cc.skinWidth = 0.04f;
            cc.minMoveDistance = 0f;

            var pivot = new GameObject("CameraPivot");
            pivot.transform.SetParent(go.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 1.66f, 0f);

            var camGo = new GameObject("MainCamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(pivot.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 74f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 90f;
            cam.clearFlags = CameraClearFlags.Skybox;   // Dalga 25: HDRI gece göğü açık avluda görünür (iç mekânlar tavanla kapalı; skybox yoksa URP renge düşer)
            cam.backgroundColor = new Color(0.045f, 0.038f, 0.065f);
            var urp = cam.GetUniversalAdditionalCameraData();
            urp.renderPostProcessing = true;
            urp.antialiasing = AntialiasingMode.None;
            camGo.AddComponent<AudioListener>();

            var shake = pivot.AddComponent<CameraShake>();

            var pc = go.AddComponent<PlayerController>();
            pc.Controller = cc;
            pc.CameraPivot = pivot.transform;
            pc.Cam = cam;
            pc.Shake = shake;
            pc.Yaw = yawDeg;
            pc.BuildViewmodel(palette);
            return pc;
        }

        void BuildViewmodel(GreyboxPalette palette)
        {
            if (palette == null) return;
            baseFov = Cam.fieldOfView;
            eyeHeight = CameraPivot.localPosition.y;
            Rig = Cam.gameObject.AddComponent<ViewmodelRig>();
            Rig.Build(palette);
        }

        public void SetMoveInput(float x, float y)
        {
            MoveInput = new Vector2(Mathf.Clamp(x, -1f, 1f), Mathf.Clamp(y, -1f, 1f));
        }

        /// <summary>Piksel cinsinden bakış deltası. sens: derece/piksel.</summary>
        public void AddLook(float dxPixels, float dyPixels, float sens = 0.16f)
        {
            Yaw += dxPixels * sens;
            Pitch = Mathf.Clamp(Pitch - dyPixels * sens, -75f, 72f);
        }

        public void AddImpulse(Vector3 velocity)
        {
            impulse += new Vector3(velocity.x, 0f, velocity.z);
        }

        /// <summary>Faz B: zıplama isteği (yere basıyorsa hemen, değilse 0.12 sn tampon).</summary>
        public bool RequestJump()
        {
            if (Controller != null && Controller.isGrounded && verticalVel <= 0.5f)
            {
                verticalVel = JumpVel;
                jumpBuffer = 0f;
                wasGrounded = false;
                dipVel -= 0.9f;
                PeakY = transform.position.y;
                return true;
            }
            jumpBuffer = 0.12f;
            return false;
        }
        /// <summary>Faz B: zıplama pedi fırlatması (yatay itme + dikey hız).</summary>
        public void Launch(Vector3 v)
        {
            verticalVel = Mathf.Max(verticalVel, v.y);
            AddImpulse(new Vector3(v.x, 0f, v.z));
            wasGrounded = false;
            PeakY = transform.position.y;
            PunchFov(3.0f);
        }

        public void Teleport(Vector3 pos, float yawDeg)
        {
            Controller.enabled = false;
            transform.position = pos;
            Yaw = yawDeg;
            transform.rotation = Quaternion.Euler(0f, Yaw, 0f);
            Controller.enabled = true;
            verticalVel = 0f;
            horizVel = Vector3.zero;
            impulse = Vector3.zero;
            mantling = false;
            mantleT = 0f;
            PeakY = pos.y;
        }

        /// <summary>Büyü atışı geri tepmesi: el animasyonu + FOV nabzı + hafif baş kalkışı.</summary>
        public void Recoil(bool left)
        {
            if (Rig != null) Rig.Cast(left);
            PunchFov(2.4f);
            pitchKick += 0.9f;
        }

        /// <summary>FOV nabzı (derece): pozitif genişletir, negatif daraltır; yumuşakça sönümlenir.</summary>
        public void PunchFov(float degrees)
        {
            fovPunch = Mathf.Clamp(fovPunch + degrees, -12f, 12f);
        }

        /// <summary>Ağır atılma geri bildirimi: iki el öne + geniş FOV + kısa yukarı tepme.</summary>
        public void BashFeedback()
        {
            if (Rig != null) Rig.Bash();
            PunchFov(4.2f);
            pitchKick += 1.4f;
        }

        /// <summary>Hasar geri bildirimi: eller sarsılır, kamera geriye yaslanır ve FOV kısılır.</summary>
        public void HurtFeedback()
        {
            if (Rig != null) Rig.Jolt();
            PunchFov(-3.2f);
            pitchKick -= 1.6f;
        }

        public Vector3 Forward => Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward;
        public Vector3 EyePosition => Cam.transform.position;
        public Vector3 AimDirection => Cam.transform.forward;
        public Vector3 Velocity => horizVel + impulse + Vector3.up * verticalVel;

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            // §18d: Zaman Alanı içinde oyuncu %35 yavaşlar
            float speed = MoveSpeed * Hexwrath.Core.RunMods.MoveMult * (IsBlocking ? BlockSpeedMult : 1f) * Hexwrath.Enemies.BossFx.PlayerSlowAt(transform.position);
            Quaternion yawRot = Quaternion.Euler(0f, Yaw, 0f);
            Vector3 wish = yawRot * new Vector3(MoveInput.x, 0f, MoveInput.y);
            if (wish.sqrMagnitude > 1f) wish.Normalize();
            Vector3 targetVel = wish * speed;
            horizVel = Vector3.Lerp(horizVel, targetVel, 1f - Mathf.Exp(-14f * dt));
            impulse = Vector3.Lerp(impulse, Vector3.zero, 1f - Mathf.Exp(-6f * dt));

            // Faz B: Space ile zıplama (dokunmatik düğme RequestJump çağırır)
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.spaceKey.wasPressedThisFrame) RequestJump();
            if (jumpBuffer > 0f)
            {
                jumpBuffer -= dt;
                if (Controller.isGrounded && verticalVel <= 0.5f)
                {
                    verticalVel = JumpVel;
                    jumpBuffer = 0f;
                    wasGrounded = false;
                    dipVel -= 0.9f;
                }
            }
            // Faz B: dikey entegrasyon alt adımlarla (başsız testte kare süresi ~0,25 sn olunca tek adım Euler
            // zıplamayı 0,3 m'de kesiyordu; 20 ms'lik adımlar 1,29 m tepeyi her kare hızında korur)
            // Faz B2: çıkıntıya tutunma / tırmanma (1,2–2,6 m). Zıplarken ya da havada düşerken ileri basılıysa
            // öndeki duvarın üstünde bu aralıkta düz bir çıkıntı varsa karakter yukarı çekilir.
            if (mantling)
            {
                mantleT += Mathf.Min(Time.unscaledDeltaTime, 0.05f) / mantleDur;
                float k = Mathf.Clamp01(mantleT);
                float e = k * k * (3f - 2f * k);
                Vector3 mp = Vector3.Lerp(mantleFrom, mantleTo, e);
                mp.y += Mathf.Sin(k * Mathf.PI) * 0.16f;
                transform.position = mp;
                if (transform.position.y > PeakY) PeakY = transform.position.y;
                if (k >= 1f)
                {
                    mantling = false;
                    mantleT = 0f;
                    Controller.enabled = true;
                    verticalVel = 0f;
                    wasGrounded = true;
                    dipVel -= 0.7f;
                }
                transform.rotation = yawRot;
                return;
            }
            if ((!Controller.isGrounded || jumpBuffer > 0f) && wish.sqrMagnitude > 0.04f && verticalVel < 2.5f)
            {
                if (TryFindLedge(out Vector3 ledge))
                {
                    BeginMantle(ledge);
                    transform.rotation = yawRot;
                    return;
                }
            }
            float remain = dt;
            int guard = 0;
            while (remain > 0.0001f && guard++ < 64)
            {
                float h = Mathf.Min(remain, 0.02f);
                if (Controller.isGrounded && verticalVel < 0f) verticalVel = -2f;
                verticalVel += Gravity * h;
                Vector3 motion = (horizVel + impulse + Vector3.up * verticalVel) * h;
                Controller.Move(motion);
                if (transform.position.y > PeakY) PeakY = transform.position.y;
                remain -= h;
            }

            transform.rotation = yawRot;

            // İniş yayı: havadan sert inişte kamera bir miktar çöker ve yaylanır
            bool grounded = Controller.isGrounded;
            if (grounded && !wasGrounded && verticalVel < -3f)
            {
                dipVel -= Mathf.Min(1.2f, -verticalVel * 0.055f);
            }
            wasGrounded = grounded;

            // Yürüme salınımı
            Vector3 flatVel = new Vector3(horizVel.x, 0f, horizVel.z);
            float sp = flatVel.magnitude;
            if (sp > 0.4f) bobPhase += dt * sp * 1.9f;
            stepDistance += sp * dt;

            // Kamera hissi sönümleri (ölçeksiz zaman: hitstop sırasında da toparlanır)
            float udt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            fovPunch = Mathf.Lerp(fovPunch, 0f, 1f - Mathf.Exp(-9f * udt));
            pitchKick = Mathf.Lerp(pitchKick, 0f, 1f - Mathf.Exp(-8f * udt));
            dipVel += (-dip * 130f - dipVel * 15f) * udt;
            dip += dipVel * udt;
            dip = Mathf.Clamp(dip, -0.28f, 0.1f);
            // Yana eğilme: yatay hız yönüne göre hafif kamera yatışı
            Vector3 localVel = Quaternion.Inverse(yawRot) * flatVel;
            float targetRoll = Mathf.Clamp(-localVel.x / Mathf.Max(1f, MoveSpeed) * 2.6f, -3f, 3f);
            strafeRoll = Mathf.Lerp(strafeRoll, targetRoll, 1f - Mathf.Exp(-7f * udt));

            CameraPivot.localRotation = Quaternion.Euler(Pitch - pitchKick, 0f, strafeRoll);
            CameraPivot.localPosition = new Vector3(0f, eyeHeight + dip, 0f);
        }

        void LateUpdate()
        {
            if (Cam != null) Cam.fieldOfView = baseFov + fovPunch;
        }
        /// <summary>Faz B2: öndeki duvarın üstünde 1,2–2,6 m arasında, üstü boş bir çıkıntı arar.</summary>
        bool TryFindLedge(out Vector3 target)
        {
            target = default;
            if (Controller == null || !Controller.enabled) return false;
            Vector3 origin = transform.position;
            Vector3 fwd = Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward;
            // 1) Göğüs hizasından ileri: duvar var mı?
            Vector3 chest = new Vector3(origin.x, origin.y + 1.15f, origin.z);
            if (!Physics.Raycast(chest, fwd, out RaycastHit hit, 0.95f, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (hit.normal.y > 0.6f) return false;   // baktığımız şey zemin/rampa, duvar değil
            // 2) Duvarın hemen ötesinden aşağı: engelin tepesi
            Vector3 over = hit.point + fwd * (Controller.radius + 0.22f);
            float topY = origin.y + ClimbMax + 0.8f;
            if (!Physics.Raycast(new Vector3(over.x, topY, over.z), Vector3.down, out RaycastHit top, ClimbMax + 1.0f, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (top.normal.y < 0.7f) return false;   // tepesi düz bir yüzey değil
            float rise = top.point.y - origin.y;
            if (rise < ClimbMin || rise > ClimbMax) return false;
            // 3) Çıkıntının üstünde duracak yer boş mu?
            Vector3 dest = new Vector3(over.x, top.point.y + 0.06f, over.z) + fwd * 0.22f;
            Vector3 p0 = dest + Vector3.up * (Controller.radius + 0.08f);
            Vector3 p1 = dest + Vector3.up * (Controller.height - Controller.radius - 0.06f);
            if (Physics.CheckCapsule(p0, p1, Controller.radius * 0.9f, ~0, QueryTriggerInteraction.Ignore)) return false;
            target = dest;
            return true;
        }
        void BeginMantle(Vector3 dest)
        {
            mantling = true;
            mantleT = 0f;
            mantleFrom = transform.position;
            mantleTo = dest;
            MantleCount++;
            verticalVel = 0f;
            horizVel = Vector3.zero;
            impulse = Vector3.zero;
            jumpBuffer = 0f;
            Controller.enabled = false;
            dipVel -= 1.1f;
        }
        /// <summary>§18c Emme: oyuncuyu bir noktaya doğru sabit hızla çeker (duvar/kapı kontrolü CharacterController'da).</summary>
        public void PullToward(Vector3 point, float speed, float dt)
        {
            if (Controller == null || !Controller.enabled) return;
            Vector3 d = point - transform.position;
            d.y = 0f;
            if (d.magnitude < 0.4f) return;
            Controller.Move(d.normalized * (speed * dt));
        }
    }
}
