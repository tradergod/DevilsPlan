using System.Linq;
using MindArena.Core;
using MindArena.Core.Protocol;
using MindArena.Core.SniperHoldem;
using UnityEngine;
using UnityEngine.UI;

namespace MindArena.UI
{
    /// <summary>
    /// Responsive Sniper Hold'em View with Diablo/WoW dark-fantasy Tarot Cards (Front, Back, Sapphire Hole),
    /// sculpted Arcane Sniper Reticle, gilded leaf banner, wax-sealed showdown scroll, and enlarged typography.
    /// </summary>
    public sealed class SniperHoldemView : MonoBehaviour, IOnlineGameView
    {
        private MindArenaApp _app;
        private RectTransform _root;
        private MatchMode _mode;
        private SniperHoldemEngine _engine;
        private readonly SystemRng _rng = new SystemRng();

        private PokerHandCategory _snipeCat = PokerHandCategory.ThreeOfAKind;
        private int _snipeRank = 7;
        private string _roomCode = "";
        private int _onlineSeat = 0;
        private string _status = "40장 타로 덱(1~10×4, 무늬 없음) · 75칩 달성 시 즉시 생존 이탈!";

        public void OnOnlineStateUpdate(string fullEnvelopeJson, int mySeat, string roomCode)
        {
            _onlineSeat = mySeat;
            _roomCode = roomCode;
            string phase = NetProtocol.ReadString(fullEnvelopeJson, "phase", "BettingRound1");
            int pot = NetProtocol.ReadInt(fullEnvelopeJson, "pot", 0);
            int actor = NetProtocol.ReadInt(fullEnvelopeJson, "actor", 0);
            _status = $"[방 {roomCode} · P{mySeat + 1}] 단계: {phase} | 팟: {pot}칩 | 현재 차례: P{actor + 1}";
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
            int count = _mode == MatchMode.LocalPassAndPlay ? 2 : 5;
            _engine = new SniperHoldemEngine(count, _rng);
            _status = $"핸드 #{_engine.HandNumber} 시작! (목표: 칩 75개 달성 시 즉시 생존!)";
            MaybeAdvanceAI();
            RebuildUI();
        }

