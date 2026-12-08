using UnityEngine;

// ネタ1つ分。パラメーターと、強調表示・選択状態の見た目を担当する
public class Neta : MonoBehaviour
{
    [Header("見た目の設定")]
    [SerializeField] float hoverScale = 1.15f;   // カーソルが乗ったときの拡大率
    [SerializeField] bool canRotate = true;      // 向き固定のネタは false にする
    [SerializeField] Transform model;            // 見た目と当たり判定をまとめた子（原点がずれているモデルを、中心に合わせるために使う）
    [SerializeField] Transform pivotMarker;      // 原点にしたい位置の目印（空なら、モデルの見た目の中心）

    [Header("パラメーター")]
    [SerializeField] int price = 100;            // 値段（メイクの予算に使う）
    [SerializeField] float weight = 1f;          // 重さ（寿司の操作性に効く。軽いほど、動かしやすい。プレイヤーには、見せない）
    [SerializeField] float attack = 10f;         // 攻撃力（ぶつかった相手のネタの、耐久力を削る量）
    [SerializeField] float durability = 30f;     // 耐久力（0になったら、外れる）
    [SerializeField] float freshness = 30f;      // 鮮度（時間とともに減って、0になったら、外れる）
    [SerializeField] float freshnessDecay = 1f;  // 鮮度が減る速さ（1秒あたり）

    public bool CanRotate => canRotate;
    public int Price => price;
    public float Weight => weight;
    public float Attack => attack;
    public float MaxDurability => durability;
    public float MaxFreshness => freshness;

    // バトル中の、今の値（バトルが始まったとき、最大値から始まる）
    public float Durability { get; set; }
    public float Freshness { get; set; }
    public float FreshnessDecay => freshnessDecay;
    public bool IsBroken => Durability <= 0f || Freshness <= 0f;

    // ネタ作りで記録する情報
    public Quaternion PlacedRotation { get; set; } = Quaternion.identity;    // 置いたときの向き
    public Collider[] Cols { get; private set; }                             // 当たり判定（子のコライダーも含む）
    public int PaidPrice { get; set; } = -1;                                 // メイクで払った値段（-1 = 記録なし）
    public string TypeId { get; set; }                                       // ネタの種類（同じ種類かどうかの判定用）
    public string TypeKey => string.IsNullOrEmpty(TypeId) ? name.Replace("(Clone)", "").Trim() : TypeId;
    public bool SupportKnown { get; set; }                                   // 乗っているものを、記録済みか
    public bool OnShari { get; set; }                                        // シャリに乗っている
    public Neta[] Supporters { get; set; }                                   // 下で支えているネタ
    public float ContactArea { get; set; } = -1f;                            // 置いたときの接地面積（-1 = 測っていない）
    public float ContactRatio { get; set; } = 1f;                            // 底面のうち、支えられている割合（0〜1）

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    Renderer[] rends;
    Color[] baseColors;
    Vector3 baseScale;
    bool hover;
    bool selected;
    bool invalid;

    void Awake()
    {
        CenterModelNow();      // 大きさや位置を変えても、実行時に必ず原点に合わせる

        rends = GetComponentsInChildren<Renderer>();
        baseScale = transform.localScale;
        Cols = GetComponentsInChildren<Collider>();
        ResetStats();

        // .material で、ネタごとにマテリアルのコピーを作る（色の変更が、ほかのネタに影響しない）
        baseColors = new Color[rends.Length];
        for (int i = 0; i < rends.Length; i++)
        {
            Material m = rends[i].material;
            baseColors[i] = m.HasProperty(BaseColorId) ? m.GetColor(BaseColorId) : Color.white;
        }
    }

    // バトルの開始時に、耐久力と鮮度を、最大にする
    public void ResetStats()
    {
        Durability = durability;
        Freshness = freshness;
    }

    // 全部のRendererをまとめた大きさ
    public Bounds Bounds
    {
        get
        {
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            return b;
        }
    }

    public void SetHover(bool value)
    {
        hover = value;
        Refresh();
    }

    public void SetSelected(bool value)
    {
        selected = value;
        Refresh();
    }

    // 置けない場所にあるとき true（灰色になる）
    public void SetInvalid(bool value)
    {
        if (invalid == value) return;
        invalid = value;
        Refresh();
    }

    void Refresh()
    {
        transform.localScale = hover ? baseScale * hoverScale : baseScale;

        for (int i = 0; i < rends.Length; i++)
        {
            Material m = rends[i].material;
            if (!m.HasProperty(BaseColorId)) continue;

            Color c = baseColors[i];
            if (selected) c = Color.Lerp(c, Color.white, 0.6f);
            if (invalid) c = Color.Lerp(c, Color.gray, 0.75f);
            m.SetColor(BaseColorId, c);
        }
    }

    // モデルの見た目の中心（目印があれば、その位置）を、このネタの原点に合わせる
    void CenterModelNow()
    {
        if (model == null) return;

        Vector3 center;
        if (pivotMarker != null)
        {
            center = pivotMarker.position;
        }
        else
        {
            var renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            center = b.center;
        }

        model.position += transform.position - center;
        Physics.SyncTransforms();
    }

#if UNITY_EDITOR
    // エディターで、ずれを確認したいとき用（Inspectorの「⋮」から実行する）
    [ContextMenu("モデルの中心を原点に合わせる")]
    void CenterModelInEditor()
    {
        if (model == null) { Debug.LogWarning("Model が空です"); return; }
        UnityEditor.Undo.RecordObject(model, "モデルの中心を原点に合わせる");
        CenterModelNow();
    }
#endif
}