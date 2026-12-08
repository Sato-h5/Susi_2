using UnityEngine;
using UnityEngine.UI;

// ネタの情報パネル: 選んでいるネタ（持っているもの、なければ、カーソルが乗っているもの）の、パラメーターを出す
// 出す・出さないは、MakeTuning で、全体も、項目ごとにも、切り替えられる
public class NetaInfoPanel : MonoBehaviour
{
    [System.Serializable]
    public class Row
    {
        public GameObject root;     // この項目の全体（ラベルも含む。出す・消す）
        public Text value;          // 数値の文字（空でもよい）
        public Image bar;           // バー（Image Type = Filled。空でもよい）
    }

    [SerializeField] GameObject panelRoot;      // パネルの全体
    [SerializeField] Row price;
    [SerializeField] Row attack;
    [SerializeField] Row durability;
    [SerializeField] Row freshness;
    [SerializeField] Row weight;
    [SerializeField] string priceFormat = "{0}円";
    [SerializeField] string numberFormat = "{0:0}";
    [SerializeField] string weightFormat = "{0:0.0}";

    Neta target;
    int targetPrice;

    public void Show(Neta neta, int priceNow) { target = neta; targetPrice = priceNow; }
    public void Hide() { target = null; }

    void Start()
    {
        if (panelRoot == null) return;

        // 日本語が出るように、フォントを設定する（仮の文字用）
        Font font = Font.CreateDynamicFontFromOSFont(new[] { "Yu Gothic UI", "Meiryo UI", "MS Gothic" }, 40);
        foreach (var t in panelRoot.GetComponentsInChildren<Text>(true)) t.font = font;
        panelRoot.SetActive(false);
    }

    void LateUpdate()
    {
        if (panelRoot == null) return;

        var tune = MakeTuning.Instance;
        bool master = target != null && (tune == null || tune.showNetaInfo);
        if (panelRoot.activeSelf != master) panelRoot.SetActive(master);
        if (!master) return;

        Apply(price, tune == null || tune.showPrice, string.Format(priceFormat, targetPrice), targetPrice, tune != null ? tune.barMaxPrice : 300f);
        Apply(attack, tune == null || tune.showAttack, string.Format(numberFormat, target.Attack), target.Attack, tune != null ? tune.barMaxAttack : 25f);
        Apply(durability, tune == null || tune.showDurability, string.Format(numberFormat, target.MaxDurability), target.MaxDurability, tune != null ? tune.barMaxDurability : 60f);
        Apply(freshness, tune == null || tune.showFreshness, string.Format(numberFormat, target.MaxFreshness), target.MaxFreshness, tune != null ? tune.barMaxFreshness : 60f);
        Apply(weight, tune == null || tune.showWeight, string.Format(weightFormat, target.Weight), target.Weight, tune != null ? tune.barMaxWeight : 3f);
    }

    static void Apply(Row row, bool visible, string text, float value, float max)
    {
        if (row == null || row.root == null) return;
        if (row.root.activeSelf != visible) row.root.SetActive(visible);
        if (!visible) return;

        if (row.value != null) row.value.text = text;
        if (row.bar != null) row.bar.fillAmount = Mathf.Clamp01(value / Mathf.Max(max, 0.0001f));
    }
}