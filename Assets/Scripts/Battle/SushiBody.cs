using UnityEngine;
using System.Collections.Generic;

// バトル中の寿司（コマ）。握った寿司の親に付けると、物理で動くコマになる。
[RequireComponent(typeof(Rigidbody))]
public class SushiBody : MonoBehaviour
{
    [SerializeField] int playerIndex;           // 0 = 1P（時計回り）, 1 = 2P（反時計回り）
    [SerializeField] float spinSpeed = 15f;     // 回転の速さ（ラジアン/秒）
    [SerializeField] float moveForce = 60f;     // 左スティックで押す力（重いほど加速しにくい）
    [SerializeField] float maxSpeed = 7f;       // 最高速度
    [SerializeField] float shariMass = 3f;      // 仮: シャリの重さ
    [SerializeField] float netaMass = 1f;       // 仮: ネタ1つの重さ

    [Header("ネタが外れる")]
    [SerializeField] float detachThreshold = 5f;    // この強さ以上でぶつかると、ネタが外れる
    [SerializeField] float detachCooldown = 0.4f;   // 続けて外れすぎないための間隔（秒）
    [SerializeField] float launchSpeed = 6f;        // 外れたネタが飛ぶ速さ
    [SerializeField] float despawnTime = 3f;        // 外れたネタが消えるまでの時間（秒）
    [SerializeField] float damageInterval = 0.4f;     // 同じ寿司同士の、ダメージの間隔（秒）。短い間に何度ぶつかっても、これに1回
    [SerializeField] bool useFreshness = true;        // 鮮度で、外れるか（オン・オフ）
    [SerializeField] float lightnessBoost = 1.0f;     // 軽いネタが多いほど、操作が効く度合い（0 = 関係ない）
    [SerializeField] float referenceNetaWeight = 1f;  // 「ふつう」の、ネタの平均の重さ（これと同じなら、倍率は 1）

    float lastDamageTime = -10f;

    public float Mass => rb.mass;

    Rigidbody rb;
    bool ringOut; 
    float lastDetachTime = -10f;

    //public int HitCount { get; private set; }       // 相手に、ぶつけた回数（時間切れの判定「ぶつけた回数」で使う）
    float lastHitCountTime = -10f;

    [SerializeField] float graceTime = 0.5f;   // 出現してから、この間は、ぶつかってもネタが外れない（秒）

    [Header("寿司同士のぶつかり（コマっぽく弾く）")]
    [SerializeField] float shariBounce = 0.9f;        // シャリ同士の、はね返りの強さ（0 = 押し合い、1 = 完全にはね返る、1より大きいと、勢いが増す）
    [SerializeField] float netaBounce = 0f;           // ネタが当たったときの、はね返りの強さ（今は、そのまま）
    [SerializeField] float minKickSpeed = 2.5f;       // はね返りの、最低の速さ（ゆっくり当たっても、必ず離れる）
    [SerializeField] float bounceCooldown = 0.15f;    // 同じぶつかりで、2回、弾かないための間隔（秒）
    [SerializeField] float stunTime = 0.3f;           // 弾かれたあと、操作が効きにくくなる時間（秒）
    [SerializeField] float stunControl = 0.1f;        // その間の、操作の効き具合（0 = 効かない、1 = いつもどおり）
    [SerializeField] float knockbackMaxSpeed = 14f;   // 弾かれている間の、最高速度
    [SerializeField] float speedBrake = 30f;          // 最高速度を超えた分を、減らす速さ（メートル/秒²）

    float stunUntil;
    float lastBounceTime = -10f;

    [SerializeField] Transform viewCamera;    // この寿司を操作する人が見ているカメラ（空なら、2Pは180度回した向きで操作する）

    float spawnTime;

    [Header("回転量（スタミナ）")]
    [SerializeField] float decayPerSecond = 0.15f;   // 基本の減り方（1秒あたり）
    [SerializeField] float weightDecayFactor = 0.08f;  // 残っているネタの重さの合計 × この値 が、毎秒の減りに足される（0で、重さと無関係）
    [SerializeField] float absorbAmount = 2f;        // ぶつかったとき、速い側から遅い側へ移る量（0で無効）

