using UnityEngine;

// 今のラウンドの、時間切れの判定ルール（メイクで抽選して、バトルで使う）
public static class RoundRule
{
    public static bool Has { get; private set; }
    public static TimeUpRule Current { get; private set; }

    public static void Draw(RuleSettings settings)
    {
        Current = settings != null ? settings.Choose() : TimeUpRule.NetaCount;
        Has = true;
        Debug.Log($"[RoundRule] 時間切れの判定ルール: {RuleSettings.NameOf(Current)}（開発用のログ。本番では消す）");
    }

    public static void Clear() { Has = false; }

    // 再生を始めるたびに、前回の結果を消す
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() { Has = false; }
}