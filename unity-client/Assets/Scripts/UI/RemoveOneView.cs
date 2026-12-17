using System.Collections.Generic;
using System.Linq;
using MindArena.Core;
using MindArena.Core.Protocol;
using MindArena.Core.RemoveOne;
using UnityEngine;
using UnityEngine.UI;

namespace MindArena.UI
{
    /// <summary>
    /// Responsive Remove One View (S2 Day 1 Prison Match — Difficulty 2/5).
    /// 4-player psychological survival: submit 2 cards -> reveal all pairs -> remove 1 ("하나 빼기")!
    /// Smallest UNIQUE number wins +card value points. Features Tarot-style choice cards, cooldown tracking,
    /// gilded leaf banner, wax-sealed round log, and enlarged mobile typography.
    /// </summary>
    public sealed class RemoveOneView : MonoBehaviour, IOnlineGameView
    {
        private MindArenaApp _app;
        private RectTransform _root;
        private MatchMode _mode;
        private RemoveOneEngine _engine;
        private readonly SystemRng _rng = new SystemRng();

        private readonly List<int> _draftPair = new List<int>();
        private int _localActor = 0;
        private string _roomCode = "";
        private string _status = "1~8 카드 중 2장을 골라 제출하세요! (중복 제외 최소 숫자가 점수 획득!)";

        public void OnOnlineStateUpdate(string fullEnvelopeJson, int mySeat, string roomCode)
        {
            _localActor = mySeat;
            _roomCode = roomCode;
            int round = NetProtocol.ReadInt(fullEnvelopeJson, "round", _engine.RoundNumber);
            string phase = NetProtocol.ReadString(fullEnvelopeJson, "phase", "SubmitTwoCards");
            _status = $"[방 {roomCode} · P{mySeat + 1}] R{round}/18 · 단계: {phase}";
            RebuildUI();
        }

        public void OnOnlineError(string errorMessage)
        {
            _status = "서버 거부: " + errorMessage;
            RebuildUI();
        }

        public void Initialize(MindArenaApp app, RectTransform root, MatchMode mode)
        {
            _app = app;
            _root = root;
            _mode = mode;
            StartMatch();
        }

        private void StartMatch()
        {
            int count = _mode == MatchMode.LocalPassAndPlay ? 3 : 4;
            _engine = new RemoveOneEngine(count);
            _draftPair.Clear();
            _localActor = 0;
            _status = "1라운드: 손패(1~8)에서 2장을 선택해 동시 제출하세요! (6R·12R 후 전원 리셋)";
            RebuildUI();
        }

