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
    /// Dark-Fantasy Lobby, GitHub Release Auto-Updater, Online Multiplayer router, Visual/Animated Tutorials,
    /// and all 5 MVP Game Views with Diablo/WoW-grade 2.5D art assets and enlarged high-legibility typography.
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

            // Full-bleed atmospheric gothic obsidian & gold chamber backdrop
            var bgSprite = ArtLibrary.LobbyBackdrop;
            if (bgSprite != null)
            {
                UIFactory.CreateImage(_canvasRoot, "FullBackdrop", bgSprite, new Color32(220, 220, 228, 255),
                    stretch: true, raycast: false, sliced: false, preserveAspect: false);
            }
            else
            {
                UIFactory.CreatePanel(_canvasRoot, "FullBackdrop", UIFactory.BgBackdrop, stretch: true, raycast: false);
            }

            // Responsive centered SafeArea ContentFrame (semi-transparent dark veil so dungeon backdrop breathes cleanly)
            _screenRoot = UIFactory.CreatePanel(_canvasRoot, "ScreenRoot", new Color32(10, 12, 20, 186), stretch: true, raycast: false);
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

            var (_, vbox) = UIFactory.CreateScrollView(_screenRoot, "LobbyScroll", 16f, 22);

            // Hero Header Banner using Gilded Leaf & Vine Banner + Sculpted Horned Devil Emblem
            var banner = UIFactory.CreateImage(vbox, "Header", ArtLibrary.CardLeafBanner, Color.white,
                stretch: false, raycast: false, sliced: false, preserveAspect: false);
            UIFactory.SetLayoutHeight(banner, 206f);

            var emblem = UIFactory.CreateImage(banner, "DevilEmblem", ArtLibrary.DevilEmblem, Color.white,
                stretch: false, raycast: false, sliced: false, preserveAspect: true);
            emblem.anchorMin = new Vector2(0.06f, 0.14f);
            emblem.anchorMax = new Vector2(0.22f, 0.86f);
            emblem.offsetMin = Vector2.zero;
            emblem.offsetMax = Vector2.zero;

            var title = UIFactory.CreateText(banner, "MIND ARENA : DEVIL'S TABLE", 44, UIFactory.Gold,
                TextAnchor.MiddleLeft, FontStyle.Bold, bestFit: true, minBestFit: 26);
            UIFactory.AddTextShadow(title, 2.2f, -2.2f);
            title.rectTransform.anchorMin = new Vector2(0.24f, 0.48f);
            title.rectTransform.anchorMax = new Vector2(0.92f, 0.88f);
            title.rectTransform.offsetMin = Vector2.zero;
            title.rectTransform.offsetMax = Vector2.zero;

            var sub = UIFactory.CreateText(banner, $"v{Updater.CurrentVersion}  ·  8대 두뇌 서바이벌 (초급 → 고수 · AI · 로컬 · 온라인)", 25,
                UIFactory.TextMain, TextAnchor.MiddleLeft, FontStyle.Bold, bestFit: true, minBestFit: 19);
            UIFactory.AddTextShadow(sub, 1.4f, -1.4f);
            sub.rectTransform.anchorMin = new Vector2(0.24f, 0.14f);
            sub.rectTransform.anchorMax = new Vector2(0.92f, 0.48f);
            sub.rectTransform.offsetMin = Vector2.zero;
            sub.rectTransform.offsetMax = Vector2.zero;

            // Auto-Update Status & Action Bar
            var updCheck = Updater.LastCheck;
            bool hasNew = updCheck != null && updCheck.Success && updCheck.UpdateAvailable;
            var updRow = UIFactory.CreateHBox(vbox, "UpdateRow", 10f, 74f);
            string updLabel = Updater.IsChecking
                ? $"최신 버전 확인 중... (현재 v{Updater.CurrentVersion})"
                : (hasNew
                    ? $"신규 버전 {updCheck.LatestRelease.TagName} 출시! 지금 업데이트 가능"
                    : (updCheck != null && updCheck.Success
                        ? $"최신 버전입니다 (v{Updater.CurrentVersion})"
                        : $"버전 v{Updater.CurrentVersion} — 업데이트 확인 대기"));

            var updInfoPanel = UIFactory.CreateOrnamentalPanel(updRow, "UpdInfo",
                hasNew ? new Color32(255, 180, 188, 255) : Color.white, stretch: false, raycast: false);
            var updLe = updInfoPanel.gameObject.AddComponent<LayoutElement>();
            updLe.flexibleWidth = 1f;
            _updateBannerText = UIFactory.CreateText(updInfoPanel, updLabel, 24,
                hasNew ? UIFactory.Gold : UIFactory.TextMain, TextAnchor.MiddleLeft, FontStyle.Bold, bestFit: true, minBestFit: 18);
            UIFactory.AddTextShadow(_updateBannerText, 1.2f, -1.2f);
            UIFactory.Stretch(_updateBannerText.rectTransform, 22, 6);

            if (hasNew)
            {
                var uBtn = UIFactory.CreateButton(updRow, "업데이트 설치", UIFactory.Crimson, UIFactory.TextMain,
                    () => UpdateModalOverlay.Show(_canvasRoot, Updater, updCheck.LatestRelease), 25, 74f);
                var ule = uBtn.GetComponent<LayoutElement>();
                ule.minWidth = 236f;
                ule.preferredWidth = 250f;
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
                    }, 25, 74f);
                var cle = cBtn.GetComponent<LayoutElement>();
                cle.minWidth = 236f;
                cle.preferredWidth = 250f;
                cle.flexibleWidth = 0f;
            }

            // Mode Selector Row
            var modeRow = UIFactory.CreateHBox(vbox, "ModeRow", 10f, 78f);
            UIFactory.CreateButton(modeRow, "AI 대전",
                SelectedMode == MatchMode.VsAI ? UIFactory.Gold : UIFactory.PanelLight,
                SelectedMode == MatchMode.VsAI ? UIFactory.TextDark : UIFactory.TextMain,
                () => { SelectedMode = MatchMode.VsAI; ShowLobby(); }, 27, 78f);

            UIFactory.CreateButton(modeRow, "로컬 2인 대전",
                SelectedMode == MatchMode.LocalPassAndPlay ? UIFactory.Gold : UIFactory.PanelLight,
                SelectedMode == MatchMode.LocalPassAndPlay ? UIFactory.TextDark : UIFactory.TextMain,
                () => { SelectedMode = MatchMode.LocalPassAndPlay; ShowLobby(); }, 26, 78f);

            UIFactory.CreateButton(modeRow, "온라인 멀티",
                SelectedMode == MatchMode.OnlineMultiplayer ? UIFactory.Emerald : UIFactory.PanelLight,
                SelectedMode == MatchMode.OnlineMultiplayer ? UIFactory.TextDark : UIFactory.TextMain,
                () => { SelectedMode = MatchMode.OnlineMultiplayer; ShowLobby(); }, 27, 78f);

            if (SelectedMode == MatchMode.OnlineMultiplayer)
            {
                var netPanel = UIFactory.CreateOrnamentalPanel(vbox, "NetPanel", Color.white, stretch: false, raycast: false);
                UIFactory.SetLayoutHeight(netPanel, 240f);
                var nv = UIFactory.CreateVBox(netPanel, "NetVBox", 12f, 20);
                UIFactory.Stretch(nv);

                _serverUrlInput = UIFactory.CreateInputField(nv, "ws://127.0.0.1:8080 (에뮬레이터: ws://10.0.2.2:8080)", 25, 64f);
                _serverUrlInput.text = NetClient.ServerUrl;

                var row2 = UIFactory.CreateHBox(nv, "RoomRow", 10f, 66f);
                _roomCodeInput = UIFactory.CreateInputField(row2, "방 코드 (예: ABCD)", 25, 66f);
                UIFactory.CreateButton(row2, "서버 연결", UIFactory.Blue, UIFactory.TextMain,
                    () => NetClient.Connect(_serverUrlInput.text), 25, 66f);
                UIFactory.CreateButton(row2, "방 참가", UIFactory.Emerald, UIFactory.TextDark,
                    () => NetClient.SendJson(NetProtocol.JoinRoom(_roomCodeInput.text, "Guest")), 25, 66f);

                _netStatusText = UIFactory.CreateText(nv,
                    NetClient.IsConnected ? "온라인 서버 연결됨 — 게임 카드를 눌러 방을 생성하거나 코드로 참가하세요." : "서버 미연결 (server/ 에서 npm start 실행 후 연결)",
                    23, NetClient.IsConnected ? UIFactory.Emerald : UIFactory.TextMuted, TextAnchor.MiddleLeft, FontStyle.Bold, bestFit: true, minBestFit: 18);
                UIFactory.SetLayoutHeight(_netStatusText, 44f);
            }

            // Ordered from Easiest (★☆☆☆☆) -> Intermediate -> Advanced (★★★★☆) for smooth mobile onboarding!
            AddGameCard(vbox, GameId.BigOrSmall, "1. 빅 스몰 (Big or Small)  ★☆☆☆☆",
                "[초급 · 1:1] 딜러 카드(1~9) vs 숨겨진 카드(0~10) 대소 예측 베팅!",
                UIFactory.Gold, () => LaunchGame(GameId.BigOrSmall, createOnlineRoom: true));

            AddGameCard(vbox, GameId.RemoveOne, "2. 하나 빼기 (Remove One)  ★★☆☆☆",
                "[초급 · 4인] 2장 공개 후 1장 빼기! 중복 제외 최소 숫자가 점수 독식",
                UIFactory.Crimson, () => LaunchGame(GameId.RemoveOne, createOnlineRoom: true));

            AddGameCard(vbox, GameId.KnightsTour, "3. 기사의 여행 (Knight's Tour)  ★★☆☆☆",
                "[초급 · 1인 퍼즐] 악마 나이트로 6×6→7×7→8×8 전 칸을 1번씩 완주!",
                UIFactory.Blue, () => LaunchGame(GameId.KnightsTour, createOnlineRoom: false));

            AddGameCard(vbox, GameId.Gradation, "4. 그라데이션 (Gradation)  ★★★☆☆",
                "[중급 · 1:1] 대칭 명도 7성배(검·진회·연회·흰) · 오름차순 합≤30 심리전",
                UIFactory.Purple, () => LaunchGame(GameId.Gradation, createOnlineRoom: true));

            AddGameCard(vbox, GameId.SniperHoldem, "5. 저격 홀덤 (Sniper Hold'em)  ★★★☆☆",
                "[중급 · 5인] 40장 타로 덱 · 75칩 생존 이탈 · 쇼다운 직전 '족보 저격'!",
                UIFactory.Crimson, () => LaunchGame(GameId.SniperHoldem, createOnlineRoom: true));

            AddGameCard(vbox, GameId.WallGo2, "6. 벽바둑 2 (Wall Go 2)  ★★★★☆",
                "[상급 · 2~3인] 7×7 성채 보드 · 악마 사각(직진)/원형(꺾기) · 실제 성벽",
                UIFactory.Blue, () => LaunchGame(GameId.WallGo2, createOnlineRoom: true));

            AddGameCard(vbox, GameId.PointGomoku, "7. 포인트 오목 (Gomoku)  ★★★★☆",
                "[상급 · 1:1] 15×15 악마 바둑알 · 연속 3점 비밀 배팅 · 동점=비선택자 승",
                UIFactory.Gold, () => LaunchGame(GameId.PointGomoku, createOnlineRoom: true));

            AddGameCard(vbox, GameId.EquationTrafficLight, "8. 수식 신호등 (Equation)  ★★★★★",
                "[고수 · 1:1] 9칸 연금술 룬 수식 워들 · 추측 문법 자유 · 초록/노랑/빨강",
                UIFactory.Emerald, () => LaunchGame(GameId.EquationTrafficLight, createOnlineRoom: true));
        }

        private void AddGameCard(Transform parent, GameId gameId, string title, string desc, Color accent, Action onLaunch)
        {
            // Vintage gilded dark-fantasy postcard frame with crimson Devil wax seal
            var card = UIFactory.CreatePostcardPanel(parent, "Card_" + gameId, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(card, 196f);

            // Diablo/WoW framed 2.5D Game Icon on the left
            var iconRt = UIFactory.CreateImage(card, "GameIcon", ArtLibrary.GetGameIcon(gameId), Color.white,
                stretch: false, raycast: false, sliced: false, preserveAspect: true);
            iconRt.anchorMin = new Vector2(0, 0.5f);
            iconRt.anchorMax = new Vector2(0, 0.5f);
            iconRt.pivot = new Vector2(0, 0.5f);
            iconRt.anchoredPosition = new Vector2(36, 0);
            iconRt.sizeDelta = new Vector2(138, 138);

            // Large high-contrast Korean title & description cleanly inside the postcard interior
            var t = UIFactory.CreateText(card, title, 34, UIFactory.Gold, TextAnchor.MiddleLeft, FontStyle.Bold, bestFit: true, minBestFit: 22);
            UIFactory.AddTextShadow(t, 1.8f, -1.8f);
            t.rectTransform.anchorMin = new Vector2(0, 0.52f);
            t.rectTransform.anchorMax = new Vector2(1, 0.88f);
            t.rectTransform.offsetMin = new Vector2(190, 0);
            t.rectTransform.offsetMax = new Vector2(-232, 0);

            var d = UIFactory.CreateText(card, desc, 24, UIFactory.TextMain, TextAnchor.MiddleLeft, FontStyle.Normal, bestFit: true, minBestFit: 18);
            UIFactory.AddTextShadow(d, 1.2f, -1.2f, 180);
            d.rectTransform.anchorMin = new Vector2(0, 0.14f);
            d.rectTransform.anchorMax = new Vector2(1, 0.52f);
            d.rectTransform.offsetMin = new Vector2(190, 0);
            d.rectTransform.offsetMax = new Vector2(-232, 0);

            string btnText = (SelectedMode == MatchMode.OnlineMultiplayer) ? "방 생성" : "플레이";
            var playBtn = UIFactory.CreateButton(card, btnText, UIFactory.Gold, UIFactory.TextDark,
                onLaunch, 28, 86f);
            var prt = playBtn.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(1, 0.5f);
            prt.anchorMax = new Vector2(1, 0.5f);
            prt.pivot = new Vector2(1, 0.5f);
            prt.anchoredPosition = new Vector2(-34, 4);
            prt.sizeDelta = new Vector2(186, 86);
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
                case GameId.BigOrSmall:
                    var bs = _screenRoot.gameObject.AddComponent<BigOrSmallView>();
                    _activeViewComponent = bs;
                    bs.Initialize(this, _screenRoot, SelectedMode);
                    break;
                case GameId.RemoveOne:
                    var ro = _screenRoot.gameObject.AddComponent<RemoveOneView>();
                    _activeViewComponent = ro;
                    ro.Initialize(this, _screenRoot, SelectedMode);
                    break;
                case GameId.KnightsTour:
                    var kt = _screenRoot.gameObject.AddComponent<KnightsTourView>();
                    _activeViewComponent = kt;
                    kt.Initialize(this, _screenRoot, SelectedMode);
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
