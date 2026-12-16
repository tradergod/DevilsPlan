using System;
using MindArena.Core;
using MindArena.Core.Protocol;
using MindArena.Core.Update;
using MindArena.Network;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MindArena.UI
{
    /// <summary>
    /// Root Unity entry point. Boots responsive Android 1080x1920 Lobby, GitHub Release Auto-Updater,
    /// bidirectional Online Multiplayer room router, 30-second interactive tutorials, and all 5 MVP Game Views.
    /// </summary>
    public sealed class MindArenaApp : MonoBehaviour
    {
        public MatchMode SelectedMode { get; private set; } = MatchMode.VsAI;
        public MindArenaWebSocketClient NetClient { get; private set; }
        public AppUpdateManager Updater { get; private set; }
        public string ActiveRoomCode { get; private set; } = "";
        public int OnlineSeat { get; private set; } = -1;

        private RectTransform _screenRoot;
        private Text _netStatusText;
        private Text _updateBannerText;
        private InputField _serverUrlInput;
        private InputField _roomCodeInput;
        private MonoBehaviour _activeViewComponent;
        private bool _autoPopupShown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (FindObjectOfType<MindArenaApp>() != null) return;
            var go = new GameObject("MindArenaApp");
            DontDestroyOnLoad(go);
            go.AddComponent<MindArenaApp>();
        }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            EnsureEventSystem();

            NetClient = gameObject.AddComponent<MindArenaWebSocketClient>();
            NetClient.OnConnected += () => UpdateNetStatus("온라인 서버 연결됨 (" + NetClient.ServerUrl + ")", UIFactory.Emerald);
            NetClient.OnDisconnected += msg => UpdateNetStatus("오프라인 / " + msg, UIFactory.TextMuted);
            NetClient.OnJsonMessage += OnServerMessage;

            Updater = gameObject.AddComponent<AppUpdateManager>();
            Updater.OnCheckCompleted += OnUpdateCheckCompleted;

            BuildCanvas();
            ShowLobby();
            Updater.CheckForUpdates();
        }

        private void OnUpdateCheckCompleted(UpdateCheckResult result)
        {
            if (_activeViewComponent == null)
                ShowLobby();

            if (result != null && result.Success && result.UpdateAvailable && !_autoPopupShown)
            {
                _autoPopupShown = true;
                UpdateModalOverlay.Show(_screenRoot.parent, Updater, result.LatestRelease);
            }
        }

        private void EnsureEventSystem()
        {
            if (FindObjectOfType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                DontDestroyOnLoad(es);
            }
        }

        private void BuildCanvas()
        {
            var canvasGo = new GameObject("MindArenaCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            _screenRoot = UIFactory.CreatePanel(canvasGo.transform, "ScreenRoot", UIFactory.BgDark, true);
        }

        public void ShowLobby()
        {
            if (_activeViewComponent != null)
            {
                Destroy(_activeViewComponent);
                _activeViewComponent = null;
            }
            ActiveRoomCode = "";
            OnlineSeat = -1;
            UIFactory.ClearChildren(_screenRoot);

            var vbox = UIFactory.CreateVBox(_screenRoot, "LobbyVBox", 16f, 28);
            UIFactory.Stretch(vbox);

            // Header Banner
            var banner = UIFactory.CreatePanel(vbox, "Header", UIFactory.Panel, false);
            var ble = banner.gameObject.AddComponent<LayoutElement>();
            ble.minHeight = 160f;
            ble.preferredHeight = 160f;
            var title = UIFactory.CreateText(banner, "MIND ARENA : DEVIL'S TABLE", 40, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.anchorMin = new Vector2(0, 0.45f);
            title.rectTransform.anchorMax = new Vector2(1, 0.92f);
            title.rectTransform.offsetMin = Vector2.zero;
            title.rectTransform.offsetMax = Vector2.zero;

            var sub = UIFactory.CreateText(banner, $"v{Updater.CurrentVersion} MVP — 5대 두뇌 서바이벌 멀티플레이어 (AI · 로컬 · 온라인)", 21, UIFactory.TextMuted, TextAnchor.MiddleCenter);
            sub.rectTransform.anchorMin = new Vector2(0, 0.08f);
            sub.rectTransform.anchorMax = new Vector2(1, 0.46f);
            sub.rectTransform.offsetMin = Vector2.zero;
            sub.rectTransform.offsetMax = Vector2.zero;

            // Auto-Update Status & Action Bar
            var updCheck = Updater.LastCheck;
            bool hasNew = updCheck != null && updCheck.Success && updCheck.UpdateAvailable;
            var updRow = UIFactory.CreateHBox(vbox, "UpdateRow", 10f, 64f);
            string updLabel = Updater.IsChecking
                ? $"🔄 최신 버전 확인 중... (현재 v{Updater.CurrentVersion})"
                : (hasNew
                    ? $"🚀 신규 버전 {updCheck.LatestRelease.TagName} 출시! 지금 업데이트 가능"
                    : (updCheck != null && updCheck.Success
                        ? $"✓ 최신 버전입니다 (v{Updater.CurrentVersion})"
                        : $"버전 v{Updater.CurrentVersion} — 업데이트 확인 대기"));

            var updInfoPanel = UIFactory.CreatePanel(updRow, "UpdInfo", hasNew ? new Color32(48, 24, 30, 255) : UIFactory.Panel, false);
            _updateBannerText = UIFactory.CreateText(updInfoPanel, updLabel, 21, hasNew ? UIFactory.Gold : UIFactory.TextMuted, TextAnchor.MiddleLeft, hasNew ? FontStyle.Bold : FontStyle.Normal);
            UIFactory.Stretch(_updateBannerText.rectTransform, 18, 4);

            if (hasNew)
            {
                var uBtn = UIFactory.CreateButton(updRow, "업데이트 설치", UIFactory.Crimson, UIFactory.TextMain,
                    () => UpdateModalOverlay.Show(_screenRoot.parent, Updater, updCheck.LatestRelease), 22, 64f);
                uBtn.GetComponent<LayoutElement>().flexibleWidth = 0.45f;
            }
            else
            {
                var cBtn = UIFactory.CreateButton(updRow, "업데이트 확인", UIFactory.PanelLight, UIFactory.Gold,
                    () =>
                    {
                        _autoPopupShown = false;
                        Updater.CheckForUpdates();
                        if (_updateBannerText != null) _updateBannerText.text = "🔄 GitHub 최신 릴리즈 확인 중...";
                    }, 22, 64f);
                cBtn.GetComponent<LayoutElement>().flexibleWidth = 0.42f;
            }

            // Mode Selector Row
            var modeRow = UIFactory.CreateHBox(vbox, "ModeRow", 10f, 68f);
            UIFactory.CreateButton(modeRow, "AI 대전",
                SelectedMode == MatchMode.VsAI ? UIFactory.Gold : UIFactory.PanelLight,
                SelectedMode == MatchMode.VsAI ? UIFactory.TextDark : UIFactory.TextMain,
                () => { SelectedMode = MatchMode.VsAI; ShowLobby(); }, 24, 68f);

            UIFactory.CreateButton(modeRow, "로컬 2인 (패스앤플레이)",
                SelectedMode == MatchMode.LocalPassAndPlay ? UIFactory.Gold : UIFactory.PanelLight,
                SelectedMode == MatchMode.LocalPassAndPlay ? UIFactory.TextDark : UIFactory.TextMain,
                () => { SelectedMode = MatchMode.LocalPassAndPlay; ShowLobby(); }, 22, 68f);

            UIFactory.CreateButton(modeRow, "온라인 멀티",
                SelectedMode == MatchMode.OnlineMultiplayer ? UIFactory.Emerald : UIFactory.PanelLight,
                SelectedMode == MatchMode.OnlineMultiplayer ? UIFactory.TextDark : UIFactory.TextMain,
                () => { SelectedMode = MatchMode.OnlineMultiplayer; ShowLobby(); }, 24, 68f);

            if (SelectedMode == MatchMode.OnlineMultiplayer)
            {
                var netPanel = UIFactory.CreatePanel(vbox, "NetPanel", UIFactory.Panel, false);
                var nle = netPanel.gameObject.AddComponent<LayoutElement>();
                nle.minHeight = 200f;
                nle.preferredHeight = 200f;
                var nv = UIFactory.CreateVBox(netPanel, "NetVBox", 10f, 14);
                UIFactory.Stretch(nv);

                _serverUrlInput = UIFactory.CreateInputField(nv, "ws://127.0.0.1:8080 (에뮬레이터: ws://10.0.2.2:8080)", 22, 54f);
                _serverUrlInput.text = NetClient.ServerUrl;

                var row2 = UIFactory.CreateHBox(nv, "RoomRow", 10f, 54f);
                _roomCodeInput = UIFactory.CreateInputField(row2, "방 코드 (예: ABCD)", 22, 54f);
                UIFactory.CreateButton(row2, "서버 연결", UIFactory.Blue, UIFactory.TextMain,
                    () => NetClient.Connect(_serverUrlInput.text), 22, 54f);
                UIFactory.CreateButton(row2, "방 참가", UIFactory.Emerald, UIFactory.TextDark,
                    () => NetClient.SendJson(NetProtocol.JoinRoom(_roomCodeInput.text, "Guest")), 22, 54f);

                _netStatusText = UIFactory.CreateText(nv,
                    NetClient.IsConnected ? "온라인 서버 연결됨 — 게임 카드를 눌러 방을 생성하거나 코드로 참가하세요." : "서버 미연결 (server/ 에서 npm start 실행 후 연결)",
                    20, NetClient.IsConnected ? UIFactory.Emerald : UIFactory.TextMuted, TextAnchor.MiddleLeft);
                _netStatusText.gameObject.AddComponent<LayoutElement>().minHeight = 32f;
            }

            AddGameCard(vbox, "1. 벽바둑 2 (Wall Go 2)", "7×7 보드 · 사각(직진)/원형(꺾기) 비대칭 · 벽 부수기 & 영역 점령",
                UIFactory.Blue, () => LaunchGame(GameId.WallGo2, createOnlineRoom: true));

            AddGameCard(vbox, "2. 수식 신호등 (Equation Traffic Light)", "1:1 9칸 수식 워들 · 추측 문법 자유 · 초록/노랑/빨강 연역",
                UIFactory.Emerald, () => LaunchGame(GameId.EquationTrafficLight, createOnlineRoom: true));

            AddGameCard(vbox, "3. 포인트 오목 (Point Gomoku)", "15×15 오목 · 연속 3점 10pt 비밀 배팅 · 동점=비선택자 승 · 정확히 5목",
                UIFactory.Gold, () => LaunchGame(GameId.PointGomoku, createOnlineRoom: true));

            AddGameCard(vbox, "4. 그라데이션 (Gradation)", "대칭 명도 7통(검·진회·연회·흰) · 오름차순 합≤30 · 7라운드 심리전",
                UIFactory.Purple, () => LaunchGame(GameId.Gradation, createOnlineRoom: true));

            AddGameCard(vbox, "5. 저격 홀덤 (Sniper Hold'em)", "40장 덱(무늬X) · 75칩 생존 이탈 · 쇼다운 직전 '족보 저격' 무효화!",
                UIFactory.Crimson, () => LaunchGame(GameId.SniperHoldem, createOnlineRoom: true));
        }

        private void AddGameCard(Transform parent, string title, string desc, Color accent, Action onLaunch)
        {
            var card = UIFactory.CreatePanel(parent, "Card_" + title, UIFactory.Panel, false);
            var le = card.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 148f;
            le.preferredHeight = 148f;

            var strip = UIFactory.CreatePanel(card, "Accent", accent, false);
            strip.anchorMin = new Vector2(0, 0);
            strip.anchorMax = new Vector2(0, 1);
            strip.pivot = new Vector2(0, 0.5f);
            strip.sizeDelta = new Vector2(14, 0);

            var t = UIFactory.CreateText(card, title, 30, UIFactory.TextMain, TextAnchor.MiddleLeft, FontStyle.Bold);
            t.rectTransform.anchorMin = new Vector2(0, 0.52f);
            t.rectTransform.anchorMax = new Vector2(0.76f, 0.94f);
            t.rectTransform.offsetMin = new Vector2(32, 0);
            t.rectTransform.offsetMax = Vector2.zero;

            var d = UIFactory.CreateText(card, desc, 20, UIFactory.TextMuted, TextAnchor.MiddleLeft);
            d.rectTransform.anchorMin = new Vector2(0, 0.08f);
            d.rectTransform.anchorMax = new Vector2(0.76f, 0.52f);
            d.rectTransform.offsetMin = new Vector2(32, 0);
            d.rectTransform.offsetMax = Vector2.zero;

            string btnText = (SelectedMode == MatchMode.OnlineMultiplayer) ? "방 생성" : "플레이";
            var playBtn = UIFactory.CreateButton(card, btnText, accent,
                accent == UIFactory.Gold || accent == UIFactory.Emerald ? UIFactory.TextDark : UIFactory.TextMain,
                onLaunch, 26, 76f);
            var prt = playBtn.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(1, 0.5f);
            prt.anchorMax = new Vector2(1, 0.5f);
            prt.pivot = new Vector2(1, 0.5f);
            prt.anchoredPosition = new Vector2(-20, 0);
            prt.sizeDelta = new Vector2(180, 76);
        }

        public void ShowTutorial(GameId gameId) => TutorialOverlay.Show(_screenRoot.parent, gameId);

        private void LaunchGame(GameId gameId, bool createOnlineRoom)
        {
            if (SelectedMode == MatchMode.OnlineMultiplayer && createOnlineRoom)
            {
                if (!NetClient.IsConnected)
                {
                    UpdateNetStatus("먼저 '서버 연결' 버튼을 눌러 온라인 서버에 접속하세요!", UIFactory.Crimson);
                    return;
                }
                NetClient.SendJson(NetProtocol.CreateRoom(gameId, "Host"));
            }

            if (_activeViewComponent != null) Destroy(_activeViewComponent);
            UIFactory.ClearChildren(_screenRoot);

            switch (gameId)
            {
                case GameId.WallGo2:
                    var wg = _screenRoot.gameObject.AddComponent<WallGo2View>();
                    _activeViewComponent = wg;
                    wg.Initialize(this, _screenRoot, SelectedMode);
                    break;
                case GameId.EquationTrafficLight:
                    var eq = _screenRoot.gameObject.AddComponent<EquationTrafficLightView>();
                    _activeViewComponent = eq;
                    eq.Initialize(this, _screenRoot, SelectedMode);
                    break;
                case GameId.PointGomoku:
                    var pg = _screenRoot.gameObject.AddComponent<PointGomokuView>();
                    _activeViewComponent = pg;
                    pg.Initialize(this, _screenRoot, SelectedMode);
                    break;
                case GameId.Gradation:
                    var gr = _screenRoot.gameObject.AddComponent<GradationView>();
                    _activeViewComponent = gr;
                    gr.Initialize(this, _screenRoot, SelectedMode);
                    break;
                case GameId.SniperHoldem:
                    var sh = _screenRoot.gameObject.AddComponent<SniperHoldemView>();
                    _activeViewComponent = sh;
                    sh.Initialize(this, _screenRoot, SelectedMode);
                    break;
            }

            TutorialOverlay.ShowIfFirstTime(_screenRoot.parent, gameId);
        }

        private void UpdateNetStatus(string msg, Color col)
        {
            if (_netStatusText != null)
            {
                _netStatusText.text = msg;
                _netStatusText.color = col;
            }
        }

        private void OnServerMessage(string json)
        {
            string type = NetProtocol.ReadString(json, "type");
            if (type == "room_created" || type == "room_joined")
            {
                ActiveRoomCode = NetProtocol.ReadString(json, "roomCode");
                OnlineSeat = NetProtocol.ReadInt(json, "seat", 0);
                string gStr = NetProtocol.ReadString(json, "gameId");
                UpdateNetStatus($"방 [{ActiveRoomCode}] 입장 완료 (좌석 P{OnlineSeat + 1})", UIFactory.Emerald);

                if (type == "room_joined" && Enum.TryParse<GameId>(gStr, out var joinedGame))
                {
                    SelectedMode = MatchMode.OnlineMultiplayer;
                    LaunchGame(joinedGame, createOnlineRoom: false);
                }
            }
            else if (type == "state_update")
            {
                ActiveRoomCode = NetProtocol.ReadString(json, "roomCode", ActiveRoomCode);
                OnlineSeat = NetProtocol.ReadInt(json, "seat", OnlineSeat);
                if (_activeViewComponent is IOnlineGameView onlineView)
                    onlineView.OnOnlineStateUpdate(json, OnlineSeat, ActiveRoomCode);
            }
            else if (type == "action_rejected" || type == "error")
            {
                string err = NetProtocol.ReadString(json, "error", NetProtocol.ReadString(json, "message", "서버 오류"));
                UpdateNetStatus("서버 거부: " + err, UIFactory.Crimson);
                if (_activeViewComponent is IOnlineGameView onlineView)
                    onlineView.OnOnlineError(err);
            }
        }

        public void ReturnToLobby(MonoBehaviour activeView)
        {
            if (activeView != null) Destroy(activeView);
            _activeViewComponent = null;
            ShowLobby();
        }
    }
}
