using UnityEngine;

// バトルの調整用の設定（シーンに1つ置く）。Inspectorで、再生中も変えられる
public class BattleTuning : MonoBehaviour
{
    public static BattleTuning Instance { get; private set; }

    [Header("ネタの接地面で、外れやすさを変える")]
    public bool useContactArea = true;                      // オン・オフ
    [Range(0f, 1f)] public float contactInfluence = 1f;     // 効き具合（0 = 効かない、1 = 全部効く）
    public float referenceArea = 0.6f;                      // 「ふつう」とみなす接地面積（これと同じなら、倍率は 1）
    public float minArea = 0.05f;                           // 接地面積の下限（測り誤りで、外れすぎないため）
    public float minFactor = 0.6f;                          // 接地面が広いとき、外れにくくなる限界
    public float maxFactor = 2.0f;                          // 接地面が狭いとき、外れやすくなる限界

    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }
}