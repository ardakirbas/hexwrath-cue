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

        float verticalVel;
        Vector3 horizVel;
        Vector3 impulse;
        float bobPhase;
        float stepDistance;

        // Görünüm modeli (eller + blok kalkanı)
        Transform leftHand, rightHand, blockShield;
        Vector3 leftBase, rightBase;
        float leftRecoil, rightRecoil;
        float blockVisual;
        Renderer blockShieldRenderer;

        public static PlayerController Create(GreyboxPalette palette, Vector3 pos, float yawDeg)
        {
            var go = new GameObject("Player");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.38f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.35f;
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
            cam.clearFlags = CameraClearFlags.SolidColor;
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
            Transform camT = Cam.transform;

            leftHand = MakeHand("LeftHandViewmodel", camT, new Vector3(-0.34f, -0.30f, 0.56f), palette, out leftBase);
            rightHand = MakeHand("RightHandViewmodel", camT, new Vector3(0.34f, -0.30f, 0.56f), palette, out rightBase);

            // Blok / parry kalkanı görseli
            var shield = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shield.name = "BlockShield";
            Destroy(shield.GetComponent<Collider>());
            shield.transform.SetParent(camT, false);
            shield.transform.localPosition = new Vector3(-0.06f, -0.08f, 0.78f);
            shield.transform.localScale = new Vector3(1.05f, 0.9f, 0.03f);
            blockShieldRenderer = shield.GetComponent<Renderer>();
            if (blockShieldRenderer != null && palette.fx != null) blockShieldRenderer.sharedMaterial = palette.fx;
            blockShield = shield.transform;
            blockShield.gameObject.SetActive(false);
        }

        static Transform MakeHand(string name, Transform parent, Vector3 localPos, GreyboxPalette palette, out Vector3 basePos)
        {
            var hand = GameObject.CreatePrimitive(PrimitiveType.Cube);
            hand.name = name;
            Destroy(hand.GetComponent<Collider>());
            hand.transform.SetParent(parent, false);
            hand.transform.localPosition = localPos;
            hand.transform.localScale = new Vector3(0.16f, 0.14f, 0.46f);
            var mr = hand.GetComponent<MeshRenderer>();
            if (mr != null && palette.player != null) mr.sharedMaterial = palette.player;
            basePos = localPos;

            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "RuneOrb";
            Destroy(orb.GetComponent<Collider>());
            orb.transform.SetParent(hand.transform, false);
            orb.transform.localPosition = new Vector3(0f, 0.1f, 0.55f);
            orb.transform.localScale = new Vector3(0.55f, 0.62f, 0.22f);
            var omr = orb.GetComponent<MeshRenderer>();
            if (omr != null && palette.fx != null) omr.sharedMaterial = palette.fx;
            return hand.transform;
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
        }

        public void Recoil(bool left)
        {
            if (left) leftRecoil = 1f; else rightRecoil = 1f;
        }

        public Vector3 Forward => Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward;
        public Vector3 EyePosition => Cam.transform.position;
        public Vector3 AimDirection => Cam.transform.forward;
        public Vector3 Velocity => horizVel + impulse + Vector3.up * verticalVel;

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            float speed = MoveSpeed * Hexwrath.Core.RunMods.MoveMult * (IsBlocking ? BlockSpeedMult : 1f);
            Quaternion yawRot = Quaternion.Euler(0f, Yaw, 0f);
            Vector3 wish = yawRot * new Vector3(MoveInput.x, 0f, MoveInput.y);
            if (wish.sqrMagnitude > 1f) wish.Normalize();
            Vector3 targetVel = wish * speed;
            horizVel = Vector3.Lerp(horizVel, targetVel, 1f - Mathf.Exp(-14f * dt));
            impulse = Vector3.Lerp(impulse, Vector3.zero, 1f - Mathf.Exp(-6f * dt));

            if (Controller.isGrounded && verticalVel < 0f) verticalVel = -2f;
            verticalVel += Gravity * dt;

            Vector3 motion = (horizVel + impulse + Vector3.up * verticalVel) * dt;
            Controller.Move(motion);

            transform.rotation = yawRot;
            CameraPivot.localRotation = Quaternion.Euler(Pitch, 0f, 0f);

            // Yürüme salınımı
            Vector3 flatVel = new Vector3(horizVel.x, 0f, horizVel.z);
            float sp = flatVel.magnitude;
            if (sp > 0.4f) bobPhase += dt * sp * 1.9f;
            stepDistance += sp * dt;
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            float bob = Mathf.Sin(bobPhase) * 0.012f * Mathf.Clamp01(new Vector3(horizVel.x, 0f, horizVel.z).magnitude / MoveSpeed);
            float bobY = Mathf.Abs(Mathf.Cos(bobPhase)) * 0.012f * Mathf.Clamp01(new Vector3(horizVel.x, 0f, horizVel.z).magnitude / MoveSpeed);

            leftRecoil = Mathf.Max(0f, leftRecoil - dt * 7f);
            rightRecoil = Mathf.Max(0f, rightRecoil - dt * 7f);

            if (leftHand != null)
                leftHand.localPosition = leftBase + new Vector3(bob, bobY - leftRecoil * 0.06f, -leftRecoil * 0.16f);
            if (rightHand != null)
                rightHand.localPosition = rightBase + new Vector3(bob, bobY - rightRecoil * 0.06f, -rightRecoil * 0.16f);

            blockVisual = Mathf.MoveTowards(blockVisual, IsBlocking ? 1f : 0f, dt * 9f);
            if (blockShield != null)
            {
                bool show = blockVisual > 0.02f;
                if (blockShield.gameObject.activeSelf != show) blockShield.gameObject.SetActive(show);
                if (show)
                {
                    blockShield.localPosition = new Vector3(-0.06f, -0.08f + blockVisual * 0.05f, 0.78f - blockVisual * 0.06f);
                    blockShield.localScale = new Vector3(1.05f, 0.9f, 0.03f) * Mathf.Lerp(0.6f, 1f, blockVisual);
                }
            }
        }
    }
}
