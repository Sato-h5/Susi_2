using UnityEngine;
using UnityEngine.UI;

// バトル中の、自分の寿司の目印: 自分の画面だけに、自分の寿司の上に、吹き出しを出す
// 寿司が、画面の左半分にいるか、右半分にいるかで、2つの表示を切り替える（見た目は、画像に差し替えられる）
public class SelfMarker : MonoBehaviour
{
    [SerializeField] BattleManager manager;
    [SerializeField] int player;                    // この画面の持ち主（0 = 1P, 1 = 2P）
    [SerializeField] Camera cam;                    // この画面のカメラ
    [SerializeField] RectTransform canvasRect;      // この画面のCanvas
    [SerializeField] Transform stageCenter;         // ステージの中心（空なら、ワールドの原点）
    [SerializeField] RectTransform markerWhenLeft;  // 寿司が、画面の左半分にいるとき（先端が左端の画像）
    [SerializeField] RectTransform markerWhenRight; // 寿司が、画面の右半分にいるとき（先端が右端の画像）
    [SerializeField] float worldHeight = 2.2f;      // 寿司の原点から、目印の先端までの高さ（ワールドの単位）
    [SerializeField] Vector2 screenOffset = Vector2.zero;   // 画面上での微調整（Canvasの単位）
    [SerializeField] float switchMargin = 40f;      // 中心の近くで、ちらつかないための余裕（Canvasの単位）
    [SerializeField] float bobAmount = 12f;         // 上下に揺れる大きさ（0で揺れない）
    [SerializeField] float bobSpeed = 5f;

    bool onLeft;
    bool initialized;

    void Start()
    {
        // 日本語が出るように、フォントを設定する（仮の文字用。画像に替えたら、何も起きない）
        Font font = Font.CreateDynamicFontFromOSFont(new[] { "Yu Gothic UI", "Meiryo UI", "MS Gothic" }, 40);
        foreach (var m in new[] { markerWhenLeft, markerWhenRight })
            if (m != null)
                foreach (var t in m.GetComponentsInChildren<Text>(true)) t.font = font;
    }

    void LateUpdate()
    {
        SushiBody sushi = player == 0 ? manager.Sushi1 : manager.Sushi2;

        // 寿司が落ちた・決着がついたら、消す
        if (sushi == null || sushi.RingOut || manager.Finished) { HideAll(); return; }

        Vector3 spSushi = cam.WorldToScreenPoint(sushi.transform.position + Vector3.up * worldHeight);
        Vector3 center = stageCenter != null ? stageCenter.position : Vector3.zero;
        Vector3 spCenter = cam.WorldToScreenPoint(center);
        if (spSushi.z < 0f) { HideAll(); return; }

        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, spSushi, cam, out Vector2 local);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, spCenter, cam, out Vector2 centerLocal);

        // 中心より左か右かを決める（中心の近くでは、今の状態を保つ）
        float dx = local.x - centerLocal.x;
        if (!initialized) { onLeft = dx < 0f; initialized = true; }
        else if (onLeft && dx > switchMargin) onLeft = false;
        else if (!onLeft && dx < -switchMargin) onLeft = true;

        RectTransform active = onLeft ? markerWhenLeft : markerWhenRight;
        RectTransform other = onLeft ? markerWhenRight : markerWhenLeft;
        if (other != null && other.gameObject.activeSelf) other.gameObject.SetActive(false);
        if (active == null) return;

        Vector2 pos = local + screenOffset + Vector2.up * (Mathf.Sin(Time.time * bobSpeed) * bobAmount);

        // 画面の外に、はみ出さないようにする
        Rect r = canvasRect.rect;
        Vector2 size = active.rect.size;
        Vector2 piv = active.pivot;
        pos.x = Mathf.Clamp(pos.x, r.xMin + size.x * piv.x, r.xMax - size.x * (1f - piv.x));
        pos.y = Mathf.Clamp(pos.y, r.yMin + size.y * piv.y, r.yMax - size.y * (1f - piv.y));

        active.localPosition = pos;
        if (!active.gameObject.activeSelf) active.gameObject.SetActive(true);
    }

    void HideAll()
    {
        if (markerWhenLeft != null && markerWhenLeft.gameObject.activeSelf) markerWhenLeft.gameObject.SetActive(false);
        if (markerWhenRight != null && markerWhenRight.gameObject.activeSelf) markerWhenRight.gameObject.SetActive(false);
    }
}