        private void RebuildUI()
        {
            UIFactory.ClearChildren(_root);
            var rootBox = UIFactory.CreateVBox(_root, "RemoveOneVBox", 10f, 16);
            UIFactory.Stretch(rootBox);

            string roomSuffix = _mode == MatchMode.OnlineMultiplayer && !string.IsNullOrEmpty(_roomCode) ? $" | 방 [{_roomCode}]" : "";
            string resetInfo = _engine.RoundNumber <= 6 ? "6R 후 리셋" : (_engine.RoundNumber <= 12 ? "12R 후 리셋" : "최종 6R!");
            UIFactory.BuildTopBar(rootBox, "하나 빼기 (Remove One)",
                $"R{_engine.RoundNumber}/18 ({resetInfo}) | 중복 무효 · 최소 단독 승{roomSuffix}",
                () => _app.ReturnToLobby(this),
                () => _app.ShowTutorial(GameId.RemoveOne));

            UIFactory.CreateLeafBanner(rootBox, "StatusBanner", _status, 24, UIFactory.Gold, height: 64f);

            var scrollHost = UIFactory.CreatePanel(rootBox, "ScrollHost", new Color32(10, 12, 20, 120), stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(scrollHost, preferred: 960f, min: 480f, flexible: 1f);
            var (_, vbox) = UIFactory.CreateScrollView(scrollHost, "RemoveOneScroll", 14f, 8);

            // Player Scoreboard + Revealed Pairs Panel
            int boardH = Mathf.Max(180, _engine.Players.Count * 58 + 36);
            var board = UIFactory.CreateOrnamentalPanel(vbox, "PlayersPanel", Color.white, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(board, boardH);
            var bv = UIFactory.CreateVBox(board, "PlayersV", 6f, 18);
            UIFactory.Stretch(bv);

            foreach (var p in _engine.Players)
            {
                string statusTag;
                if (p.Survived) statusTag = "[생존 확정 ★]";
                else if (_engine.Phase == RemoveOnePhase.ChooseFinalOne && p.PendingPair != null)
                    statusTag = $"공개 패: [ {p.PendingPair[0]} , {p.PendingPair[1]} ]";
                else
                    statusTag = p.CooldownCard > 0 ? $"쿨타임: [{p.CooldownCard}] · 잔여 {p.Hand.Count}장" : $"잔여 {p.Hand.Count}장";

                Color col = p.Survived ? UIFactory.Emerald : (p.PlayerId == _localActor ? UIFactory.Gold : UIFactory.TextMain);
                var row = UIFactory.CreateText(bv,
                    $"{(p.PlayerId == _localActor ? "▶ " : "")}{p.Name}   |   {p.Points}점   |   {statusTag}",
                    25, col, TextAnchor.MiddleLeft, FontStyle.Bold, bestFit: true, minBestFit: 18);
                UIFactory.AddTextShadow(row);
                UIFactory.SetLayoutHeight(row, 48f);
            }

            // Last Round Resolution Card (Postcard Frame)
            if (_engine.History.Count > 0)
            {
                var last = _engine.History.Last();
                string choicesStr = string.Join("  ·  ", last.FinalChoices.Select(kv => $"P{kv.Key + 1}:[{kv.Value}]"));
                string winStr = last.WinnerId >= 0
                    ? $"★ 승자: {_engine.Players[last.WinnerId].Name} (단독 [{last.WinningCard}] → +{last.PointsAwarded}점!)"
                    : "✕ 전원 중복으로 무효 라운드 (승자 없음!)";
                string extra = last.CardsResetAfterRound ? "\n↻ 1~8 카드 전체 리셋 완료!" : "";
                if (last.NewlySurvivedPlayerId >= 0) extra += $"  ★ {_engine.Players[last.NewlySurvivedPlayerId].Name} 체크포인트 생존 확정!";

                var logCard = UIFactory.CreatePostcardPanel(vbox, "LastRoundCard", stretch: false, raycast: false);
                UIFactory.SetLayoutHeight(logCard, 152f);
                var lt = UIFactory.CreateText(logCard, $"직전 R{last.RoundNumber} 결과: {choicesStr}\n{winStr}{extra}",
                    23, last.WinnerId >= 0 ? UIFactory.Emerald : UIFactory.Amber, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 18);
                UIFactory.AddTextShadow(lt);
                lt.rectTransform.anchorMin = new Vector2(0.06f, 0.12f);
                lt.rectTransform.anchorMax = new Vector2(0.94f, 0.88f);
                lt.rectTransform.offsetMin = Vector2.zero;
                lt.rectTransform.offsetMax = Vector2.zero;
            }

            if (_engine.Phase == RemoveOnePhase.Finished)
            {
                string finText = $"18라운드 종료! 1위: {_engine.Players[_engine.WinnerId].Name} ({_engine.Players[_engine.WinnerId].Points}점)  |  최하위 탈락: {_engine.Players[_engine.EliminatedLoserId].Name}";
                var finBox = UIFactory.CreateOrnamentalPanel(vbox, "FinishBox", Color.white, stretch: false, raycast: false);
                UIFactory.SetLayoutHeight(finBox, 92f);
                var ft = UIFactory.CreateText(finBox, finText, 26, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 19);
                UIFactory.AddTextShadow(ft);
                UIFactory.Stretch(ft.rectTransform, 18, 8);

                UIFactory.CreateButton(vbox, "새 게임 다시 하기", UIFactory.Emerald, UIFactory.TextDark, StartMatch, 29, 92f);
                return;
            }

            // If P1 already survived in VsAI mode, offer instant fast-forward button to watch remaining players finish
            var actorPlayer = _engine.Players[_localActor];
            if (actorPlayer.Survived && _mode == MatchMode.VsAI)
            {
                UIFactory.CreateButton(vbox, "생존 확정 완료! 남은 라운드 AI 자동 진행 →",
                    UIFactory.Gold, UIFactory.TextDark, () => { SimulateRemainingAI(); RebuildUI(); }, 28, 92f);
                return;
            }

            if (_engine.Phase == RemoveOnePhase.SubmitTwoCards)
            {
                var hdr = UIFactory.CreateText(vbox,
                    $"{actorPlayer.Name} — 1단계: 제출할 카드 2장을 터치하세요 ({_draftPair.Count}/2)",
                    26, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 19);
                UIFactory.AddTextShadow(hdr);
                UIFactory.SetLayoutHeight(hdr, 46f);

                var row1 = UIFactory.CreateHBox(vbox, "Hand_1_4", 10f, 102f);
                for (int v = 1; v <= 4; v++) AddHandCardButton(row1, actorPlayer, v);

                var row2 = UIFactory.CreateHBox(vbox, "Hand_5_8", 10f, 102f);
                for (int v = 5; v <= 8; v++) AddHandCardButton(row2, actorPlayer, v);

                bool ready = _draftPair.Count == 2;
                var submitBtn = UIFactory.CreateButton(vbox,
                    ready ? $"[{_draftPair[0]}] · [{_draftPair[1]}] 2장 동시 제출!" : $"카드 2장을 선택하세요 ({_draftPair.Count}/2)",
                    ready ? UIFactory.Gold : UIFactory.Panel,
                    ready ? UIFactory.TextDark : UIFactory.TextMuted,
                    ready ? OnSubmitPair : null, 28, 90f);
                submitBtn.interactable = ready;
            }
            else if (_engine.Phase == RemoveOnePhase.ChooseFinalOne && actorPlayer.PendingPair != null)
            {
                var hdr = UIFactory.CreateText(vbox,
                    $"{actorPlayer.Name} — 2단계 '하나 빼기': 최종 사용할 카드 1장을 터치하세요!\n(선택하지 않은 1장은 다음 1라운드 쿨타임)",
                    25, UIFactory.Crimson, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 19);
                UIFactory.AddTextShadow(hdr);
                UIFactory.SetLayoutHeight(hdr, 74f);

                // Dramatic side-by-side Tarot Card buttons!
                var pickRow = UIFactory.CreateHBox(vbox, "FinalPickRow", 26f, 224f);
                foreach (int cardVal in actorPlayer.PendingPair)
                {
                    int captured = cardVal;
                    var go = new GameObject($"FinalCard_{captured}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
                    go.transform.SetParent(pickRow, false);
                    var le = go.GetComponent<LayoutElement>();
                    le.minHeight = 224f;
                    le.preferredHeight = 224f;

                    var img = go.GetComponent<Image>();
                    img.sprite = ArtLibrary.SniperCardHole;
                    img.preserveAspect = true;
                    img.color = Color.white;
                    img.raycastTarget = true;

                    var btn = go.GetComponent<Button>();
                    btn.targetGraphic = img;
                    btn.onClick.AddListener(() => OnChooseFinal(captured));

                    var num = UIFactory.CreateText(go.transform, captured.ToString(), 74, UIFactory.Gold,
                        TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 36);
                    UIFactory.AddTextOutline(num, new Color32(6, 8, 12, 245), 2.6f);
                    UIFactory.Stretch(num.rectTransform, 10, 28);

                    var sub = UIFactory.CreateText(go.transform, "이 카드 사용!", 23, UIFactory.TextMain,
                        TextAnchor.LowerCenter, FontStyle.Bold, bestFit: true, minBestFit: 17);
                    UIFactory.AddTextOutline(sub);
                    sub.rectTransform.anchorMin = new Vector2(0.1f, 0.06f);
                    sub.rectTransform.anchorMax = new Vector2(0.9f, 0.24f);
                    sub.rectTransform.offsetMin = Vector2.zero;
                    sub.rectTransform.offsetMax = Vector2.zero;
                }
            }
        }

        private void AddHandCardButton(Transform row, RemoveOnePlayer p, int val)
        {
            bool inHand = p.Hand.Contains(val);
            bool isCooldown = p.CooldownCard == val;
            bool playable = inHand && !isCooldown;
            bool selected = _draftPair.Contains(val);

            string lbl = selected ? $"{val}\n★선택" : (isCooldown ? $"{val}\n쿨타임" : (inHand ? val.ToString() : $"{val}\n소모"));
            Color bg = selected ? UIFactory.Gold : (isCooldown ? UIFactory.Crimson : (inHand ? UIFactory.PanelLight : UIFactory.BgDark));
            Color tc = selected ? UIFactory.TextDark : (playable ? UIFactory.TextMain : UIFactory.TextMuted);

            var btn = UIFactory.CreateButton(row, lbl, bg, tc, playable ? () => ToggleDraft(val) : null, playable && !selected ? 36 : 24, 102f);
            btn.interactable = playable;
        }

        private void ToggleDraft(int val)
        {
            if (_draftPair.Contains(val)) _draftPair.Remove(val);
            else if (_draftPair.Count < 2) _draftPair.Add(val);
            RebuildUI();
        }

        private void OnSubmitPair()
        {
            if (_draftPair.Count != 2) return;
            int a = _draftPair[0], b = _draftPair[1];

            if (_mode == MatchMode.OnlineMultiplayer && _app.NetClient.IsConnected)
            {
                _app.NetClient.SendJson(NetProtocol.RemoveOneSubmitPair(a, b));
                _draftPair.Clear();
                _status = $"[{a}, {b}] 제출 완료 — 다른 플레이어 제출 대기 중...";
                RebuildUI();
                return;
            }

            var res = _engine.SubmitPair(_localActor, a, b);
            if (!res.Ok) { _status = res.Message; RebuildUI(); return; }
            _draftPair.Clear();

            if (_mode == MatchMode.VsAI)
            {
                foreach (var ai in _engine.ActivePlayers.Where(p => p.PlayerId != 0 && p.PendingPair == null))
                {
                    var pair = _engine.ChooseAIPair(ai.PlayerId, _rng);
                    _engine.SubmitPair(ai.PlayerId, pair.CardA, pair.CardB);
                }
                _status = "전원 2장 공개 완료! 상대 패를 보고 최종 사용할 1장을 고르세요 (하나 빼기!).";
            }
            else if (_mode == MatchMode.LocalPassAndPlay)
            {
                var next = _engine.ActivePlayers.FirstOrDefault(p => p.PendingPair == null);
                if (next != null)
                {
                    _localActor = next.PlayerId;
                    _status = $"{next.Name} 차례: 제출할 카드 2장을 비밀 선택하세요!";
                }
                else
                {
                    _localActor = _engine.ActivePlayers.First().PlayerId;
                    _status = $"전원 2장 공개 완료! {_engine.Players[_localActor].Name}부터 최종 1장을 선택하세요!";
                }
            }
            RebuildUI();
        }

        private void OnChooseFinal(int chosenCard)
        {
            if (_mode == MatchMode.OnlineMultiplayer && _app.NetClient.IsConnected)
            {
                _app.NetClient.SendJson(NetProtocol.RemoveOneChooseFinal(chosenCard));
                _status = $"최종 카드 [{chosenCard}] 선택 전송 완료 — 결과 집계 대기 중...";
                RebuildUI();
                return;
            }

            var res = _engine.ChooseFinalCard(_localActor, chosenCard, out var resolved);
            if (!res.Ok) { _status = res.Message; RebuildUI(); return; }

            if (_mode == MatchMode.VsAI && _engine.Phase == RemoveOnePhase.ChooseFinalOne)
            {
                foreach (var ai in _engine.ActivePlayers.Where(p => p.PlayerId != 0 && p.PendingFinal < 1))
                {
                    int pick = _engine.ChooseAIFinal(ai.PlayerId, _rng);
                    _engine.ChooseFinalCard(ai.PlayerId, pick, out resolved);
                }
            }
            else if (_mode == MatchMode.LocalPassAndPlay && _engine.Phase == RemoveOnePhase.ChooseFinalOne)
            {
                var next = _engine.ActivePlayers.FirstOrDefault(p => p.PendingFinal < 1);
                if (next != null)
                {
                    _localActor = next.PlayerId;
                    _status = $"{next.Name} 차례: 최종 사용할 1장을 선택하세요!";
                    RebuildUI();
                    return;
                }
            }

            if (resolved != null)
            {
                _status = resolved.WinnerId >= 0
                    ? $"R{resolved.RoundNumber} 승자: {_engine.Players[resolved.WinnerId].Name} (단독 [{resolved.WinningCard}] → +{resolved.PointsAwarded}점!)"
                    : $"R{resolved.RoundNumber}: 전원 중복으로 승자 없음! 다음 라운드로!";
                if (_mode == MatchMode.LocalPassAndPlay && _engine.ActivePlayers.Count > 0)
                    _localActor = _engine.ActivePlayers.First().PlayerId;
            }
            RebuildUI();
        }

        private void SimulateRemainingAI()
        {
            int safety = 0;
            while (_engine.Phase != RemoveOnePhase.Finished && safety++ < 40)
            {
                foreach (var ai in _engine.ActivePlayers)
                {
                    var pair = _engine.ChooseAIPair(ai.PlayerId, _rng);
                    _engine.SubmitPair(ai.PlayerId, pair.CardA, pair.CardB);
                }
                foreach (var ai in _engine.ActivePlayers.ToList())
                {
                    int pick = _engine.ChooseAIFinal(ai.PlayerId, _rng);
                    _engine.ChooseFinalCard(ai.PlayerId, pick, out _);
                }
            }
            _status = "18라운드 전체 종료! 최종 순위를 확인하세요.";
        }
    }
}
