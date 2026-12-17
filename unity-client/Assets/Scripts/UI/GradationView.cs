using System.Linq;
using MindArena.Core;
using MindArena.Core.Gradation;
using MindArena.Core.Protocol;
using UnityEngine;
using UnityEngine.UI;

namespace MindArena.UI
{
    /// <summary>
    /// Responsive Gradation View (7 symmetric shade cups).
    /// Explicit childControlHeight layout guarantees zero overlap on both Setup (+/-) and Battle cup rows.
    /// </summary>
    public sealed class GradationView : MonoBehaviour, IOnlineGameView
    {
        private MindArenaApp _app;
        private RectTransform _root;
        private MatchMode _mode;
        private GradationEngine _engine;
        private readonly SystemRng _rng = new SystemRng();

        private int _setupPlayer = 0;
        private string _roomCode = "";
        private int[] _draftCups = { 0, 1, 5, 5, 6, 6, 7 };
        private string _status = "1~7번 대칭 명도 통에 오름차순 & 총합 30 이하로 배치하세요!";

        public void OnOnlineStateUpdate(string fullEnvelopeJson, int mySeat, string roomCode)
        {
            _setupPlayer = mySeat;
            _roomCode = roomCode;
            string phase = NetProtocol.ReadString(fullEnvelopeJson, "phase", "SetupCups");
            int round = NetProtocol.ReadInt(fullEnvelopeJson, "round", 1);
            int leader = NetProtocol.ReadInt(fullEnvelopeJson, "leader", 0);
            string shade = NetProtocol.ReadString(fullEnvelopeJson, "pendingLeaderShade", "");
            int[] sc = NetProtocol.ReadIntArray(fullEnvelopeJson, "scores");
            if (sc.Length == 2) { _engine.Scores[0] = sc[0]; _engine.Scores[1] = sc[1]; }
            _status = string.IsNullOrEmpty(shade)
                ? $"[방 {roomCode} · P{mySeat + 1}] R{round}/7 · 선공 P{leader + 1} · {phase}"
                : $"[방 {roomCode} · P{mySeat + 1}] R{round}/7 · 선공 제출 색상: {shade} (대응 통 선택!)";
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
            _engine = new GradationEngine(0);
            _setupPlayer = 0;
            _draftCups = new[] { 0, 1, 5, 5, 6, 6, 7 };
            if (_mode == MatchMode.VsAI)
            {
                _engine.SubmitSetup(1, _engine.GenerateAISetup(_rng));
                _status = "AI 7개 통 배치 완료! 내 7개 통(오름차순 · 합 ≤ 30)을 설정하세요.";
            }
            else
            {
                _status = "P1 비밀 배치: 1번→7번 오름차순, 0~9 각 최대 2개, 합계 ≤ 30";
            }
            RebuildUI();
        }

        private static Color ShadeToColor(CupShade shade)
        {
            switch (shade)
            {
                case CupShade.Black: return new Color32(24, 26, 36, 255);
                case CupShade.DarkGray: return new Color32(72, 78, 94, 255);
                case CupShade.LightGray: return new Color32(138, 146, 164, 255);
                default: return new Color32(236, 240, 248, 255);
            }
        }