    float spin;                 // 今の回転量
    float pendingSpinDelta;     // 次の物理更新で反映する、吸収の増減
    float lastAbsorbTime = -10f;

    bool active = true;                              // false になると、操作も回転も止まる
    public bool RingOut => ringOut;
    public bool IsDefeated => initialized && (ringOut || NetaCount == 0 || spin <= 0f);   // 場外、シャリだけ、回転量が0

    // 回転の速さ（今は一定。回転量を入れたら、減っていく値にする）
    public float SpinAmount => spin;
    public float SpinRatio => initialized && spinSpeed > 0f ? spin / spinSpeed : 0f;       // ゲージ用（0〜1）
    public int NetaCount => GetComponentsInChildren<Neta>().Length;

    bool initialized;

    public int PaidPrice { get; set; } = -1;     // メイクで払った値段（-1 = 記録なし）
    public string TypeId { get; set; }           // ネタの種類（同じ種類かどうかの判定用）
    public string TypeKey => string.IsNullOrEmpty(TypeId) ? name.Replace("(Clone)", "").Trim() : TypeId;

    void Awake() { Init(); }

    public void Init()
    {
        if (initialized) return;     // 2回目以降は、何もしない
        initialized = true;

        rb = GetComponent<Rigidbody>();
        spin = spinSpeed;
        spawnTime = Time.time;

        rb.maxAngularVelocity = 100f;           // 初期値は7で、速く回せない
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.linearDamping = 0.5f;

        SetupMass();

        // 回転で床との摩擦が働いて、勝手に動くのを防ぐため、摩擦をゼロにする
        var slippery = new PhysicsMaterial("Slippery")
        {
            dynamicFriction = 0f,
            staticFriction = 0f,
            frictionCombine = PhysicsMaterialCombine.Minimum
        };
        foreach (var col in GetComponentsInChildren<Collider>())
            col.sharedMaterial = slippery;
    }


    // 重さは合計だけ使う。重心と回転軸は、ネタの位置に関係なく、シャリの中心にする
    void SetupMass()
    {
        float total = 0f;

        // ネタ: 1つにつき1回だけ（コライダーが何個あっても）
        foreach (var neta in GetComponentsInChildren<Neta>())
            total += 1f;

        // シャリ: Netaの子ではない、最初のコライダー
        Transform shari = null;
        foreach (var col in GetComponentsInChildren<Collider>())
        {
            if (col.GetComponentInParent<Neta>() != null) continue;
            shari = col.transform;
            break;
        }
        total += shariMass;

        rb.mass = total;

        // シャリの原点が中心にある前提（Unity標準の円柱はOK。モデルに差し替えたら要確認）
        if (shari != null)
            rb.centerOfMass = transform.InverseTransformPoint(shari.position);

        // 回りにくさ（慣性）も、ネタの位置に関係なく、均等にそろえる（偏りで、勝手に動くのを防ぐ）
        float inertia = rb.mass * 0.6f;
        rb.inertiaTensorRotation = Quaternion.identity;
        rb.inertiaTensor = new Vector3(inertia, inertia, inertia);
    }

    void FixedUpdate()
    {
        if (!active || Countdown.InputLocked) return;

        // 吸収で受け取った増減を反映して、自然に減らす（重いほど速く減る）
        spin = Mathf.Clamp(spin + pendingSpinDelta, 0f, spinSpeed);
        pendingSpinDelta = 0f;
        float decay = decayPerSecond + weightDecayFactor * NetaWeightTotal;
        spin = Mathf.Max(0f, spin - decay * Time.fixedDeltaTime);

        // 倒れないように、傾きを毎回ゼロに戻して、水平の回転（Y軸）だけを残す
        rb.rotation = Quaternion.Euler(0f, rb.rotation.eulerAngles.y, 0f);

        // 回転: 上から見て、1Pは時計回り、2Pは反時計回り
        float dir = playerIndex == 0 ? 1f : -1f;
        rb.angularVelocity = new Vector3(0f, dir * spin, 0f);

        // 移動: 左スティックで押す。弾かれた直後は、操作が効きにくい（コマっぽく、はね返る）
        bool stunned = Time.time < stunUntil;
        Vector2 move = PlayerInputs.GetMove(playerIndex);
        float control = stunned ? stunControl : 1f;
        rb.AddForce(ScreenToWorld(move) * (moveForce * control * ControlFactor()), ForceMode.Force);

        // 最高速度: 弾かれている間は高く。超えた分は、急に消さず、少しずつ減らす
        Vector3 v = rb.linearVelocity;
        Vector3 flat = new Vector3(v.x, 0f, v.z);
        float cap = stunned ? knockbackMaxSpeed : maxSpeed;
        if (flat.magnitude > cap)
        {
            float mag = Mathf.MoveTowards(flat.magnitude, cap, speedBrake * Time.fixedDeltaTime);
            flat = flat.normalized * mag;
            rb.linearVelocity = new Vector3(flat.x, v.y, flat.z);
        }
    }

