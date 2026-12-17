using System.Linq;
using MindArena.Core;
using MindArena.Core.BigOrSmall;
using MindArena.Core.Protocol;
using UnityEngine;
using UnityEngine.UI;

namespace MindArena.UI
{
    /// <summary>
    /// Responsive 1:1 Big or Small View (S2 Finals Match 1 — Difficulty 1/5).
    /// Features Diablo/WoW Tarot Cards (Dealer Parchment Front / Crimson Devil Back / Sapphire Contester Card),
    /// wax-sealed duel arena, gilded leaf banner, 0..10 card counting grid, and enlarged typography.
    /// </summary>
    public sealed class BigOrSmallView : MonoBehaviour, IOnlineGameView
    {
        private MindArenaApp _app;
        private RectTransform _root;
        private MatchMode _mode;
        private BigOrSmallEngine _engine;
        private readonly SystemRng _rng = new SystemRng();

        private BigSmallChoice _choice = BigSmallChoice.Big;
        private int _betAmount = 2;
        private int _onlineSeat = 0;
        private string _roomCode = "";
        private string _status = "라운드 1 시작! 딜러 카드를 보고 0~10 카드를 제출하세요.";

        public void OnOnlineStateUpdate(string fullEnvelopeJson, int mySeat, string roomCode)
        {
            _onlineSeat = mySeat;
            _roomCode = roomCode;
            int round = NetProtocol.ReadInt(fullEnvelopeJson, "round", _engine.RoundNumber);
            int contester = NetProtocol.ReadInt(fullEnvelopeJson, "contester", _engine.ContesterId);
            int dealer = NetProtocol.ReadInt(fullEnvelopeJson, "dealerCard", _engine.CurrentDealerCard);
            string phase = NetProtocol.ReadString(fullEnvelopeJson, "phase", "ContesterPickCard");
            int[] chips = NetProtocol.ReadIntArray(fullEnvelopeJson, "chips");
            if (chips.Length == 2) { _engine.Chips[0] = chips[0]; _engine.Chips[1] = chips[1]; }
            _status = $"[방 {roomCode} · P{mySeat + 1}] R{round}/18 · 딜러 [{dealer}] · 대결 P{contester + 1} · {phase}";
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
            _engine = new BigOrSmallEngine(_rng, firstContester: 0);
            _choice = BigSmallChoice.Big;
            _betAmount = 2;
            _status = $"1라운드: 내가 대결 플레이어! 딜러 카드 [{_engine.CurrentDealerCard}]에 맞설 0~10 카드를 고르세요.";
            RebuildUI();
        }

