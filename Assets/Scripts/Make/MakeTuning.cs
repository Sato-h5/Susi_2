using UnityEngine;

// メイクの調整用の設定（シーンに1つ置く）。Inspectorで、再生中も変えられる
public class MakeTuning : MonoBehaviour
{
    public static MakeTuning Instance { get; private set; }

    [Header("同じネタを使うほど、高くなる")]
    public bool sameNetaCostsMore = true;                  // オン・オフ
    [Range(0f, 200f)] public float increasePercent = 30f;  // 同じネタが、すでに1個あるごとに、何%ずつ上がるか
    public int roundTo = 10;                               // 値段を、何円単位に丸めるか

    [Header("ネタのパラメーターを、プレイヤーに見せる")]
    public bool showNetaInfo = true;        // 情報パネルの全体（オフにすると、全部消える）
    public bool showPrice = true;           // 値段
    public bool showAttack = true;          // 攻撃力
    public bool showDurability = true;      // 耐久力
    public bool showFreshness = true;       // 鮮度
    public bool showWeight = true;          // 重さ
    public bool showPriceTag = true;        // ネタの近くに出る、値段の札

    [Header("バーが満タンになる値")]
    public float barMaxPrice = 300f;
    public float barMaxAttack = 25f;
    public float barMaxDurability = 60f;
    public float barMaxFreshness = 60f;
    public float barMaxWeight = 3f;

    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }
}