        private void RebuildUI()
        {
            UIFactory.ClearChildren(_root);
            var rootBox = UIFactory.CreateVBox(_root, "SniperRootVBox", 10f, 16);
            UIFactory.Stretch(rootBox);

            string roomSuffix = _mode == MatchMode.OnlineMultiplayer && !string.IsNullOrEmpty(_roomCode) ? $" | 방 [{_roomCode}] P{_onlineSeat + 1}" : "";
            UIFactory.BuildTopBar(rootBox, "저격 홀덤 (Sniper Hold'em)",
                $"핸드 #{_engine.HandNumber} | 팟: {_engine.Pot}칩 | {_engine.Phase}{roomSuffix}",
                () => _app.ReturnToLobby(this),
                () => _app.ShowTutorial(GameId.SniperHoldem));

            UIFactory.CreateLeafBanner(rootBox, "StatusBanner", _status, 25, UIFactory.Gold, height: 66f);

            // Scrollable table content so 5 seats + tarot cards + sniper/showdown summary stay crisp & non-overlapping
            var scrollHost = UIFactory.CreatePanel(rootBox, "TableScrollHost", new Color32(10, 12, 20, 130), stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(scrollHost, preferred: 960f, min: 480f, flexible: 1f);
            var (_, vbox) = UIFactory.CreateScrollView(scrollHost, "TableScroll", 14f, 8);

            // Player Table Status Rows framed in Diablo/WoW 9-slice panel
            int seatHeight = Mathf.Max(140, _engine.Players.Count * 54 + 34);
            var seatBox = UIFactory.CreateOrnamentalPanel(vbox, "Seats", Color.white, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(seatBox, seatHeight);
            var sv = UIFactory.CreateVBox(seatBox, "SeatsVBox", 6f, 18);
            UIFactory.Stretch(sv);

            foreach (var p in _engine.Players)
            {
                bool isActor = (_engine.Phase != SniperHoldemPhase.ShowdownSummary && _engine.Phase != SniperHoldemPhase.GameFinished && _engine.CurrentActorId == p.PlayerId);
                string tag = p.Status == PlayerStatus.Survived ? "[생존확정 ★]"
                    : (p.Status == PlayerStatus.Eliminated ? "[탈락 ✕]" : (p.Folded ? "[폴드]" : $"베팅 {p.RoundBet}"));
                string snipeStr = p.DeclaredSniper.HasValue ? $" | 저격: {p.DeclaredSniper.Value}" : "";
                Color rowCol = isActor ? UIFactory.Gold : (p.Status == PlayerStatus.Survived ? UIFactory.Emerald : UIFactory.TextMain);

                var rowT = UIFactory.CreateText(sv, $"{(isActor ? "▶ " : "")}{p.Name}   |   보유: {p.Chips}칩   |   {tag}{snipeStr}",
                    26, rowCol, TextAnchor.MiddleLeft, FontStyle.Bold, bestFit: true, minBestFit: 19);
                UIFactory.AddTextShadow(rowT);
                UIFactory.SetLayoutHeight(rowT, 46f);
            }

            // Community Tarot Cards (2 or 4 cards — revealed parchment front / crimson Devil back)
            var commTitle = UIFactory.CreateText(vbox, "공유 타로 카드 (Community Cards — 1~10, 무늬 없음)", 24, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.AddTextShadow(commTitle);
            UIFactory.SetLayoutHeight(commTitle, 38f);

            var commRow = UIFactory.CreateHBox(vbox, "CommRow", 14f, 190f);
            for (int i = 0; i < 4; i++)
            {
                bool open = i < _engine.CommunityCards.Count;
                var sp = open ? ArtLibrary.SniperCardFront : ArtLibrary.SniperCardBack;
                var card = UIFactory.CreateImage(commRow, $"CC_{i}", sp, Color.white,
                    stretch: false, raycast: false, sliced: false, preserveAspect: true);
                if (open)
                {
                    var ct = UIFactory.CreateText(card, _engine.CommunityCards[i].ToString(),
                        62, UIFactory.TextScrollInk, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 34);
                    UIFactory.Stretch(ct.rectTransform, 8, 8);
                }
            }

            // Active Human Player Hole Tarot Cards (Arcane Sapphire Cards)
            int viewPid = (_mode == MatchMode.LocalPassAndPlay && _engine.Phase != SniperHoldemPhase.ShowdownSummary && _engine.Phase != SniperHoldemPhase.GameFinished)
                ? _engine.CurrentActorId : 0;
            var me = _engine.Players[viewPid];

            var myTitle = UIFactory.CreateText(vbox, $"{me.Name} 개인 패 (Hole Cards)", 25, UIFactory.Blue, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.AddTextShadow(myTitle);
            UIFactory.SetLayoutHeight(myTitle, 38f);

            var holeRow = UIFactory.CreateHBox(vbox, "HoleRow", 24f, 198f);
            for (int i = 0; i < 2; i++)
            {
                var card = UIFactory.CreateImage(holeRow, $"HC_{i}", ArtLibrary.SniperCardHole, Color.white,
                    stretch: false, raycast: false, sliced: false, preserveAspect: true);
                var ct = UIFactory.CreateText(card, me.HoleCards[i].ToString(), 66, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 36);
                UIFactory.AddTextOutline(ct, new Color32(8, 12, 22, 245), 2.5f);
                UIFactory.Stretch(ct.rectTransform, 8, 8);
            }

            // Phase-Specific Controls
            if (_engine.Phase == SniperHoldemPhase.BettingRound1 || _engine.Phase == SniperHoldemPhase.BettingRound2)
            {
                int toCall = Mathf.Max(0, _engine.CurrentRoundHighBet - me.RoundBet);
                int cap = _engine.GetMaxRoundBetCap();
                int raiseTarget = Mathf.Min(cap, _engine.CurrentRoundHighBet + 3);

                var actRow = UIFactory.CreateHBox(vbox, "BetRow", 10f, 92f);
                if (toCall == 0)
                    UIFactory.CreateButton(actRow, "체크 (Check)", UIFactory.Blue, UIFactory.TextMain, () => DoBet(viewPid, "check"), 27, 92f);
                else
                    UIFactory.CreateButton(actRow, $"콜 ({toCall}칩)", UIFactory.Emerald, UIFactory.TextDark, () => DoBet(viewPid, "call"), 27, 92f);

                bool canRaise = raiseTarget > _engine.CurrentRoundHighBet && (raiseTarget - me.RoundBet) <= me.Chips;
                var rb = UIFactory.CreateButton(actRow, $"레이즈 (총 {raiseTarget}칩)", canRaise ? UIFactory.Gold : UIFactory.Panel,
                    canRaise ? UIFactory.TextDark : UIFactory.TextMuted, canRaise ? () => DoBet(viewPid, "raise", raiseTarget) : null, 25, 92f);
                rb.interactable = canRaise;

                UIFactory.CreateButton(actRow, "폴드 (Fold)", UIFactory.Crimson, UIFactory.TextMain, () => DoBet(viewPid, "fold"), 27, 92f);
            }
            else if (_engine.Phase == SniperHoldemPhase.SniperDeclare)
            {
                // Sculpted Gold & Ruby Arcane Sniper Reticle Header
                var snipeBanner = UIFactory.CreatePostcardPanel(vbox, "SnipeHeaderCard", stretch: false, raycast: false);
                UIFactory.SetLayoutHeight(snipeBanner, 108f);

                var retIcon = UIFactory.CreateImage(snipeBanner, "ReticleIcon", ArtLibrary.SniperReticle, Color.white,
                    stretch: false, raycast: false, sliced: false, preserveAspect: true);
                retIcon.anchorMin = new Vector2(0.04f, 0.10f);
                retIcon.anchorMax = new Vector2(0.16f, 0.90f);
                retIcon.offsetMin = Vector2.zero;
                retIcon.offsetMax = Vector2.zero;

                var snipeHdr = UIFactory.CreateText(snipeBanner,
                    $"족보 저격 선언 (풀하우스는 트리플 숫자!)\n현재 조준: {_snipeRank} {SniperDeclaration.CategoryToKr(_snipeCat)}",
                    26, UIFactory.Crimson, TextAnchor.MiddleLeft, FontStyle.Bold, bestFit: true, minBestFit: 19);
                UIFactory.AddTextShadow(snipeHdr);
                snipeHdr.rectTransform.anchorMin = new Vector2(0.18f, 0.10f);
                snipeHdr.rectTransform.anchorMax = new Vector2(0.92f, 0.90f);
                snipeHdr.rectTransform.offsetMin = Vector2.zero;
                snipeHdr.rectTransform.offsetMax = Vector2.zero;

                // Split 7 categories cleanly into 2 wide legible rows (4 + 3) so Korean labels never squash!
                var catRow1 = UIFactory.CreateHBox(vbox, "CatRow1", 8f, 74f);
                foreach (PokerHandCategory c in new[] {
                    PokerHandCategory.FourOfAKind, PokerHandCategory.FullHouse, PokerHandCategory.Straight, PokerHandCategory.ThreeOfAKind })
                {
                    PokerHandCategory capC = c;
                    bool sel = _snipeCat == c;
                    UIFactory.CreateButton(catRow1, SniperDeclaration.CategoryToKr(c),
                        sel ? UIFactory.Crimson : UIFactory.PanelLight, UIFactory.TextMain,
                        () => { _snipeCat = capC; RebuildUI(); }, 24, 74f);
                }

                var catRow2 = UIFactory.CreateHBox(vbox, "CatRow2", 8f, 74f);
                foreach (PokerHandCategory c in new[] {
                    PokerHandCategory.TwoPair, PokerHandCategory.OnePair, PokerHandCategory.HighCard })
                {
                    PokerHandCategory capC = c;
                    bool sel = _snipeCat == c;
                    UIFactory.CreateButton(catRow2, SniperDeclaration.CategoryToKr(c),
                        sel ? UIFactory.Crimson : UIFactory.PanelLight, UIFactory.TextMain,
                        () => { _snipeCat = capC; RebuildUI(); }, 24, 74f);
                }

                var rankRow1 = UIFactory.CreateHBox(vbox, "RankRow1", 8f, 72f);
                for (int r = 1; r <= 5; r++)
                {
                    int rr = r;
                    bool sel = _snipeRank == r;
                    UIFactory.CreateButton(rankRow1, r.ToString(), sel ? UIFactory.Gold : UIFactory.PanelLight,
                        sel ? UIFactory.TextDark : UIFactory.TextMain, () => { _snipeRank = rr; RebuildUI(); }, 28, 72f);
                }

                var rankRow2 = UIFactory.CreateHBox(vbox, "RankRow2", 8f, 72f);
                for (int r = 6; r <= 10; r++)
                {
                    int rr = r;
                    bool sel = _snipeRank == r;
                    UIFactory.CreateButton(rankRow2, r.ToString(), sel ? UIFactory.Gold : UIFactory.PanelLight,
                        sel ? UIFactory.TextDark : UIFactory.TextMain, () => { _snipeRank = rr; RebuildUI(); }, 28, 72f);
                }

                UIFactory.CreateButton(vbox, $"'{_snipeRank} {SniperDeclaration.CategoryToKr(_snipeCat)}' 저격 확정!",
                    UIFactory.Crimson, UIFactory.TextMain, () => DoSnipe(viewPid), 29, 90f);
            }
            else if (_engine.Phase == SniperHoldemPhase.ShowdownSummary)
            {
                int sumH = Mathf.Max(180, _engine.LastShowdown.Count * 52 + 44);
                var sumPanel = UIFactory.CreatePostcardPanel(vbox, "ShowdownPanel", stretch: false, raycast: false);
                UIFactory.SetLayoutHeight(sumPanel, sumH);
                var sumV = UIFactory.CreateVBox(sumPanel, "SumV", 6f, 24);
                UIFactory.Stretch(sumV);

                foreach (var entry in _engine.LastShowdown)
                {
                    string hStr = entry.Hand != null ? entry.Hand.ToString() : "전원 폴드 승리";
                    string snp = entry.WasSniped ? " [✕ 저격 피격 — 죽은 패!]" : "";
                    string gain = entry.ChipsWon > 0 ? $" ★ +{entry.ChipsWon}칩 획득!" : "";
                    var lt = UIFactory.CreateText(sumV, $"{_engine.Players[entry.PlayerId].Name}: {hStr}{snp}{gain}",
                        25, entry.WasSniped ? UIFactory.Crimson : (entry.ChipsWon > 0 ? UIFactory.Emerald : UIFactory.TextMain),
                        TextAnchor.MiddleLeft, FontStyle.Bold, bestFit: true, minBestFit: 18);
                    UIFactory.AddTextShadow(lt);
                    UIFactory.SetLayoutHeight(lt, 44f);
                }

                UIFactory.CreateButton(vbox, "다음 핸드 진행 →", UIFactory.Gold, UIFactory.TextDark, () =>
                {
                    _engine.StartNewHand();
                    _status = $"핸드 #{_engine.HandNumber} 시작!";
                    MaybeAdvanceAI();
                    RebuildUI();
                }, 29, 90f);
            }
            else
            {
                string loserName = _engine.EliminatedLoserId >= 0 ? _engine.Players[_engine.EliminatedLoserId].Name : "-";
                UIFactory.CreateButton(vbox, $"게임 종료! 최종 탈락: {loserName} — 다시 하기",
                    UIFactory.Emerald, UIFactory.TextDark, StartMatch, 29, 94f);
            }
        }

        private void DoBet(int pid, string action, int raiseTotal = 0)
        {
            if (_mode == MatchMode.OnlineMultiplayer && _app.NetClient.IsConnected)
            {
                _app.NetClient.SendJson(NetProtocol.SniperHoldemBet(action, raiseTotal));
                _status = $"베팅({action}) 전송 완료...";
                RebuildUI();
                return;
            }
            var res = _engine.BettingAction(pid, action, raiseTotal);
            if (!res.Ok) _status = res.Message;
            else MaybeAdvanceAI();
            RebuildUI();
        }

        private void DoSnipe(int pid)
        {
            if (_mode == MatchMode.OnlineMultiplayer && _app.NetClient.IsConnected)
            {
                _app.NetClient.SendJson(NetProtocol.SniperHoldemSnipe((int)_snipeCat, _snipeRank));
                _status = $"저격 선언({_snipeRank} {SniperDeclaration.CategoryToKr(_snipeCat)}) 전송 완료...";
                RebuildUI();
                return;
            }
            var res = _engine.DeclareSniper(pid, new SniperDeclaration(_snipeCat, _snipeRank));
            _status = res.Message;
            if (res.Ok) MaybeAdvanceAI();
            RebuildUI();
        }

        private void MaybeAdvanceAI()
        {
            if (_mode != MatchMode.VsAI) return;
            int safety = 0;
            while ((_engine.Phase == SniperHoldemPhase.BettingRound1 ||
                    _engine.Phase == SniperHoldemPhase.BettingRound2 ||
                    _engine.Phase == SniperHoldemPhase.SniperDeclare)
                   && _engine.CurrentActorId != 0 && safety++ < 30)
            {
                _engine.ExecuteAITurn();
            }
        }
    }
}
