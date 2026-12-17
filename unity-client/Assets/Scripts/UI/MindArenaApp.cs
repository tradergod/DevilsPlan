using System;
using MindArena.Core;
using MindArena.Core.Protocol;
using MindArena.Core.UI;
using MindArena.Core.Update;
using MindArena.Network;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MindArena.UI
{
    /// <summary>
    /// Root Unity entry point. Boots responsive Phone & Tablet (Portrait/Landscape, SafeArea, Expand)
    /// Lobby, GitHub Release Auto-Updater, Online Multiplayer router, Visual/Animated Tutorials, and all 5 MVP Game Views.
    /// </summary>
    public sealed class MindArenaApp : MonoBehaviour
    {
        public MatchMode SelectedMode { get; private set; } = MatchMode.VsAI;
        public MindArenaWebSocketClient NetClient { get; private set; }
        public AppUpdateManager Updater { get; private set; }
        public string ActiveRoomCode { get; private set; } = "";
        public int OnlineSeat { get; private set; } = -1;

        private RectTransform _canvasRoot;
        private RectTransform _screenRoot;
        private Text _netStatusText;
        private Text _updateBannerText;
        private InputField _serverUrlInput;
        private InputField _roomCodeInput;
        private MonoBehaviour _activeViewComponent;
        private bool _autoPopupShown;

        private int _lastScreenW;
        private int _lastScreenH;
        private Rect _lastSafeArea;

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
            ApplyResponsiveContentFrame(force: true);
            ShowLobby();
            Updater.CheckForUpdates();
        }

        private void LateUpdate()
        {
            ApplyResponsiveContentFrame(force: false);
        }

        private void ApplyResponsiveContentFrame(bool force)
        {
            if (_screenRoot == null) return;
            int w = Screen.width;
            int h = Screen.height;
            Rect safe = Screen.safeArea;
            if (!force && w == _lastScreenW && h == _lastScreenH && safe == _lastSafeArea) return;

            _lastScreenW = w;
            _lastScreenH = h;
            _lastSafeArea = safe;

            if (w <= 0 || h <= 0) return;

            var (canvasW, canvasH, _) = ResponsiveLayoutMath.ComputeExpandCanvas(w, h);
            var frame = ResponsiveLayoutMath.ComputeContentFrame(w, h, safe.x, safe.y, safe.width, safe.height);

            // Convert canvas-unit LayoutRect into exact normalized anchors on the root Canvas
            float minX = Mathf.Clamp01(frame.X / canvasW);
            float minY = Mathf.Clamp01(frame.Y / canvasH);
            float maxX = Mathf.Clamp01(frame.Right / canvasW);
            float maxY = Mathf.Clamp01(frame.Top / canvasH);

            _screenRoot.anchorMin = new Vector2(minX, minY);
            _screenRoot.anchorMax = new Vector2(maxX, maxY);
            _screenRoot.offsetMin = Vector2.zero;
            _screenRoot.offsetMax = Vector2.zero;
        }

        private void OnUpdateCheckCompleted(UpdateCheckResult result)
        {
            if (_activeViewComponent == null)
                ShowLobby();

            if (result != null && result.Success && result.UpdateAvailable && !_autoPopupShown)
            {
                _autoPopupShown = true;
                UpdateModalOverlay.Show(_canvasRoot, Updater, result.LatestRelease);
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
            _canvasRoot = canvasGo.GetComponent<RectTransform>();

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ResponsiveLayoutMath.ReferenceWidth, ResponsiveLayoutMath.ReferenceHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            // Full-bleed dark backdrop (non-raycast) for wide tablets & notched devices
            UIFactory.CreatePanel(_canvasRoot, "FullBackdrop", UIFactory.BgBackdrop, stretch: true, raycast: false);

            // Responsive centered SafeArea ContentFrame (max width 1080px in canvas units)
            _screenRoot = UIFactory.CreatePanel(_canvasRoot, "ScreenRoot", UIFactory.BgDark, stretch: true, raycast: false);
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

            var (_, vbox) = UIFactory.CreateScrollView(_screenRoot, "LobbyScroll", 16f, 26);

            // Header Banner
            var banner = UIFactory.CreatePanel(vbox, "Header", UIFactory.Panel, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(banner, 152f);

            var title = UIFactory.CreateText(banner, "MIND ARENA : DEVIL'S TABLE", 38, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
            title.rectTransform.anchorMin = new Vector2(0, 0.46f);
            title.rectTransform.anchorMax = new Vector2(1, 0.92f);
            title.rectTransform.offsetMin = new Vector2(18, 0);
            title.rectTransform.offsetMax = new Vector2(-18, 0);

            var sub = UIFactory.CreateText(banner, $"v{Updater.CurrentVersion} — 5대 두뇌 서바이벌 멀티플레이어 (AI · 로컬 · 온라인)", 20, UIFactory.TextMuted, TextAnchor.MiddleCenter, FontStyle.Normal, bestFit: true);
            sub.rectTransform.anchorMin = new Vector2(0, 0.08f);
            sub.rectTransform.anchorMax = new Vector2(1, 0.46f);
            sub.rectTransform.offsetMin = new Vector2(18, 0);
            sub.rectTransform.offsetMax = new Vector2(-18, 0);

            // Auto-Update Status & Action Bar
            var updCheck = Updater.LastCheck;
            bool hasNew = updCheck != null && updCheck.Success && updCheck.UpdateAvailable;
            var updRow = UIFactory.CreateHBox(vbox, "UpdateRow", 10f, 64f);
            string updLabel = Updater.IsChecking
                ? $"최신 버전 확인 중... (현재 v{Updater.CurrentVersion})"
                : (hasNew
                    ? $"신규 버전 {updCheck.LatestRelease.TagName} 출시! 지금 업데이트 가능"
                    : (updCheck != null && updCheck.Success
                        ? $"최신 버전입니다 (v{Updater.CurrentVersion})"
                        : $"버전 v{Updater.CurrentVersion} — 업데이트 확인 대기"));

            var updInfoPanel = UIFactory.CreatePanel(updRow, "UpdInfo", hasNew ? new Color32(48, 24, 30, 255) : UIFactory.Panel, stretch: false, raycast: false);
            var updLe = updInfoPanel.gameObject.AddComponent<LayoutElement>();
            updLe.flexibleWidth = 1f;
            _updateBannerText = UIFactory.CreateText(updInfoPanel, updLabel, 20, hasNew ? UIFactory.Gold : UIFactory.TextMuted, TextAnchor.MiddleLeft, hasNew ? FontStyle.Bold : FontStyle.Normal, bestFit: true);
            UIFactory.Stretch(_updateBannerText.rectTransform, 16, 4);

            if (hasNew)
            {
                var uBtn = UIFactory.CreateButton(updRow, "업데이트 설치", UIFactory.Crimson, UIFactory.TextMain,
                    () => UpdateModalOverlay.Show(_canvasRoot, Updater, updCheck.LatestRelease), 21, 64f);
                var ule = uBtn.GetComponent<LayoutElement>();
                ule.minWidth = 220f;
                ule.preferredWidth = 240f;
                ule.flexibleWidth = 0f;
            }
            else
            {
                var cBtn = UIFactory.CreateButton(updRow, "업데이트 확인", UIFactory.PanelLight, UIFactory.Gold,
                    () =>
                    {
                        _autoPopupShown = false;
                        Updater.CheckForUpdates();
                        if (_updateBannerText != null) _updateBannerText.text = "GitHub 최신 릴리즈 확인 중...";
                    }, 21, 64f);
                var cle = cBtn.GetComponent<LayoutElement>();
                cle.minWidth = 220f;
                cle.preferredWidth = 240f;
                cle.flexibleWidth = 0f;
            }

            // Mode Selector Row
            var modeRow = UIFactory.CreateHBox(vbox, "ModeRow", 10f, 68f);
            UIFactory.CreateButton(modeRow, "AI 대전",
                SelectedMode == MatchMode.VsAI ? UIFactory.Gold : UIFactory.PanelLight,
                SelectedMode == MatchMode.VsAI ? UIFactory.TextDark : UIFactory.TextMain,
                () => { SelectedMode = MatchMode.VsAI; ShowLobby(); }, 23, 68f);

            UIFactory.CreateButton(modeRow, "로컬 2인 (패스앤플레이)",
                SelectedMode == MatchMode.LocalPassAndPlay ? UIFactory.Gold : UIFactory.PanelLight,
                SelectedMode == MatchMode.LocalPassAndPlay ? UIFactory.TextDark : UIFactory.TextMain,
                () => { SelectedMode = MatchMode.LocalPassAndPlay; ShowLobby(); }, 21, 68f);

            UIFactory.CreateButton(modeRow, "온라인 멀티",
                SelectedMode == MatchMode.OnlineMultiplayer ? UIFactory.Emerald : UIFactory.PanelLight,
                SelectedMode == MatchMode.OnlineMultiplayer ? UIFactory.TextDark : UIFactory.TextMain,
                () => { SelectedMode = MatchMode.OnlineMultiplayer; ShowLobby(); }, 23, 68f);

            if (SelectedMode == MatchMode.OnlineMultiplayer)
            {
                var netPanel = UIFactory.CreatePanel(vbox, "NetPanel", UIFactory.Panel, stretch: false, raycast: false);
                UIFactory.SetLayoutHeight(netPanel, 206f);
                var nv = UIFactory.CreateVBox(netPanel, "NetVBox", 10f, 14);
                UIFactory.Stretch(nv);

                _serverUrlInput = UIFactory.CreateInputField(nv, "ws://127.0.0.1:8080 (에뮬레이터: ws://10.0.2.2:8080)", 21, 56f);
                _serverUrlInput.text = NetClient.ServerUrl;

                var row2 = UIFactory.CreateHBox(nv, "RoomRow", 10f, 56f);
                _roomCodeInput = UIFactory.CreateInputField(row2, "방 코드 (예: ABCD)", 21, 56f);
                UIFactory.CreateButton(row2, "서버 연결", UIFactory.Blue, UIFactory.TextMain,
                    () => NetClient.Connect(_serverUrlInput.text), 21, 56f);
                UIFactory.CreateButton(row2, "방 참가", UIFactory.Emerald, UIFactory.TextDark,
                    () => NetClient.SendJson(NetProtocol.JoinRoom(_roomCodeInput.text, "Guest")), 21, 56f);

                _netStatusText = UIFactory.CreateText(nv,
                    NetClient.IsConnected ? "온라인 서버 연결됨 — 게임 카드를 눌러 방을 생성하거나 코드로 참가하세요." : "서버 미연결 (server/ 에서 npm start 실행 후 연결)",
                    19, NetClient.IsConnected ? UIFactory.Emerald : UIFactory.TextMuted, TextAnchor.MiddleLeft, FontStyle.Normal, bestFit: true);
                UIFactory.SetLayoutHeight(_netStatusText, 36f);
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
            var card = UIFactory.CreatePanel(parent, "Card_" + title, UIFactory.Panel, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(card, 146f);

            var strip = UIFactory.CreatePanel(card, "Accent", accent, stretch: false, raycast: false);
            strip.anchorMin = new Vector2(0, 0);
            strip.anchorMax = new Vector2(0, 1);
            strip.pivot = new Vector2(0, 0.5f);
            strip.sizeDelta = new Vector2(14, 0);

            var t = UIFactory.CreateText(card, title, 28, UIFactory.TextMain, TextAnchor.MiddleLeft, FontStyle.Bold, bestFit: true);
            t.rectTransform.anchorMin = new Vector2(0, 0.52f);
            t.rectTransform.anchorMax = new Vector2(1, 0.92f);
            t.rectTransform.offsetMin = new Vector2(30, 0);
            t.rectTransform.offsetMax = new Vector2(-214, 0);

            var d = UIFactory.CreateText(card, desc, 19, UIFactory.TextMuted, TextAnchor.MiddleLeft, FontStyle.Normal, bestFit: true);
            d.rectTransform.anchorMin = new Vector2(0, 0.08f);
            d.rectTransform.anchorMax = new Vector2(1, 0.52f);
            d.rectTransform.offsetMin = new Vector2(30, 0);
            d.rectTransform.offsetMax = new Vector2(-214, 0);

            string btnText = (SelectedMode == MatchMode.OnlineMultiplayer) ? "방 생성" : "플레이";
            var playBtn = UIFactory.CreateButton(card, btnText, accent,
                accent == UIFactory.Gold || accent == UIFactory.Emerald ? UIFactory.TextDark : UIFactory.TextMain,
                onLaunch, 24, 74f);
            var prt = playBtn.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(1, 0.5f);
            prt.anchorMax = new Vector2(1, 0.5f);
            prt.pivot = new Vector2(1, 0.5f);
            prt.anchoredPosition = new Vector2(-18, 0);
            prt.sizeDelta = new Vector2(180, 74);
        }

        public void ShowTutorial(GameId gameId) => TutorialOverlay.Show(_canvasRoot, gameId);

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

            TutorialOverlay.ShowIfFirstTime(_canvasRoot, gameId);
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