        private void RebuildUI()
        {
            UIFactory.ClearChildren(_root);
            var vbox = UIFactory.CreateVBox(_root, "GradVBox", 12f, 18);
            UIFactory.Stretch(vbox);

            string roomSuffix = _mode == MatchMode.OnlineMultiplayer && !string.IsNullOrEmpty(_roomCode) ? $" | 방 [{_roomCode}]" : "";
            UIFactory.BuildTopBar(vbox, "그라데이션 (Gradation)",
                $"R{_engine.RoundNumber}/7 | P1 {_engine.Scores[0]} : {_engine.Scores[1]} P2{roomSuffix}",
                () => _app.ReturnToLobby(this),
                () => _app.ShowTutorial(GameId.Gradation));

            var statusBar = UIFactory.CreatePanel(vbox, "StatusBar", UIFactory.PanelLight, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(statusBar, 52f);
            var st = UIFactory.CreateText(statusBar, _status, 20, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
            UIFactory.Stretch(st.rectTransform, 14, 4);

            if (_engine.Phase == GradationPhase.SetupCups)
            {
                int sum = _draftCups.Sum();
                var valCheck = GradationEngine.ValidateSetup(_draftCups);
                var sumBar = UIFactory.CreatePanel(vbox, "SumBar", UIFactory.Panel, stretch: false, raycast: false);
                UIFactory.SetLayoutHeight(sumBar, 50f);
                var sumTxt = UIFactory.CreateText(sumBar,
                    $"P{_setupPlayer + 1} 배치 합계: {sum} / 30   ({(valCheck.Ok ? "유효함 ✓" : valCheck.Message)})",
                    22, valCheck.Ok ? UIFactory.Emerald : UIFactory.Crimson, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
                UIFactory.Stretch(sumTxt.rectTransform, 12, 4);

                var shadeGuide = UIFactory.CreateText(vbox,
                    "대칭 명도 구조: 1번=7번(검정) · 2번=6번(진회) · 3번=5번(연회) · 4번(흰색)",
                    19, UIFactory.TextMuted, TextAnchor.MiddleCenter, FontStyle.Normal, bestFit: true);
                UIFactory.SetLayoutHeight(shadeGuide, 34f);

                // 7 Cup Editor Columns
                var cupRow = UIFactory.CreateHBox(vbox, "SetupCups", 8f, 340f);
                for (int i = 0; i < GradationEngine.CupCount; i++)
                {
                    int idx = i;
                    var shade = GradationEngine.GetShade(idx);
                    var col = UIFactory.CreateVBox(cupRow, $"Cup_{i}", 10f, 8);
                    var bgImg = col.gameObject.AddComponent<Image>();
                    bgImg.color = ShadeToColor(shade);
                    bgImg.raycastTarget = false;
                    Color tcol = shade == CupShade.White ? UIFactory.TextDark : UIFactory.TextMain;

                    var hdr = UIFactory.CreateText(col, $"{i + 1}번", 20, tcol, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
                    UIFactory.SetLayoutHeight(hdr, 34f);

                    UIFactory.CreateButton(col, "+", UIFactory.Blue, UIFactory.TextMain, () => ChangeDraft(idx, +1), 28, 66f);

                    var valT = UIFactory.CreateText(col, _draftCups[idx].ToString(), 44,
                        shade == CupShade.White ? UIFactory.TextDark : UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
                    UIFactory.SetLayoutHeight(valT, preferred: 96f, min: 70f, flexible: 1f);

                    UIFactory.CreateButton(col, "-", UIFactory.PanelLight, UIFactory.TextMain, () => ChangeDraft(idx, -1), 28, 66f);
                }

                // Spacer pushes action buttons cleanly without overlapping
                var spacer = new GameObject("Spacer", typeof(RectTransform), typeof(LayoutElement));
                spacer.transform.SetParent(vbox, false);
                UIFactory.SetLayoutHeight(spacer.transform, preferred: 40f, min: 10f, flexible: 1f);

                UIFactory.CreateButton(vbox, "추천 전략 배치 자동 세팅 (합 30)", UIFactory.Purple, UIFactory.TextMain, () =>
                {
                    _draftCups = _engine.GenerateAISetup(_rng);
                    RebuildUI();
                }, 23, 74f);

                var okBtn = UIFactory.CreateButton(vbox, $"P{_setupPlayer + 1} 비밀 배치 확정",
                    valCheck.Ok ? UIFactory.Gold : UIFactory.Panel, valCheck.Ok ? UIFactory.TextDark : UIFactory.TextMuted,
                    valCheck.Ok ? OnConfirmSetup : null, 25, 84f);
                okBtn.interactable = valCheck.Ok;
                return;
            }

            // Battle Arena Display (flex height)
            var arena = UIFactory.CreatePanel(vbox, "Arena", UIFactory.Panel, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(arena, preferred: 440f, min: 280f, flexible: 1f);
            var av = UIFactory.CreateVBox(arena, "ArenaVBox", 14f, 20);
            UIFactory.Stretch(av);

            var pendingShade = _engine.GetPendingLeaderShade();
            if (pendingShade.HasValue)
            {
                var pCup = UIFactory.CreatePanel(av, "PendingCup", ShadeToColor(pendingShade.Value), stretch: false, raycast: false);
                UIFactory.SetLayoutHeight(pCup, preferred: 180f, min: 130f, flexible: 1f);
                var pt = UIFactory.CreateText(pCup,
                    $"선공 P{_engine.LeaderId + 1} 제출 통 색상:\n{GradationEngine.GetShadeLabel(pendingShade.Value)}  [숫자 비공개 ?]",
                    26, pendingShade.Value == CupShade.White ? UIFactory.TextDark : UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
                UIFactory.Stretch(pt.rectTransform, 18, 12);
            }
            else if (_engine.History.Count > 0)
            {
                var last = _engine.History.Last();
                string wStr = last.RoundWinnerId == -1 ? "무승부!" : $"P{last.RoundWinnerId + 1} 승리 (+1점)";
                var resBox = UIFactory.CreatePanel(av, "LastResult", UIFactory.PanelLight, stretch: false, raycast: false);
                UIFactory.SetLayoutHeight(resBox, preferred: 180f, min: 130f, flexible: 1f);
                var lt = UIFactory.CreateText(resBox,
                    $"직전 R{last.RoundNumber} 개봉 결과:\n선공 P{last.LeaderId + 1} [{last.LeaderValue}]  VS  후공 P{1 - last.LeaderId + 1} [{last.DefenderValue}]  →  {wStr}",
                    24, UIFactory.Emerald, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
                UIFactory.Stretch(lt.rectTransform, 18, 12);
            }
            else
            {
                var waitBox = UIFactory.CreatePanel(av, "WaitBox", UIFactory.PanelLight, stretch: false, raycast: false);
                UIFactory.SetLayoutHeight(waitBox, preferred: 180f, min: 130f, flexible: 1f);
                var wt = UIFactory.CreateText(waitBox, $"라운드 1 시작! 선공 P{_engine.LeaderId + 1}이 제출할 통을 고르세요.",
                    24, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Normal, bestFit: true);
                UIFactory.Stretch(wt.rectTransform, 18, 12);
            }

            // History summary
            string histLine = string.Join("  |  ", _engine.History.Select(h => $"R{h.RoundNumber}: {h.LeaderValue}v{h.DefenderValue}"));
            var hl = UIFactory.CreateText(av, string.IsNullOrEmpty(histLine) ? "개봉 기록 대기 중..." : histLine,
                20, UIFactory.TextMuted, TextAnchor.MiddleCenter, FontStyle.Normal, bestFit: true);
            UIFactory.SetLayoutHeight(hl, 54f);

            if (_engine.Phase == GradationPhase.Finished)
            {
                string endStr = _engine.WinnerId == -2 ? "7라운드 동점! 재대결 필요" : $"최종 승리: P{_engine.WinnerId + 1} ({_engine.Scores[0]}:{_engine.Scores[1]})";
                UIFactory.CreateButton(vbox, endStr + " — 다시 하기", UIFactory.Emerald, UIFactory.TextDark, StartMatch, 26, 92f);
                return;
            }

            // Active Actor's 7 Cups
            int actor = _engine.Phase == GradationPhase.LeaderPick ? _engine.LeaderId : (1 - _engine.LeaderId);
            var myCups = _engine.GetOwnCups(actor);
            var turnBanner = UIFactory.CreateText(vbox,
                $"현재 선택 차례: P{actor + 1} ({(_engine.Phase == GradationPhase.LeaderPick ? "선공 제출" : "후공 대응")})",
                22, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
            UIFactory.SetLayoutHeight(turnBanner, 42f);

            var pickRow = UIFactory.CreateHBox(vbox, "PickCups", 8f, 220f);
            for (int i = 0; i < GradationEngine.CupCount; i++)
            {
                int idx = i;
                bool used = _engine.IsCupUsed(actor, idx);
                var shade = GradationEngine.GetShade(idx);
                Color bg = used ? UIFactory.Panel : ShadeToColor(shade);
                Color tc = used ? UIFactory.TextMuted : (shade == CupShade.White ? UIFactory.TextDark : UIFactory.Gold);
                string lbl = used ? $"{i + 1}번\n사용됨" : $"{i + 1}번\n[{myCups[idx]}]";
                var b = UIFactory.CreateButton(pickRow, lbl, bg, tc, used ? null : () => OnPickCup(actor, idx), 24, 220f);
                b.interactable = !used;
            }
        }

        private void ChangeDraft(int idx, int delta)
        {
            _draftCups[idx] = Mathf.Clamp(_draftCups[idx] + delta, 0, 9);
            RebuildUI();
        }

        private void OnConfirmSetup()
        {
            if (_mode == MatchMode.OnlineMultiplayer && _app.NetClient.IsConnected)
            {
                var check = GradationEngine.ValidateSetup(_draftCups);
                if (!check.Ok) { _status = check.Message; RebuildUI(); return; }
                _app.NetClient.SendJson(NetProtocol.GradationSetup(_draftCups));
                _engine.SubmitSetup(_setupPlayer, _draftCups);
                _status = "7개 통 비밀 배치 서버 전송 완료 — 상대 배치 대기 중...";
                RebuildUI();
                return;
            }
            var res = _engine.SubmitSetup(_setupPlayer, _draftCups);
            if (!res.Ok) { _status = res.Message; RebuildUI(); return; }
            if (_engine.Phase == GradationPhase.SetupCups)
            {
                _setupPlayer = 1;
                _draftCups = new[] { 0, 2, 4, 4, 5, 7, 8 };
                _status = "P1 배치 완료! 이제 P2의 비밀 배치를 진행하세요.";
            }
            else
            {
                _status = "7라운드 대결 개시!";
                MaybeRunAI();
            }
            RebuildUI();
        }

        private void OnPickCup(int actor, int cupIdx)
        {
            if (_mode == MatchMode.OnlineMultiplayer && _app.NetClient.IsConnected)
            {
                _app.NetClient.SendJson(NetProtocol.GradationPickCup(cupIdx));
                _status = $"{cupIdx + 1}번 통 제출 전송 완료 — 서버 판정 대기 중...";
                RebuildUI();
                return;
            }
            if (_engine.Phase == GradationPhase.LeaderPick)
            {
                var r = _engine.LeaderSelectCup(actor, cupIdx);
                _status = r.Message;
            }
            else if (_engine.Phase == GradationPhase.DefenderPick)
            {
                var r = _engine.DefenderSelectCup(actor, cupIdx, out var rr);
                if (r.Ok && rr != null)
                    _status = $"R{rr.RoundNumber} 개봉! 선공 {rr.LeaderValue} vs 후공 {rr.DefenderValue}";
            }
            MaybeRunAI();
            RebuildUI();
        }

        private void MaybeRunAI()
        {
            if (_mode != MatchMode.VsAI) return;
            int safety = 0;
            while (_engine.Phase != GradationPhase.Finished && safety++ < 4)
            {
                if (_engine.Phase == GradationPhase.LeaderPick && _engine.LeaderId == 1)
                {
                    int c = _engine.ChooseAILeaderCup(1, _rng);
                    _engine.LeaderSelectCup(1, c);
                    _status = $"AI(선공)가 {GradationEngine.GetShadeLabel(GradationEngine.GetShade(c))} 통을 냈습니다! 대응 통을 선택하세요.";
                    break;
                }
                else if (_engine.Phase == GradationPhase.DefenderPick && _engine.LeaderId == 0)
                {
                    int c = _engine.ChooseAIDefenderCup(1, _rng);
                    _engine.DefenderSelectCup(1, c, out var rr);
                    if (rr != null)
                        _status = $"R{rr.RoundNumber} 결과: 나 [{rr.LeaderValue}] vs AI [{rr.DefenderValue}]";
                }
                else break;
            }
        }
    }
}