    // 決着がついたあとに、寿司を止める
    public void Stop()
    {
        Init();

        active = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;
    }

    void Update()
    {
        TickFreshness();

        // 場外（床より十分下に落ちた）
        if (!ringOut && transform.position.y < -3f)
        {
            ringOut = true;
            Debug.Log($"{playerIndex + 1}P 場外");
        }
    }

    // ほかの寿司とぶつかったとき
    // ほかの寿司とぶつかったとき
    // ほかの寿司とぶつかったとき
    void OnCollisionEnter(Collision c)
    {
        if (!active) return;

        SushiBody other = c.collider.GetComponentInParent<SushiBody>();
        if (other == null || other == this) return;
        if (Time.time - spawnTime < graceTime) return;     // 出現直後は、重なっていても、何も起こさない

        ContactPoint cp = c.GetContact(0);
        float closing = Mathf.Abs(Vector3.Dot(c.relativeVelocity, cp.normal));   // ぶつかる向きの速さ

        ApplyBounce(cp, other, closing);     // コマっぽく弾く

        // 回転の吸収: 速いほうから遅いほうへ、一定量の回転が移る（反映は次の物理更新）
        if (absorbAmount > 0f && closing >= 2f
            && SpinAmount > other.SpinAmount + 0.01f
            && Time.time - lastAbsorbTime >= detachCooldown)
        {
            float amount = Mathf.Min(absorbAmount, spin);
            pendingSpinDelta -= amount;
            other.pendingSpinDelta += amount;
            lastAbsorbTime = Time.time;
        }

        // ダメージ: 自分のネタが、相手のネタの攻撃力の分だけ、耐久力を削られる
        // 相手側も、自分の OnCollisionEnter で、同じことをする（お互いに、同時に削り合う）
        if (Time.time - lastDamageTime < damageInterval) return;

        // 回転が速いほうは、ダメージを受けない（同じ速さなら、お互いに受ける）
        if (SpinAmount > other.SpinAmount + 0.01f) return;

        Neta defender = FindNearestNeta(cp.point);
        Neta attacker = other.FindNearestNeta(cp.point);
        if (defender == null || attacker == null) return;      // どちらかが、シャリだけなら、ダメージなし

        lastDamageTime = Time.time;
        defender.Durability -= attacker.Attack;
        Debug.Log($"{playerIndex + 1}P {defender.name} の耐久力 {defender.Durability:F0}/{defender.MaxDurability:F0}（相手の {attacker.name} の攻撃力 {attacker.Attack:F0}）");   // 調整用（あとで消す）

        if (defender.IsBroken) DetachWithChain(defender, other, cp.point);
    }


