using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// 땅 위에 떠 있는 표시: 넓힐 수 있으면 [+], 확장 중이면 남은 시간, 다 됐으면 체크 말풍선.
/// 누르는 것은 땅(PointerController)이 받으므로 여기서는 보여 주기만 함
public class LandMarkers : MonoBehaviour
{
    class Marker
    {
        public LotView view;
        public RectTransform root;
        public GameObject plus, timer, check;
        public Text time;
    }

    RectTransform layer;
    readonly List<Marker> markers = new List<Marker>();

    public void Init()
    {
        layer = Ui.Rect("Land Markers", Game.I.Screen.Frame);
        layer.anchorMin = Vector2.zero;
        layer.anchorMax = Vector2.one;
        layer.offsetMin = layer.offsetMax = Vector2.zero;
        layer.gameObject.AddComponent<RectMask2D>(); // PC에서 게임 틀 바깥의 여백으로 삐져나오지 않게
        layer.SetAsFirstSibling(); // 다른 모든 UI의 뒤에
        foreach (var view in Game.I.Farm.Lots)
        {
            if (view.Lot.State == LotState.Open) continue;
            var marker = new Marker { view = view, root = Ui.Rect("Marker", layer) };
            Ui.Place(marker.root, Ui.Center, Ui.Center, Vector2.zero, Vector2.zero);

            var plus = Ui.Image("Plus", marker.root, "icon_plus", Color.white);
            Ui.Place(plus.rectTransform, Ui.Center, Ui.Center, Vector2.zero, new Vector2(92f, 92f));
            marker.plus = plus.gameObject;

            var pill = Ui.Image("Timer", marker.root, "ui_fill", Art.Outline);
            Ui.Place(pill.rectTransform, Ui.Center, Ui.Center, Vector2.zero, new Vector2(230f, 60f));
            var clock = Ui.Image("Clock", pill.transform, "icon_clock", Color.white);
            Ui.Place(clock.rectTransform, new Vector2(0f, 0.5f), Ui.Center, new Vector2(16f, 0f), new Vector2(84f, 84f));
            marker.time = Ui.Text("Time", pill.transform, 36, TextAnchor.MiddleCenter, Color.white);
            Ui.Place(marker.time.rectTransform, Ui.Center, Ui.Center, new Vector2(22f, 0f), new Vector2(170f, 46f));
            marker.timer = pill.gameObject;

            var bubble = Ui.Image("Check", marker.root, "bubble", Color.white);
            bubble.preserveAspect = true;
            Ui.Place(bubble.rectTransform, Ui.Center, new Vector2(0.5f, 0f), new Vector2(0f, -40f), new Vector2(150f, 180f));
            var check = Ui.Image("Icon", bubble.transform, "icon_check", Color.white);
            Ui.Place(check.rectTransform, new Vector2(0.5f, 1f), Ui.Center, new Vector2(0f, -72f), new Vector2(88f, 88f));
            marker.check = bubble.gameObject;
            markers.Add(marker);
        }
        LateUpdate();
    }

    void LateUpdate()
    {
        var game = Game.I;
        bool building = game.Farm.Building; // 배치 화면에서는 [+]를 숨김
        foreach (var marker in markers)
        {
            var lot = marker.view.Lot;
            bool plus = !building && game.LandInfo.Lot != lot && game.State.Land.CanExpand(lot);
            marker.plus.SetActive(plus);
            marker.timer.SetActive(lot.State == LotState.Expanding);
            marker.check.SetActive(!building && lot.State == LotState.Ready);
            float scale = Mathf.Clamp(game.Screen.Zoom, 0.8f, 1.3f);
            var spot = game.Screen.WorldToUi(marker.view.Center);
            // 화면 옆에 걸쳐 잘리면 그 땅을 벗어나지 않는 만큼만 안쪽으로 당김
            float edge = game.Screen.Size.x / 2f - (lot.State == LotState.Expanding ? 150f : 60f) * scale;
            float reach = 200f * game.Screen.Zoom;
            spot.x += Mathf.Clamp(Mathf.Clamp(spot.x, -edge, edge) - spot.x, -reach, reach);
            marker.root.anchoredPosition = spot;
            marker.root.localScale = Vector3.one * scale;
            if (lot.State == LotState.Expanding) marker.time.text = CropData.TimeText(lot.SecondsLeft);
            float bounce = Mathf.Abs(Mathf.Sin(Time.time * 3f)) * 14f;
            marker.check.transform.localPosition = new Vector3(0f, -40f + bounce, 0f);
        }
    }
}