        private void RebuildUI()
        {
            UIFactory.ClearChildren(_root);
            var rootBox = UIFactory.CreateVBox(_root, "BigSmallVBox", 10f, 16);
            UIFactory.Stretch(rootBox);

            string roomSuffix = _mode == MatchMode.OnlineMultiplayer && !string.IsNullOrEmpty(_roomCode) ? $" | 방 [{_roomCode}]" : "";
            UIFactory.BuildTopBar(rootBox, "빅 스몰 (Big or Small)",
                $"R{_engine.RoundNumber}/18 | 대결: P{_engine.ContesterId + 1} · 베팅: P{_engine.BettorId + 1}{roomSuffix}",
                () => _app.ReturnToLobby(this),
                () => _app.ShowTutorial(GameId.BigOrSmall));

            var scoreBar = UIFactory.CreateOrnamentalPanel(rootBox, "ScoreBar", Color.white, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(scoreBar, 58f);
            var scTxt = UIFactory.CreateText(scoreBar,
                $"P1 보유: {_engine.Chips[0]}칩  (남은 카드 {_engine.GetRemainingCards(0).Count}장)   |   P2 보유: {_engine.Chips[1]}칩  (남은 카드 {_engine.GetRemainingCards(1).Count}장)",
                24, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 18);
            UIFactory.AddTextShadow(scTxt);
            UIFactory.Stretch(scTxt.rectTransform, 18, 6);

            UIFactory.CreateLeafBanner(rootBox, "StatusBanner", _status, 24, UIFactory.TextMain, height: 64f);

            // Scrollable table host for clean non-overlapping phone & tablet presentation
            var scrollHost = UIFactory.CreatePanel(rootBox, "ScrollHost", new Color32(10, 12, 20, 120), stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(scrollHost, preferred: 960f, min: 480f, flexible: 1f);
            var (_, vbox) = UIFactory.CreateScrollView(scrollHost, "BigSmallScroll", 14f, 8);

            // Center Duel Arena framed in Vintage Wax-Sealed Postcard
            var arena = UIFactory.CreatePostcardPanel(vbox, "DuelArena", stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(arena, 340f);
            var av = UIFactory.CreateVBox(arena, "ArenaV", 10f, 28);
            UIFactory.Stretch(av);

            var cardRow = UIFactory.CreateHBox(av, "CardRow", 26f, 212f);

            // Left: Dealer Open Tarot Card
            var dealerBox = UIFactory.CreateVBox(cardRow, "DealerBox", 6f, 0);
            var dLbl = UIFactory.CreateText(dealerBox, "딜러 카드 (1~9)", 23, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.AddTextShadow(dLbl);
            UIFactory.SetLayoutHeight(dLbl, 34f);

            var dCard = UIFactory.CreateImage(dealerBox, "DealerCard", ArtLibrary.SniperCardFront, Color.white,
                stretch: false, raycast: false, sliced: false, preserveAspect: true);
            UIFactory.SetLayoutHeight(dCard, preferred: 170f, min: 130f, flexible: 1f);
            var dNum = UIFactory.CreateText(dCard, _engine.CurrentDealerCard.ToString(), 68, UIFactory.TextScrollInk,
                TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 36);
            UIFactory.Stretch(dNum.rectTransform, 8, 8);

            // Right: Contester Secret Tarot Card (Crimson Devil Back while hidden)
            var contBox = UIFactory.CreateVBox(cardRow, "ContBox", 6f, 0);
            bool cardHidden = _engine.Phase == BigOrSmallPhase.BettorPredictAndBet;
            var cLbl = UIFactory.CreateText(contBox,
                cardHidden ? $"P{_engine.ContesterId + 1} 제출 카드 (비공개)" : $"대결자 P{_engine.ContesterId + 1} 선택 대기",
                23, UIFactory.Blue, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 18);
            UIFactory.AddTextShadow(cLbl);
            UIFactory.SetLayoutHeight(cLbl, 34f);

            var cCard = UIFactory.CreateImage(contBox, "ContCard",
                cardHidden ? ArtLibrary.SniperCardBack : ArtLibrary.SniperCardHole, Color.white,
                stretch: false, raycast: false, sliced: false, preserveAspect: true);
            UIFactory.SetLayoutHeight(cCard, preferred: 170f, min: 130f, flexible: 1f);
            var cNum = UIFactory.CreateText(cCard, cardHidden ? "?" : "선택", cardHidden ? 64 : 36, UIFactory.Gold,
                TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 22);
            UIFactory.AddTextOutline(cNum, new Color32(6, 8, 12, 245), 2.4f);
            UIFactory.Stretch(cNum.rectTransform, 8, 8);

            // Last Round Summary Strip inside Arena
            string lastMsg = "아직 완료된 라운드가 없습니다. (동점 시 베팅 칩 전액 반환, 상대 칩 0개 시 즉시 승리!)";
            Color lastCol = UIFactory.TextMuted;
            if (_engine.History.Count > 0)
            {
                var h = _engine.History.Last();
                string pred = h.Prediction == BigSmallChoice.Big ? "BIG" : "SMALL";
                string resStr = h.WasTie ? "무승부(반환)" : (h.BettorCorrect ? $"{pred} 적중!" : $"{pred} 실패!");
                lastMsg = $"직전 R{h.RoundNumber}: 딜러 [{h.DealerCard}] vs P{h.ContesterId + 1} [{h.ContesterCard}] → {resStr} (대결 {FormatDelta(h.ContesterChipDelta)}, 베팅 {FormatDelta(h.BettorChipDelta)})";
                lastCol = h.WasTie ? UIFactory.Gold : (h.BettorCorrect ? UIFactory.Emerald : UIFactory.Crimson);
            }
            var histLbl = UIFactory.CreateText(av, lastMsg, 22, lastCol, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 18);
            UIFactory.AddTextShadow(histLbl);
            UIFactory.SetLayoutHeight(histLbl, 54f);

            // Phase-Specific Controls
            if (_engine.Phase == BigOrSmallPhase.Finished)
            {
                string winText = _engine.WinnerId == -2
                    ? $"18라운드 최종 무승부! ({_engine.Chips[0]} : {_engine.Chips[1]})"
                    : $"P{_engine.WinnerId + 1} 최종 승리! ({_engine.Chips[0]}칩 : {_engine.Chips[1]}칩)";
                var winBanner = UIFactory.CreateOrnamentalPanel(vbox, "WinBanner", Color.white, stretch: false, raycast: false);
                UIFactory.SetLayoutHeight(winBanner, 84f);
                var wt = UIFactory.CreateText(winBanner, winText, 30, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
                UIFactory.AddTextShadow(wt);
                UIFactory.Stretch(wt.rectTransform, 18, 8);

                UIFactory.CreateButton(vbox, "새 게임 다시 하기", UIFactory.Emerald, UIFactory.TextDark, StartMatch, 29, 92f);
                return;
            }

            if (_engine.Phase == BigOrSmallPhase.ContesterPickCard)
            {
                int actor = _engine.ContesterId;
                var hdr = UIFactory.CreateText(vbox,
                    $"대결 플레이어 P{actor + 1}: 0~10 카드 중 1장을 선택해 비공개 제출하세요 (딜러 [{_engine.CurrentDealerCard}])",
                    25, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 18);
                UIFactory.AddTextShadow(hdr);
                UIFactory.SetLayoutHeight(hdr, 46f);

                // Row 1: 0..5
                var row1 = UIFactory.CreateHBox(vbox, "Cards_0_5", 8f, 94f);
                for (int v = 0; v <= 5; v++) AddCardButton(row1, actor, v);

                // Row 2: 6..10
                var row2 = UIFactory.CreateHBox(vbox, "Cards_6_10", 8f, 94f);
                for (int v = 6; v <= 10; v++) AddCardButton(row2, actor, v);
            }
            else if (_engine.Phase == BigOrSmallPhase.BettorPredictAndBet)
            {
                int bettor = _engine.BettorId;
                int maxChips = _engine.Chips[bettor];
                _betAmount = Mathf.Clamp(_betAmount, 0, maxChips);

                var hdr = UIFactory.CreateText(vbox,
                    $"베팅 플레이어 P{bettor + 1}: 딜러 [{_engine.CurrentDealerCard}]보다 숨겨진 카드가 클까(BIG)? 작을까(SMALL)?",
                    25, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 18);
                UIFactory.AddTextShadow(hdr);
                UIFactory.SetLayoutHeight(hdr, 48f);

                // BIG vs SMALL Toggle Buttons
                var choiceRow = UIFactory.CreateHBox(vbox, "ChoiceRow", 14f, 94f);
                UIFactory.CreateButton(choiceRow, "▲ BIG (더 크다)",
                    _choice == BigSmallChoice.Big ? UIFactory.Blue : UIFactory.PanelLight,
                    UIFactory.TextMain, () => { _choice = BigSmallChoice.Big; RebuildUI(); }, 28, 94f);
                UIFactory.CreateButton(choiceRow, "▼ SMALL (더 작다)",
                    _choice == BigSmallChoice.Small ? UIFactory.Crimson : UIFactory.PanelLight,
                    UIFactory.TextMain, () => { _choice = BigSmallChoice.Small; RebuildUI(); }, 28, 94f);

                // Bet Amount Stepper
                var betRow = UIFactory.CreateHBox(vbox, "BetRow", 8f, 84f);
                UIFactory.CreateButton(betRow, "-1", UIFactory.PanelLight, UIFactory.TextMain, () => { _betAmount = Mathf.Max(0, _betAmount - 1); RebuildUI(); }, 30, 84f);
                var betBox = UIFactory.CreateOrnamentalPanel(betRow, "BetVal", Color.white, stretch: false, raycast: false);
                var bt = UIFactory.CreateText(betBox, $"베팅: {_betAmount} / {maxChips}칩", 26, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 18);
                UIFactory.AddTextShadow(bt);
                UIFactory.Stretch(bt.rectTransform, 8, 4);
                UIFactory.CreateButton(betRow, "+1", UIFactory.Blue, UIFactory.TextMain, () => { _betAmount = Mathf.Min(maxChips, _betAmount + 1); RebuildUI(); }, 30, 84f);
                UIFactory.CreateButton(betRow, "올인!", UIFactory.Crimson, UIFactory.TextMain, () => { _betAmount = maxChips; RebuildUI(); }, 26, 84f);

                string choiceKr = _choice == BigSmallChoice.Big ? "BIG (더 크다)" : "SMALL (더 작다)";
                UIFactory.CreateButton(vbox, $"'{choiceKr}' 에 {_betAmount}칩 베팅 확정!",
                    UIFactory.Gold, UIFactory.TextDark, () => OnSubmitBet(bettor), 29, 92f);
            }

            // Remaining Opponent Card Counter Helper (Strategic Card Counting!)
            int opp = _mode == MatchMode.LocalPassAndPlay ? _engine.BettorId : 1;
            var oppCards = _engine.GetRemainingCards(opp);
            var cntBox = UIFactory.CreateOrnamentalPanel(vbox, "OppCardsBox", Color.white, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(cntBox, 72f);
            var cntTxt = UIFactory.CreateText(cntBox,
                $"P{opp + 1} 남은 카드 추적: [ {string.Join(" · ", oppCards)} ]",
                23, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 18);
            UIFactory.AddTextShadow(cntTxt);
            UIFactory.Stretch(cntTxt.rectTransform, 18, 6);
        }

        private void AddCardButton(Transform row, int playerId, int value)
        {
            bool avail = _engine.HasCard(playerId, value);
            Color bg = avail ? (value > _engine.CurrentDealerCard ? UIFactory.Blue : (value < _engine.CurrentDealerCard ? UIFactory.Crimson : UIFactory.PanelLight))
                             : UIFactory.BgDark;
            var btn = UIFactory.CreateButton(row, avail ? value.ToString() : "✕",
                bg, avail ? UIFactory.TextMain : UIFactory.TextMuted,
                avail ? () => OnPickContesterCard(playerId, value) : null, 32, 94f);
            btn.interactable = avail;
        }

        private static string FormatDelta(int d) => d > 0 ? $"+{d}칩" : (d < 0 ? $"{d}칩" : "0칩");

        private void OnPickContesterCard(int playerId, int cardValue)
        {
            if (_mode == MatchMode.OnlineMultiplayer && _app.NetClient.IsConnected)
            {
                _app.NetClient.SendJson(NetProtocol.BigOrSmallPickCard(cardValue));
                _status = $"카드 [{cardValue}] 비공개 제출 완료 — 상대 베팅 대기 중...";
                RebuildUI();
                return;
            }

            var res = _engine.SubmitContesterCard(playerId, cardValue);
            _status = res.Message;
            if (res.Ok)
            {
                _betAmount = Mathf.Min(2, _engine.Chips[_engine.BettorId]);
                MaybeAdvanceAI();
            }
            RebuildUI();
        }

        private void OnSubmitBet(int bettorId)
        {
            if (_mode == MatchMode.OnlineMultiplayer && _app.NetClient.IsConnected)
            {
                _app.NetClient.SendJson(NetProtocol.BigOrSmallBet(_choice == BigSmallChoice.Big, _betAmount));
                _status = $"베팅 전송 완료 ({_choice} / {_betAmount}칩)...";
                RebuildUI();
                return;
            }

            var res = _engine.SubmitBet(bettorId, _choice, _betAmount, out var rr);
            if (!res.Ok) { _status = res.Message; RebuildUI(); return; }
            if (rr != null)
            {
                string pred = rr.Prediction == BigSmallChoice.Big ? "BIG" : "SMALL";
                _status = rr.WasTie
                    ? $"R{rr.RoundNumber} 동점! 딜러 [{rr.DealerCard}] = 카드 [{rr.ContesterCard}] (베팅 칩 반환)"
                    : $"R{rr.RoundNumber}: 딜러 [{rr.DealerCard}] vs 카드 [{rr.ContesterCard}] → {pred} {(rr.BettorCorrect ? "적중!" : "실패!")}";
            }
            MaybeAdvanceAI();
            RebuildUI();
        }

        private void MaybeAdvanceAI()
        {
            if (_mode != MatchMode.VsAI || _engine.Phase == BigOrSmallPhase.Finished) return;

            int safety = 0;
            while (_engine.Phase != BigOrSmallPhase.Finished && safety++ < 4)
            {
                if (_engine.Phase == BigOrSmallPhase.ContesterPickCard && _engine.ContesterId == 1)
                {
                    int aiCard = _engine.ChooseAIContesterCard(1, _rng);
                    _engine.SubmitContesterCard(1, aiCard);
                    _betAmount = Mathf.Min(2, _engine.Chips[0]);
                    _status = $"AI가 딜러 [{_engine.CurrentDealerCard}]에 맞설 카드를 숨겼습니다! BIG/SMALL을 예측해 베팅하세요!";
                    break;
                }
                else if (_engine.Phase == BigOrSmallPhase.BettorPredictAndBet && _engine.BettorId == 1)
                {
                    var aiBet = _engine.ChooseAIBet(1, _rng);
                    _engine.SubmitBet(1, aiBet.Choice, aiBet.BetAmount, out var rr);
                    if (rr != null)
                    {
                        string pred = rr.Prediction == BigSmallChoice.Big ? "BIG" : "SMALL";
                        _status = $"R{rr.RoundNumber} 공개! 딜러 [{rr.DealerCard}] vs 내 카드 [{rr.ContesterCard}] | AI {pred}({rr.BetAmount}칩) {(rr.WasTie ? "동점 반환" : (rr.BettorCorrect ? "적중" : "폭파!"))}";
                    }
                }
                else break;
            }
        }
    }
}
