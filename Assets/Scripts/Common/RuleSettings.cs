using System.Collections.Generic;
using UnityEngine;

// 時間切れの判定ルール
// （回転量は、0になると負けなので、時間切れの判定からは外している）
public enum TimeUpRule
{
    NetaCount,        // 残りのネタの数
    NetaValue,        // 残りのネタの値段の合計
    NetaWeight,       // 残りのネタの重さの合計
    CenterDistance,   // ステージの中央に近いほう
    HitCount,         // 相手に、ぶつけた回数
}

// 判定ルールの設定（アセット1つ。メイクシーンと、バトルシーンの、両方が使う）
[CreateAssetMenu(fileName = "RuleSettings", menuName = "Susi/Rule Settings")]
public class RuleSettings : ScriptableObject
{
    [Header("時間切れの判定ルールを、抽選する")]
    public bool randomTimeUpRule = true;        // オン: 抽選する / オフ: いつも「残りのネタの数」
    public bool allowNetaCount = true;          // 抽選に入れる: 残りのネタの数
    public bool allowNetaValue = true;          // 抽選に入れる: 残りのネタの値段の合計
    public bool allowNetaWeight = true;         // 抽選に入れる: 残りのネタの重さの合計
    public bool allowCenterDistance = true;     // 抽選に入れる: ステージの中央に近いほう
    public bool allowHitCount = true;           // 抽選に入れる: 相手に、ぶつけた回数
    public bool forceRule = false;              // テスト用: オンにすると、下のルールに固定する
    public TimeUpRule forcedRule = TimeUpRule.NetaCount;

    [Header("ルールを、見せる場所")]
    public bool showInMake = true;              // メイクシーンで、ルールを見せる
    public bool showInBattle = true;            // バトル中に、ルールを見せる（決着、時間切れになると、消える）

    // 抽選する
    public TimeUpRule Choose()
    {
        if (forceRule) return forcedRule;
        if (!randomTimeUpRule) return TimeUpRule.NetaCount;

        var pool = new List<TimeUpRule>();
        if (allowNetaCount) pool.Add(TimeUpRule.NetaCount);
        if (allowNetaValue) pool.Add(TimeUpRule.NetaValue);
        if (allowNetaWeight) pool.Add(TimeUpRule.NetaWeight);
        if (allowCenterDistance) pool.Add(TimeUpRule.CenterDistance);
        if (allowHitCount) pool.Add(TimeUpRule.HitCount);
        if (pool.Count == 0) return TimeUpRule.NetaCount;
        return pool[Random.Range(0, pool.Count)];
    }

    public static string NameOf(TimeUpRule rule)
    {
        switch (rule)
        {
            case TimeUpRule.NetaValue: return "残りのネタの値段の合計";
            case TimeUpRule.NetaWeight: return "残りのネタの重さの合計";
            case TimeUpRule.CenterDistance: return "ステージの中央に近いほう";
            case TimeUpRule.HitCount: return "相手にぶつけた回数";
            default: return "残りのネタの数";
        }
    }
}