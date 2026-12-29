using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Brings every character to life without animation clips: run cycle with knees and elbows, jumps, a double-jump flip,
    /// sword strikes, blows, talking, and tails, scarves and cloaks that follow the movement.
    /// </summary>
    public class CharacterMotion : MonoBehaviour
    {
        [Header("Rig")]
        public Transform body;      // moves as one piece: bounce, lean, flip
        public Transform torso, head, hat, cape, scarf, pack;
        public Transform armR, foreR, armL, foreL, legR, shinR, legL, shinL;
        public Transform weapon;
        public Transform[] tail;

        [Header("Character")]
        public float strideLength = 1.9f;
        public float turnToCamera = 30f;      // degrees the face turns towards the player
        public float guardArm = 0f;           // resting bend of the weapon arm
        public float heaviness = 1f;          // bosses and brutes move slower and wider
        public bool archer;
        public bool sitting;
        public bool playsFlute;

        private SamuraiCatController _hero;
        private CharacterController _cc;
        private Vector3 _last;
        private float _speed, _vy, _phase, _land, _flip, _strike, _strikeLen, _windup, _hurt, _talk, _yaw, _breath, _airTime;
        private int _strikeKind;
        private bool _grounded = true;
        private Vector2 _drag;                // smoothed velocity that cloth and tail react to
        private float _guardK, _clang, _pushK, _ride, _tilt; private float _scale = 1f, _reach, _hold, _open; private Vector3 _hatHome; private Quaternion _hatTilt = Quaternion.identity; private LineRenderer[] _cords;

        /// <summary>What the hands and head do in films.</summary>
        public enum Act { None, Flute, Bow, Pluck, Harp, Sleep, Reach }

        [Header("Films")]
        public Act act;
        public float kneel, seat;            // 0..1, how far down the body is
        public float sway;                   // 0..1, moves with the lullaby (80 beats a minute)
        public bool filmActor;               // may walk in any direction
        [System.NonSerialized] public bool lifted; // in the air, for those without a controller of their own
        public bool eyesClosed;
        public Transform lids;
        private float _blink = 2f;

        public bool Talking { get; set; }
        /// <summary>1 = blow fully drawn back.</summary>
        public float Windup { set => _windup = value; }
        public Transform LookAt { get; set; }

        private void Awake()
        {
            _hero = GetComponent<SamuraiCatController>();
            _cc = GetComponent<CharacterController>();
            _last = transform.position;
            _breath = transform.position.x * 1.7f;
            if (body != null) _scale = body.localScale.y;
            if (hat != null) _hatHome = hat.localPosition;
        }

        public void Strike(int kind, float seconds = 0.26f) { _strikeKind = kind; _strike = _strikeLen = seconds; _windup = 0f; }
        public void Flip() => _flip = 1f;
        public void Hurt() => _hurt = 1f;
        /// <summary>Something strikes the hat that is held in front.</summary>
        public void Clang(float how) => _clang = how;

        /// <summary>Comes down on both feet.</summary>
        public void Touchdown() => _land = 1f;

        // Hanging from something with both paws. Whoever moves that thing says so anew in every frame.
        private Vector3 _hangAt, _pawR, _pawL, _off, _offWas; private float _there, _grip, _swingBack, _kick; private int _hangFrame = -9;
        /// <summary>at: the place between the shoulders. there: how much of the way from the ground is done. grip: how firmly the paws hold. back: degrees the head swings back. kick: how much the legs struggle.</summary>
        public void HangOn(Vector3 at, Vector3 pawR, Vector3 pawL, float there, float grip, float back, float kick) { _hangAt = at; _pawR = pawR; _pawL = pawL; _there = there; _grip = grip; _swingBack = back; _kick = kick; _hangFrame = Time.frameCount; }

        /// <summary>Bends an arm so that its paw lies on a point.</summary>
        private static void Hold(Transform arm, Transform fore, Vector3 to, Vector3 elbow, float k)
        {
            if (arm == null || fore == null) return; float a = (fore.position - arm.position).magnitude, b = 0.24f * arm.lossyScale.y; Vector3 d = to - arm.position; float r = Mathf.Clamp(d.magnitude, 0.08f, (a + b) * 0.995f); d.Normalize();
            float along = Mathf.Clamp((a * a + r * r - b * b) / (2f * r), -a, a); Vector3 side = Vector3.ProjectOnPlane(elbow, d).normalized, joint = arm.position + d * along + side * Mathf.Sqrt(Mathf.Max(0f, a * a - along * along)), paw = arm.position + d * r;
            Quaternion Bone(Vector3 dir) { dir.Normalize(); return Quaternion.LookRotation(Vector3.ProjectOnPlane(-side, dir), -dir); }
            Quaternion fa = Bone(joint - arm.position), ff = Bone(paw - joint), was = fore.rotation; arm.rotation = Quaternion.Slerp(arm.rotation, fa, k); fore.rotation = Quaternion.Slerp(was, ff, k);
        }

        private static Quaternion E(float x, float y = 0f, float z = 0f) => Quaternion.Euler(x, y, z);

        private static void Pose(Transform t, Quaternion q, float k)
        {
            if (t != null) t.localRotation = Quaternion.Slerp(t.localRotation, q, k);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || body == null) return;
            Vector3 v = (transform.position - _last) / dt; _last = transform.position;
            if (v.sqrMagnitude > 60f * 60f) v = Vector3.zero; // teleport
            float fwd = transform.forward.x >= 0f ? 1f : -1f;
            float along = filmActor ? Vector3.Dot(v, transform.forward) : v.x * fwd;
            _speed = Mathf.Lerp(_speed, Mathf.Abs(filmActor ? along : v.x), 1f - Mathf.Exp(-20f * dt));
            _vy = Mathf.Lerp(_vy, v.y, 1f - Mathf.Exp(-22f * dt));
            bool wasGrounded = _grounded; _grounded = !lifted && (_cc == null || _cc.isGrounded);
            _airTime = _grounded ? 0f : _airTime + dt;
            if (!wasGrounded && _grounded) _land = 1f;
            if (Time.frameCount - _hangFrame > 1) { _there = Mathf.MoveTowards(_there, 0f, dt * 6f); _grip = 0f; }
            Vector3 pull = (_off - _offWas) / dt; _offWas = _off; if (pull.sqrMagnitude > 900f) pull = Vector3.zero; // cloth and tail feel the swing too
            _drag = Vector2.Lerp(_drag, new Vector2(along + pull.x * fwd, v.y + pull.y), 1f - Mathf.Exp(-7f * dt));
            _breath += dt * 2.1f / heaviness;
            _land = Mathf.MoveTowards(_land, 0f, dt * 6.5f); _hurt = Mathf.MoveTowards(_hurt, 0f, dt * 4f);
            _flip = Mathf.MoveTowards(_flip, 0f, dt * 2.6f); _strike = Mathf.MoveTowards(_strike, 0f, dt);
            _talk = Mathf.MoveTowards(_talk, Talking ? 1f : 0f, dt * 5f);

            bool dash = _hero != null && _hero.IsDashing, carried = _hero != null && _hero.IsCarried, riding = carried && _hero.Riding; if (carried) { _grounded = riding; if (riding) _airTime = 0f; } // no feet run on the back of a fish
            _ride = Mathf.MoveTowards(_ride, riding ? 1f : 0f, dt * (riding ? 7f : 9f)); _tilt = Mathf.Lerp(_tilt, riding ? _hero.RideTilt : 0f, 1f - Mathf.Exp(-14f * dt)); float down = Mathf.Max(kneel, _ride);
            bool climb = _hero != null && _hero.IsClimbing; if (climb) { _airTime = 0f; _reach += _hero.ClimbSpeed * dt * 2.1f; }
            _hold = Mathf.MoveTowards(_hold, climb ? 1f : 0f, dt * 9f); bool air = !_grounded && _airTime > 0.06f && !riding && !climb, glide = _hero != null && _hero.IsGliding; _open = Mathf.MoveTowards(_open, glide ? 1f : 0f, dt * (glide ? 6f : 7f)); float hang = Mathf.Sin(Time.time * 2.4f); bool guard = _hero != null && _hero.IsBlocking; _guardK = Mathf.MoveTowards(_guardK, guard ? 1f : 0f, dt * (guard ? 14f : 8f)); _clang = Mathf.MoveTowards(_clang, 0f, dt * 5f);
            float run = Mathf.Clamp01(_speed / 5f) * (air || carried ? 0f : 1f), breathe = Mathf.Sin(_breath); _pushK = Mathf.MoveTowards(_pushK, _hero != null && _hero.IsPushing ? 1f : 0f, dt * 7f); run = Mathf.Max(run, _pushK * Mathf.Clamp01(_speed) * 0.62f);
            // At a walk the hero takes short steps that still reach the ground, instead of a run in slow motion.
            float legs = _hero != null && !air && !carried ? Mathf.Max(run, 0.68f * Mathf.Clamp01(_speed / 0.9f)) : run, stride = _hero != null ? strideLength * Mathf.Lerp(0.62f, 1f, Mathf.InverseLerp(1.2f, 6f, _speed)) : strideLength;
            _phase += _speed * dt / stride * Mathf.PI * 2f;
            float s = Mathf.Sin(_phase), c = Mathf.Cos(_phase), quick = 1f - Mathf.Exp(-22f / heaviness * dt), soft = 1f - Mathf.Exp(-10f * dt);
            float strike = _strikeLen > 0f ? 1f - _strike / _strikeLen : 1f; bool striking = _strike > 0f;
            float swing = striking ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(strike * 1.5f)) : 0f;

            if (lids != null)
            {
                _blink -= dt; if (_blink < -0.12f) _blink = UnityEngine.Random.Range(1.8f, 5.5f);
                bool shut = eyesClosed || act == Act.Sleep || act == Act.Flute || playsFlute || _blink < 0f; lids.localScale = shut ? Vector3.one : Vector3.zero;
            }

            // --- whole body
            float lean = climb ? -4f : glide ? -5f + hang * 6f + Mathf.Clamp(_speed, 0f, 9f) * 1.5f : dash ? 34f : run * 13f + (air ? Mathf.Clamp(-_vy * 0.9f, -12f, 16f) : 0f) - _windup * 12f - _hurt * 20f + _pushK * 19f + _guardK * (7f - _clang * 16f) + (striking ? 14f * swing : 0f);
            lean = Mathf.Lerp(lean, -_swingBack, _there) + _ride * (14f - _tilt * 0.60f);
            float bounce = Mathf.Abs(c) * 0.075f * run + breathe * 0.006f - _land * 0.13f - (sitting ? 0f : 0f);
            body.position -= _off; body.localPosition = Vector3.Lerp(body.localPosition, new Vector3(0f, bounce - (down * 0.33f + seat * 0.50f) * _scale, dash ? 0.1f : 0.06f * _hold), quick);
            _yaw = Mathf.LerpAngle(_yaw, climb ? -fwd * 24f : _there > 0.01f ? fwd * 6f : fwd * (dash || striking ? turnToCamera * 0.45f : turnToCamera), soft);
            float spin = _flip > 0f ? Mathf.SmoothStep(0f, 1f, 1f - _flip) * 360f : 0f;
            body.localRotation = E(0f, _yaw, 0f) * E(Mathf.LerpAngle(0f, lean, 1f) + spin, 0f, 0f);
            float stretch = air ? Mathf.Clamp(Mathf.Abs(_vy) * 0.008f, 0f, 0.10f) : -_land * 0.16f + breathe * 0.008f;
            body.localScale = Vector3.Lerp(body.localScale, new Vector3(1f - stretch * 0.6f, 1f + stretch, 1f - stretch * 0.6f) * _scale, quick);

            // --- spine and head
            float twist = striking ? (_strikeKind == 1 ? Mathf.Lerp(38f, -46f, swing) : _strikeKind == 2 ? 0f : Mathf.Lerp(-40f, 44f, swing)) : -_windup * 26f + s * 9f * run;
            float beat = Time.time * Mathf.PI * 2f / 1.5f, rock = sway * Mathf.Sin(beat * 0.5f) * 5f; bool sleep = act == Act.Sleep;
            Pose(torso, E(run * 5f + breathe * 1.1f + _land * 14f + (_flip > 0f ? 38f : 0f) + down * 9f + (sleep ? 9f + breathe * 2.2f : 0f) - (act == Act.Reach ? 8f : 0f), twist, rock), quick);
            float nod = -run * 9f - (air ? 4f : 0f) - breathe * 1.4f + _talk * Mathf.Sin(Time.time * 9f) * 4f, look = -_yaw * 0.25f - twist * 0.6f;
            if (LookAt != null)
            {
                Vector3 d = LookAt.position - transform.position;
                nod -= Mathf.Clamp(Mathf.Atan2(d.y, Mathf.Abs(d.x) + 0.6f) * Mathf.Rad2Deg * 0.5f, -18f, 18f);
            }
            if (sleep) nod = 6f + breathe * 3f; else if (act == Act.Reach) nod -= 16f; nod -= 13f * _there + 20f * _ride;
            Pose(head, E(nod + sway * Mathf.Abs(Mathf.Sin(beat * 0.5f)) * 5f, look, _talk * Mathf.Sin(Time.time * 4.3f) * 4f + rock * 0.9f + (sleep ? 17f : 0f)), soft);
            // Every frame begins with the hat on the head. Parachute and shield take it from there, so it can never be left behind in the paws.
            _hatTilt = Quaternion.Slerp(_hatTilt, E(Mathf.Clamp(-_drag.y * 0.8f, -9f, 9f) - run * 3f + (sleep ? -7f : 0f), 0f, Mathf.Sin(_breath * 0.8f) * 1.4f), soft); if (hat != null) { hat.localPosition = _hatHome; hat.localRotation = _hatTilt; hat.localScale = Vector3.one; }

            _off = Vector3.zero; if (_there > 0f && armR != null && armL != null) { _off = (_hangAt - (armR.position + armL.position) * 0.5f) * _there + Vector3.up * (0.24f * Mathf.Sin(_there * Mathf.PI)); body.position += _off; }

            // --- legs
            if (_there > 0.03f) { float kick = Mathf.Sin(Time.time * 17f) * _kick; Pose(legR, E(-52f + kick * 26f, 0f, 5f), quick); Pose(shinR, E(74f - kick * 18f), quick); Pose(legL, E(-12f - kick * 26f, 0f, -5f), quick); Pose(shinL, E(60f + kick * 18f), quick); }
            else if (sitting || seat > 0.45f)
            {
                Pose(legR, E(-84f, 26f, 0f), quick); Pose(legL, E(-84f, -26f, 0f), quick); Pose(shinR, E(118f, 0f, 24f), quick); Pose(shinL, E(118f, 0f, -24f), quick);
            }
            else if (down > 0.02f) { Pose(legR, E(-84f * down, 8f, 0f), quick); Pose(shinR, E(86f * down), quick); Pose(legL, E(10f * down, -8f, 0f), quick); Pose(shinL, E(94f * down), quick); }
            else if (climb)
            {
                float r = Mathf.Sin(_reach), slide = _hero.ClimbSpeed < -3f ? 1f : 0f; // knees out, feet flat on the wall, opposite arm and leg move together
                Pose(legR, E(-74f - r * 26f + slide * 18f, 24f, 0f), quick); Pose(shinR, E(96f + r * 24f, 0f, 0f), quick); Pose(legL, E(-74f + r * 26f + slide * 18f, -24f, 0f), quick); Pose(shinL, E(96f - r * 24f, 0f, 0f), quick);
            }
            else if (dash) { Pose(legR, E(-38f), quick); Pose(shinR, E(26f), quick); Pose(legL, E(52f), quick); Pose(shinL, E(20f), quick); }
            else if (_flip > 0.12f) { Pose(legR, E(-98f), quick); Pose(shinR, E(112f), quick); Pose(legL, E(-92f), quick); Pose(shinL, E(118f), quick); }
            else if (glide) { Pose(legR, E(-30f + hang * 12f, 0f, 4f), quick); Pose(shinR, E(46f - hang * 8f), quick); Pose(legL, E(2f - hang * 14f, 0f, -4f), quick); Pose(shinL, E(34f + hang * 8f), quick); }
            else if (air)
            {
                float up = Mathf.InverseLerp(-9f, 9f, _vy);
                Pose(legR, E(Mathf.Lerp(-26f, -66f, up)), quick); Pose(shinR, E(Mathf.Lerp(34f, 84f, up)), quick); Pose(legL, E(Mathf.Lerp(-8f, 26f, up)), quick); Pose(shinL, E(Mathf.Lerp(24f, 38f, up)), quick);
            }
            else
            {
                float stance = (1f - legs) * (3f + 6f * (heaviness - 1f)) + _windup * 10f;
                Pose(legR, E(-s * 46f * legs - _land * 42f - stance, 0f, 3f), quick); Pose(legL, E(s * 46f * legs - _land * 42f + stance, 0f, -3f), quick);
                Pose(shinR, E(Mathf.Max(0f, c) * 78f * legs + _land * 78f + 5f), quick); Pose(shinL, E(Mathf.Max(0f, -c) * 78f * legs + _land * 78f + 5f), quick);
            }

            // --- arms
            Quaternion ar, fr, al, fl;
            float bow = Mathf.Sin(beat * 0.5f);
            if (act == Act.Bow) { al = E(-62f, 18f, -14f); fl = E(-96f, 24f, 0f); ar = E(-46f, -26f + bow * 16f, 24f); fr = E(-52f, -10f + bow * 20f, 0f); }
            else if (act == Act.Pluck) { float p = Mathf.Abs(Mathf.Sin(beat)); ar = E(-30f, -8f, 20f); fr = E(-82f + p * 20f, -44f, 0f); al = E(-48f, 6f, -34f); fl = E(-74f, 34f, 0f); }
            else if (act == Act.Harp) { ar = E(-46f + bow * 9f, -10f - bow * 12f, 10f); fr = E(-30f - Mathf.Max(0f, Mathf.Sin(beat)) * 26f); al = E(-46f - bow * 9f, 10f - bow * 12f, -10f); fl = E(-30f - Mathf.Max(0f, -Mathf.Sin(beat)) * 26f); }
            else if (sleep) { ar = E(-26f, -16f, 10f); fr = E(-58f, -30f, 0f); al = E(-26f, 16f, -10f); fl = E(-58f, 30f, 0f); }
            else if (act == Act.Reach) { ar = E(-128f + breathe * 3f, -14f, 12f); fr = E(-30f); al = E(-128f - breathe * 3f, 14f, -12f); fl = E(-30f); }
            else if (playsFlute || act == Act.Flute) { ar = E(-58f, -24f, 16f); fr = E(-78f, -28f, 0f); al = E(-66f, 34f, -10f); fl = E(-70f, 46f, 0f); }
            else if (striking && !archer)
            {
                if (_strikeKind == 1) { ar = E(-72f, Mathf.Lerp(-96f, 74f, swing), 10f); fr = E(Mathf.Lerp(-58f, -8f, swing)); }
                else if (_strikeKind == 2) { ar = E(Mathf.Lerp(-196f, -18f, swing), 0f, -6f); fr = E(Mathf.Lerp(-66f, -6f, swing)); }
                else { ar = E(-74f, Mathf.Lerp(82f, -84f, swing), 0f); fr = E(Mathf.Lerp(-62f, -6f, swing)); }
                al = E(24f, 0f, -34f); fl = E(-46f);
            }
            else if (archer)
            {
                float draw = Mathf.Max(_windup, striking ? 1f - swing : 0f);
                al = E(-84f * Mathf.Max(0.55f, draw), 0f, -4f); fl = E(-8f); ar = E(-80f * draw - 12f, 34f * draw, 14f); fr = E(-28f - 104f * draw, -30f * draw, 0f);
            }
            else if (_windup > 0.01f) { ar = E(Mathf.Lerp(-10f, -150f, _windup), 0f, 14f); fr = E(Mathf.Lerp(-30f, -74f, _windup)); al = E(-34f * _windup, 0f, -24f); fl = E(-52f); }
            else if (climb) { float r = Mathf.Sin(_reach); ar = E(-128f + r * 34f, 0f, 12f); fr = E(-44f - r * 26f); al = E(-128f - r * 34f, 0f, -12f); fl = E(-44f + r * 26f); if (_hero.Mantling) { ar = E(-60f, 0f, 14f); al = E(-60f, 0f, -14f); fr = fl = E(-10f); } }
            else if (dash) { ar = E(62f, 0f, 16f); fr = E(-14f); al = E(66f, 0f, -16f); fl = E(-14f); }
            else if (glide) { ar = E(-170f + hang * 4f, 0f, 15f); al = E(-170f - hang * 4f, 0f, -15f); fr = fl = E(-10f); }
            else if (air) { float up = Mathf.InverseLerp(-9f, 9f, _vy); ar = E(Mathf.Lerp(-28f, 26f, up), 0f, Mathf.Lerp(64f, 26f, up)); fr = E(-46f); al = E(Mathf.Lerp(-28f, -58f, up), 0f, Mathf.Lerp(-70f, -28f, up)); fl = E(-50f); }
            else
            {
                float gest = _talk * (0.5f + 0.5f * Mathf.Sin(Time.time * 3.1f));
                ar = E(s * 40f * legs + 4f + breathe * 2f - gest * 38f - kneel * 34f, 0f, 9f + gest * 10f); fr = E(-24f - run * 52f - guardArm - gest * 42f);
                al = E(-s * 40f * legs + 4f + breathe * 2f, 0f, -9f); fl = E(-20f - run * 52f - _talk * 34f * Mathf.Abs(Mathf.Sin(Time.time * 1.9f)));
            }
            if (_guardK > 0.01f && !striking) { al = Quaternion.Slerp(al, E(-74f + _clang * 22f, 6f, -4f), _guardK); fl = Quaternion.Slerp(fl, E(-22f - _clang * 34f), _guardK); ar = Quaternion.Slerp(ar, E(26f, 0f, 20f), _guardK); fr = Quaternion.Slerp(fr, E(-46f), _guardK); }
            if (_pushK > 0.01f && !striking) { al = Quaternion.Slerp(al, E(-104f + s * 5f, 8f, -8f), _pushK); fl = Quaternion.Slerp(fl, E(-14f), _pushK); ar = Quaternion.Slerp(ar, E(-104f - s * 5f, -8f, 8f), _pushK); fr = Quaternion.Slerp(fr, E(-14f), _pushK); }
            if (_ride > 0.01f) { ar = Quaternion.Slerp(ar, E(-34f + breathe * 2f, 0f, 14f), _ride); fr = Quaternion.Slerp(fr, E(-8f), _ride); al = Quaternion.Slerp(al, E(-158f, 6f, -30f), _ride); fl = Quaternion.Slerp(fl, E(-46f, 30f, 0f), _ride); } // one paw on the scales, one on the brim of the hat
            float armK = striking ? 1f - Mathf.Exp(-46f * dt) : quick;
            Pose(armR, ar, armK); Pose(foreR, fr, armK); Pose(armL, al, armK); Pose(foreL, fl, armK);

            if (_grip > 0f) { Vector3 low = -body.up * 0.8f - body.forward * 0.3f; Hold(armR, foreR, _pawR, body.right + low, _grip); Hold(armL, foreL, _pawL, -body.right + low, _grip); }

            if (_hero != null && hat != null) { OpenHat(hang); if (_guardK > 0f) ShieldHat(); }

            // --- cloth and tail lag behind the body
            float wind = Mathf.Sin(Time.time * 2.3f + _breath * 0.2f) * 4f + Mathf.Sin(Time.time * 6.1f) * (1.5f + run * 6f);
            float back = Mathf.Clamp(_drag.x * 4.6f, -20f, 72f), lift = Mathf.Clamp(-_drag.y * 3.2f, -26f, 62f);
            Pose(cape, E(back + lift + wind, Mathf.Sin(Time.time * 1.7f) * 3f, 0f), soft);
            Pose(scarf, E(back * 0.95f + lift + wind * 1.5f, Mathf.Sin(Time.time * 2.9f) * 6f, 0f), soft);
            if (pack != null) pack.localRotation = Quaternion.Slerp(pack.localRotation, E(-Mathf.Abs(c) * 7f * run + _land * 9f), quick);
            if (tail != null)
                for (int i = 0; i < tail.Length; i++)
                {
                    float w = Mathf.Sin(Time.time * (2.4f + run * 4f) - i * 0.75f);
                    Pose(tail[i], E((i == 0 ? 0f : -7f) + w * (4f + i * 2.2f) + Mathf.Clamp(-_drag.y * 1.5f, -16f, 16f) + run * (i == 0 ? 20f : 4f), Mathf.Sin(Time.time * 1.6f - i * 0.6f) * (7f + i * 2f), 0f), soft);
                }
        }

        /// <summary>The straw hat comes off and stands in front of the chest, its point towards the enemy.</summary>
        private void ShieldHat()
        {
            float t = _guardK * _guardK * (3f - 2f * _guardK), size = body.lossyScale.y; Vector3 hand = foreL.TransformPoint(0f, -0.24f, 0.01f), at = hand + body.forward * (0.12f - 0.16f * _clang) * size;
            hat.position = Vector3.Lerp(hat.position, at, t); hat.rotation = Quaternion.Slerp(hat.rotation, body.rotation * E(82f + _clang * 14f, 0f, 0f), t); hat.localScale = Vector3.one * Mathf.Lerp(1f, 1.22f + 0.12f * _clang, t);
        }

        /// <summary>The straw hat leaves the head and opens above it, held by its two cords.</summary>
        private void OpenHat(float hang)
        {
            float t = _open * _open * (3f - 2f * _open); if (weapon != null) weapon.localScale = Vector3.one * Mathf.Max(0.001f, 1f - Mathf.Max(t, _there, _ride)); // the sword rests meanwhile
            if (_cords == null)
            {
                if (t <= 0f) return; _cords = new LineRenderer[4]; var straw = GameFeelManager.FxMaterial(null, 1f, 0f);
                for (int i = 0; i < _cords.Length; i++) { var g = new GameObject("HatCord"); g.transform.SetParent(transform, false); var l = _cords[i] = g.AddComponent<LineRenderer>(); l.sharedMaterial = straw; l.positionCount = 2; l.startWidth = l.endWidth = 0.034f; l.startColor = l.endColor = new Color(0.62f, 0.40f, 0.18f); l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            }
            var own = hat.GetComponentInChildren<Renderer>(); bool seen = own == null || own.enabled; foreach (var l in _cords) l.enabled = t > 0.25f && seen; if (t <= 0f) return;
            float size = body.lossyScale.y; Vector3 r = foreR.TransformPoint(0f, -0.24f, 0.01f), l2 = foreL.TransformPoint(0f, -0.24f, 0.01f), up = body.up, top = (r + l2) * 0.5f + up * (0.40f * size); float puff = 1f + 0.03f * Mathf.Sin(Time.time * 9f);
            hat.position = Vector3.Lerp(head.TransformPoint(_hatHome), top, t); hat.rotation = Quaternion.Slerp(hat.rotation, body.rotation * E(-hang * 4f), t); hat.localScale = new Vector3(puff, 1.08f / puff, puff) * Mathf.Lerp(1f, 1.55f, t);
            for (int i = 0; i < 4; i++) { float s = i < 2 ? 1f : -1f, f = i % 2 == 0 ? 0.62f : -0.62f; _cords[i].SetPosition(0, i < 2 ? r : l2); _cords[i].SetPosition(1, hat.TransformPoint(s * 0.40f, -0.03f, f * 0.50f)); }
        }
    }
}