    // ぶつかった点にいちばん近いネタ（子のコライダーも含めて調べる）
    Neta FindNearestNeta(Vector3 point)
    {
        Neta best = null;
        float bestDist = float.MaxValue;

        foreach (var n in GetComponentsInChildren<Neta>())
        {
            foreach (var col in n.Cols)
            {
                float d = (col.ClosestPoint(point) - point).sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = n; }
            }
        }
        return best;
    }

    // ネタを外して、飛ばす
    // ネタを外して飛ばす。乗る先を失ったネタも、いっしょに落とす（空中に残さない）
    void DetachWithChain(Neta first, SushiBody other, Vector3 contactPoint)
    {
        LaunchNeta(first, other, contactPoint, other != null);     // 相手がいない（鮮度切れ）ときは、落ちるだけ

        var floating = FindFloating();
        foreach (var n in floating) LaunchNeta(n, other, contactPoint, false);

        SetupMass();    // 軽くなった分、重さを計算し直す（重心はシャリの中心のまま）

        Debug.Log($"{playerIndex + 1}P のネタが外れた（連鎖で落ちた {floating.Count} 個、残り {NetaCount}）");
        if (NetaCount == 0)
            Debug.Log($"{playerIndex + 1}P はネタが全部外れた（負け）");
    }

    // シャリから、乗り継いでいけないネタ（= 宙に浮いているネタ）を探す
    List<Neta> FindFloating()
    {
        var all = new List<Neta>(GetComponentsInChildren<Neta>());
        var grounded = new HashSet<Neta>();

        bool changed = true;
        while (changed)
        {
            changed = false;
            foreach (var n in all)
            {
                if (grounded.Contains(n)) continue;

                // 記録がないネタ（手で置いたテスト用の寿司など）は、支えられているものとして扱う
                bool ok = !n.SupportKnown || n.OnShari;
                if (!ok && n.Supporters != null)
                    foreach (var s in n.Supporters)
                        if (s != null && grounded.Contains(s)) { ok = true; break; }

                if (ok) { grounded.Add(n); changed = true; }
            }
        }

        var floating = new List<Neta>();
        foreach (var n in all) if (!grounded.Contains(n)) floating.Add(n);
        return floating;
    }

    // ネタを寿司から切り離す（hit = true: ぶつかって弾かれる / false: 支えを失って落ちるだけ）
    void LaunchNeta(Neta neta, SushiBody other, Vector3 contactPoint, bool hit)
    {
        Vector3 dir = neta.transform.position - contactPoint;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f)
            dir = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f));
        dir.Normalize();

        neta.transform.SetParent(null, true);
        var nrb = neta.gameObject.AddComponent<Rigidbody>();
        nrb.mass = neta.Weight;
        nrb.linearDamping = 0.5f;

        if (hit)
        {
            nrb.linearVelocity = rb.linearVelocity + dir * launchSpeed + Vector3.up * (launchSpeed * 0.6f);
            nrb.angularVelocity = Random.insideUnitSphere * 8f;
        }
        else
        {
            nrb.linearVelocity = rb.linearVelocity + dir * (launchSpeed * 0.2f);   // 落ちるだけ
            nrb.angularVelocity = Random.insideUnitSphere * 3f;
        }

        // 外れたネタは、寿司本体とは当たらない（めり込んで暴れるのを防ぐ）
        Collider[] mine = GetComponentsInChildren<Collider>();
        Collider[] theirs = other != null ? other.GetComponentsInChildren<Collider>() : new Collider[0];
        foreach (var nc in neta.GetComponentsInChildren<Collider>())
        {
            foreach (var m in mine) Physics.IgnoreCollision(nc, m);
            foreach (var t in theirs) Physics.IgnoreCollision(nc, t);
        }

        Destroy(neta.gameObject, despawnTime);
    }

    // 重心を黄色い球で表示する（再生中に、寿司を選択したときだけ）
    void OnDrawGizmosSelected()
    {
        if (rb == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(rb.worldCenterOfMass, 0.1f);
    }

    public void SetPlayer(int index) { playerIndex = index; }

    public void SetCamera(Transform cam) { viewCamera = cam; }

    // スティックの入力を、そのプレイヤーの画面（カメラ）の向きに合わせて、ワールドの向きに変える
    Vector3 ScreenToWorld(Vector2 move)
    {
        Vector3 fwd, right;

        if (viewCamera != null)
        {
            // カメラの向きを、水平面に落とす（上下の傾きは、無視する）
            fwd = Vector3.ProjectOnPlane(viewCamera.forward, Vector3.up);
            if (fwd.sqrMagnitude < 0.0001f)
                fwd = Vector3.ProjectOnPlane(viewCamera.up, Vector3.up);   // 真下を向いているとき
            fwd.Normalize();
            right = Vector3.Cross(Vector3.up, fwd);
        }
        else
        {
            // カメラが未設定のとき: 1Pは、そのまま。2Pは、対面から見るので、180度回す
            fwd = playerIndex == 0 ? Vector3.forward : Vector3.back;
            right = playerIndex == 0 ? Vector3.right : Vector3.left;
        }

        return right * move.x + fwd * move.y;
    }

    // コマっぽく弾く: ぶつかった向きに、お互いを、反対向きに押し出す（相手も、自分の側で、同じ大きさを加える）
    void ApplyBounce(ContactPoint cp, SushiBody other, float closing)
    {
        if (Time.time - lastBounceTime < bounceCooldown) return;

        // シャリ同士か、ネタが絡むか で、はね返りの強さを変える
        bool involvesNeta = cp.thisCollider.GetComponentInParent<Neta>() != null
                         || cp.otherCollider.GetComponentInParent<Neta>() != null;
        float e = involvesNeta ? netaBounce : shariBounce;
        if (e <= 0f) return;

        // 押し出す向き: 相手から、自分へ向かう、水平の向き
        Vector3 away = transform.position - other.transform.position;
        away.y = 0f;
        Vector3 n = cp.normal;
        n.y = 0f;
        if (n.sqrMagnitude < 0.0001f) n = away;
        if (Vector3.Dot(n, away) < 0f) n = -n;       // 向きが逆なら、反転する
        if (n.sqrMagnitude < 0.0001f) return;
        n.Normalize();

        // 2つの重さから決まる「換算質量」を使うと、お互いに、同じ大きさの力になる（運動量が保たれる）
        float v = Mathf.Max(closing, minKickSpeed);
        float reduced = rb.mass * other.Mass / (rb.mass + other.Mass);
        float impulse = e * v * reduced;

        rb.AddForce(n * impulse, ForceMode.Impulse);
        stunUntil = Time.time + stunTime;
        lastBounceTime = Time.time;
    }

    // 接地面による、外れやすさの倍率（1より大きい = 外れやすい）
    float ContactFactor(Neta n)
    {
        var t = BattleTuning.Instance;
        if (t == null || !t.useContactArea || n.ContactArea < 0f) return 1f;

        float area = Mathf.Max(n.ContactArea, t.minArea);
        float f = Mathf.Clamp(t.referenceArea / area, t.minFactor, t.maxFactor);
        return Mathf.Lerp(1f, f, t.contactInfluence);
    }

    // 残っているネタの値段の合計（時間切れの判定用）。メイクで払った値段（記録がなければ、定価）
    public int NetaValue
    {
        get
        {
            int sum = 0;
            foreach (var n in GetComponentsInChildren<Neta>())
                sum += n.PaidPrice >= 0 ? n.PaidPrice : n.Price;
            return sum;
        }
    }

    readonly List<Neta> netaBuffer = new List<Neta>();

    // 残っているネタの重さの合計（回転量の減り方に使う）
    public float NetaWeightTotal
    {
        get
        {
            GetComponentsInChildren(netaBuffer);
            float sum = 0f;
            foreach (var n in netaBuffer) sum += n.Weight;
            return sum;
        }
    }

    // 鮮度: 時間とともに減って、0になったら、外れる
    void TickFreshness()
    {
        if (!active || Countdown.InputLocked || !useFreshness) return;

        Neta spoiled = null;
        foreach (var n in GetComponentsInChildren<Neta>())
        {
            n.Freshness -= n.FreshnessDecay * Time.deltaTime;
            if (spoiled == null && n.Freshness <= 0f) spoiled = n;
        }

        if (spoiled != null)
            DetachWithChain(spoiled, null, spoiled.transform.position);
    }

    // 操作性の倍率: ネタが軽いほど、1より大きく（動かしやすく）、重いほど、1より小さく（動かしにくく）なる
    float ControlFactor()
    {
        if (lightnessBoost <= 0f) return 1f;

        var netas = GetComponentsInChildren<Neta>();
        if (netas.Length == 0) return 1f;

        float sum = 0f;
        foreach (var n in netas) sum += n.Weight;
        float avg = sum / netas.Length;

        float f = Mathf.Pow(referenceNetaWeight / Mathf.Max(avg, 0.1f), lightnessBoost);
        return Mathf.Clamp(f, 0.5f, 2f);
    }
}