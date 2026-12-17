using System.Linq;
using MindArena.Core;
using MindArena.Core.Gradation;
using MindArena.Core.Protocol;
using UnityEngine;
using UnityEngine.UI;

namespace MindArena.UI
{
    /// <summary>
    /// Responsive Gradation View (7 symmetric gothic shade chalices).
    /// Displays QA-approved 2.5D Black / DarkGray / LightGray / White sealed chalices,
    /// gilded leaf banner, wax-sealed postcard battle arena, and enlarged high-legibility typography.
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
        private string _status = "1~7번 대칭 명도 성배에 오름차순 & 총합 30 이하로 배치하세요!";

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
                : $"[방 {roomCode} · P{mySeat + 1}] R{round}/7 · 선공 제출 색상: {shade} (대응 성배 선택!)";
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
                _status = "AI 7개 성배 배치 완료! 내 7개 성배(오름차순 · 합 ≤ 30)를 설정하세요.";
            }
            else
            {
                _status = "P1 비밀 배치: 1번→7번 오름차순, 0~9 각 최대 2개, 합계 ≤ 30";
            }
            RebuildUI();
        }

        private void RebuildUI()
        {
            UIFactory.ClearChildren(_root);
            var vbox = UIFactory.CreateVBox(_root, "GradVBox", 12f, 16);
            UIFactory.Stretch(vbox);

            string roomSuffix = _mode == MatchMode.OnlineMultiplayer && !string.IsNullOrEmpty(_roomCode) ? $" | 방 [{_roomCode}]" : "";
            UIFactory.BuildTopBar(vbox, "그라데이션 (Gradation)",
                $"R{_engine.RoundNumber}/7 | P1 {_engine.Scores[0]} : {_engine.Scores[1]} P2{roomSuffix}",
                () => _app.ReturnToLobby(this),
                () => _app.ShowTutorial(GameId.Gradation));

            UIFactory.CreateLeafBanner(vbox, "StatusBanner", _status, 25, UIFactory.Gold, height: 66f);

            if (_engine.Phase == GradationPhase.SetupCups)
            {
                int sum = _draftCups.Sum();
                var valCheck = GradationEngine.ValidateSetup(_draftCups);
                var sumBar = UIFactory.CreateOrnamentalPanel(vbox, "SumBar", Color.white, stretch: false, raycast: false);
                UIFactory.SetLayoutHeight(sumBar, 58f);
                var sumTxt = UIFactory.CreateText(sumBar,
                    $"P{_setupPlayer + 1} 배치 합계: {sum} / 30   ({(valCheck.Ok ? "유효함 ✓" : valCheck.Message)})",
                    26, valCheck.Ok ? UIFactory.Emerald : UIFactory.Crimson, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 19);
                UIFactory.AddTextShadow(sumTxt);
                UIFactory.Stretch(sumTxt.rectTransform, 18, 6);

                var shadeGuide = UIFactory.CreateText(vbox,
                    "대칭 명도 구조: 1=7(검정) · 2=6(진회) · 3=5(연회) · 4(흰색)",
                    24, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 18);
                UIFactory.AddTextShadow(shadeGuide);
                UIFactory.SetLayoutHeight(shadeGuide, 40f);

                // 7 Gothic Chalice Editor Columns
                var cupRow = UIFactory.CreateHBox(vbox, "SetupCups", 8f, 386f);
                for (int i = 0; i < GradationEngine.CupCount; i++)
                {
                    int idx = i;
                    var shade = GradationEngine.GetShade(idx);
                    var col = UIFactory.CreateVBox(cupRow, $"Cup_{i}", 8f, 6);
                    var bgImg = col.gameObject.AddComponent<Image>();
                    var frameSp = ArtLibrary.PanelFrame9Slice;
                    if (frameSp != null)
                    {
                        bgImg.sprite = frameSp;
                        bgImg.type = Image.Type.Sliced;
                        bgImg.color = Color.white;
                    }
                    else
                    {
                        bgImg.color = UIFactory.Panel;
                    }
                    bgImg.raycastTarget = false;

                    var hdr = UIFactory.CreateText(col, $"{i + 1}번", 23, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 17);
                    UIFactory.AddTextShadow(hdr);
                    UIFactory.SetLayoutHeight(hdr, 34f);

                    UIFactory.CreateButton(col, "+", UIFactory.Blue, UIFactory.TextMain, () => ChangeDraft(idx, +1), 34, 68f);

                    // Sculpted 2.5D Sealed Chalice with big outlined number overlaid cleanly
                    var chaliceRt = UIFactory.CreateImage(col, "ChaliceSprite", ArtLibrary.GetGradationCup(shade), Color.white,
                        stretch: false, raycast: false, sliced: false, preserveAspect: true);
                    UIFactory.SetLayoutHeight(chaliceRt, preferred: 162f, min: 120f, flexible: 1f);

                    Color numCol = shade == CupShade.White ? UIFactory.TextDark : UIFactory.Gold;
                    var valT = UIFactory.CreateText(chaliceRt, _draftCups[idx].ToString(), 54, numCol,
                        TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 28);
                    if (shade != CupShade.White) UIFactory.AddTextOutline(valT, new Color32(6, 8, 12, 245), 2.4f);
                    UIFactory.Stretch(valT.rectTransform, 4, 4);

                    UIFactory.CreateButton(col, "-", UIFactory.PanelLight, UIFactory.TextMain, () => ChangeDraft(idx, -1), 34, 68f);
                }

                var spacer = new GameObject("Spacer", typeof(RectTransform), typeof(LayoutElement));
                spacer.transform.SetParent(vbox, false);
                UIFactory.SetLayoutHeight(spacer.transform, preferred: 24f, min: 8f, flexible: 1f);

                UIFactory.CreateButton(vbox, "추천 전략 배치 자동 세팅 (합 30)", UIFactory.Purple, UIFactory.TextMain, () =>
                {
                    _draftCups = _engine.GenerateAISetup(_rng);
                    RebuildUI();
                }, 27, 82f);

                var okBtn = UIFactory.CreateButton(vbox, $"P{_setupPlayer + 1} 비밀 배치 확정",
                    valCheck.Ok ? UIFactory.Gold : UIFactory.Panel, valCheck.Ok ? UIFactory.TextDark : UIFactory.TextMuted,
                    valCheck.Ok ? OnConfirmSetup : null, 29, 88f);
                okBtn.interactable = valCheck.Ok;
                return;
            }

            // Battle Arena Display framed as a Gilded Postcard (엽서/초대장 with Devil Wax Seal)
            var arena = UIFactory.CreatePostcardPanel(vbox, "Arena", stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(arena, preferred: 460f, min: 300f, flexible: 1f);
            var av = UIFactory.CreateVBox(arena, "ArenaVBox", 14f, 34);
            UIFactory.Stretch(av);

            var pendingShade = _engine.GetPendingLeaderShade();
            if (pendingShade.HasValue)
            {
                var pRow = UIFactory.CreateHBox(av, "PendingRow", 16f, 220f);
                var pCup = UIFactory.CreateImage(pRow, "PendingCup", ArtLibrary.GetGradationCup(pendingShade.Value), Color.white,
                    stretch: false, raycast: false, sliced: false, preserveAspect: true);
                var cupLe = pCup.gameObject.AddComponent<LayoutElement>();
                cupLe.minWidth = 200f;
                cupLe.preferredWidth = 220f;
                cupLe.flexibleWidth = 0f;

                var qTxt = UIFactory.CreateText(pCup, "?", 64,
                    pendingShade.Value == CupShade.White ? UIFactory.TextDark : UIFactory.Gold,
                    TextAnchor.MiddleCenter, FontStyle.Bold);
                if (pendingShade.Value != CupShade.White) UIFactory.AddTextOutline(qTxt, null, 2.5f);
                UIFactory.Stretch(qTxt.rectTransform, 6, 6);

                var infoBox = UIFactory.CreateOrnamentalPanel(pRow, "PendingInfo", Color.white, stretch: false, raycast: false);
                var infoLe = infoBox.gameObject.AddComponent<LayoutElement>();
                infoLe.flexibleWidth = 1f;
                var pt = UIFactory.CreateText(infoBox,
                    $"선공 P{_engine.LeaderId + 1} 제출 성배:\n{GradationEngine.GetShadeLabel(pendingShade.Value)}\n[숫자 비공개 ?]",
                    30, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 20);
                UIFactory.AddTextShadow(pt);
                UIFactory.Stretch(pt.rectTransform, 18, 12);
            }
            else if (_engine.History.Count > 0)
            {
                var last = _engine.History.Last();
                string wStr = last.RoundWinnerId == -1 ? "무승부!" : $"P{last.RoundWinnerId + 1} 승리 (+1점)";
                var resBox = UIFactory.CreateOrnamentalPanel(av, "LastResult", Color.white, stretch: false, raycast: false);
                UIFactory.SetLayoutHeight(resBox, preferred: 210f, min: 150f, flexible: 1f);
                var lt = UIFactory.CreateText(resBox,
                    $"직전 R{last.RoundNumber} 성배 개봉 결과:\n선공 P{last.LeaderId + 1} [{last.LeaderValue}]  VS  후공 P{1 - last.LeaderId + 1} [{last.DefenderValue}]\n→  {wStr}",
                    29, UIFactory.Emerald, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 21);
                UIFactory.AddTextShadow(lt);
                UIFactory.Stretch(lt.rectTransform, 22, 16);
            }
            else
            {
                var waitBox = UIFactory.CreateOrnamentalPanel(av, "WaitBox", Color.white, stretch: false, raycast: false);
                UIFactory.SetLayoutHeight(waitBox, preferred: 210f, min: 150f, flexible: 1f);
                var wt = UIFactory.CreateText(waitBox, $"라운드 1 시작!\n선공 P{_engine.LeaderId + 1}이 제출할 성배를 고르세요.",
                    29, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 21);
                UIFactory.AddTextShadow(wt);
                UIFactory.Stretch(wt.rectTransform, 22, 16);
            }

            // History summary
            string histLine = string.Join("  |  ", _engine.History.Select(h => $"R{h.RoundNumber}: {h.LeaderValue}v{h.DefenderValue}"));
            var hl = UIFactory.CreateText(av, string.IsNullOrEmpty(histLine) ? "성배 개봉 기록 대기 중..." : histLine,
                24, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 18);
            UIFactory.AddTextShadow(hl);
            UIFactory.SetLayoutHeight(hl, 56f);

            if (_engine.Phase == GradationPhase.Finished)
            {
                string endStr = _engine.WinnerId == -2 ? "7라운드 동점! 재대결 필요" : $"최종 승리: P{_engine.WinnerId + 1} ({_engine.Scores[0]}:{_engine.Scores[1]})";
                UIFactory.CreateButton(vbox, endStr + " — 다시 하기", UIFactory.Emerald, UIFactory.TextDark, StartMatch, 29, 96f);
                return;
            }

            // Active Actor's 7 Sculpted Gothic Chalices
            int actor = _engine.Phase == GradationPhase.LeaderPick ? _engine.LeaderId : (1 - _engine.LeaderId);
            var myCups = _engine.GetOwnCups(actor);
            var turnBanner = UIFactory.CreateText(vbox,
                $"현재 선택 차례: P{actor + 1} ({(_engine.Phase == GradationPhase.LeaderPick ? "선공 제출" : "후공 대응")})",
                27, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 20);
            UIFactory.AddTextShadow(turnBanner);
            UIFactory.SetLayoutHeight(turnBanner, 46f);

            var pickRow = UIFactory.CreateHBox(vbox, "PickCups", 8f, 250f);
            for (int i = 0; i < GradationEngine.CupCount; i++)
            {
                int idx = i;
                bool used = _engine.IsCupUsed(actor, idx);
                var shade = GradationEngine.GetShade(idx);

                var btnGo = new GameObject($"PickCup_{i}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
                btnGo.transform.SetParent(pickRow, false);
                var le = btnGo.GetComponent<LayoutElement>();
                le.minHeight = 250f;
                le.preferredHeight = 250f;

                var bg = btnGo.GetComponent<Image>();
                bg.sprite = ArtLibrary.PanelFrame9Slice;
                bg.type = bg.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
                bg.color = used ? new Color32(110, 114, 128, 180) : Color.white;
                bg.raycastTarget = true;

                var btn = btnGo.GetComponent<Button>();
                btn.targetGraphic = bg;
                btn.interactable = !used;
                if (!used) btn.onClick.AddListener(() => OnPickCup(actor, idx));

                // Top slot number
                var topNum = UIFactory.CreateText(btnGo.transform, $"{i + 1}번", 22, used ? UIFactory.TextMuted : UIFactory.Gold,
                    TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 16);
                topNum.rectTransform.anchorMin = new Vector2(0.08f, 0.80f);
                topNum.rectTransform.anchorMax = new Vector2(0.92f, 0.96f);
                topNum.rectTransform.offsetMin = Vector2.zero;
                topNum.rectTransform.offsetMax = Vector2.zero;

                // Sculpted chalice sprite
                var cupImg = UIFactory.CreateImage(btnGo.transform, "CupSprite", ArtLibrary.GetGradationCup(shade),
                    used ? new Color32(100, 104, 116, 130) : Color.white,
                    stretch: false, raycast: false, sliced: false, preserveAspect: true);
                cupImg.anchorMin = new Vector2(0.06f, 0.10f);
                cupImg.anchorMax = new Vector2(0.94f, 0.80f);
                cupImg.offsetMin = Vector2.zero;
                cupImg.offsetMax = Vector2.zero;

                // Huge crisp number overlaid cleanly on chalice
                Color tc = used ? UIFactory.TextMuted : (shade == CupShade.White ? UIFactory.TextDark : UIFactory.Gold);
                string lbl = used ? "사용" : myCups[idx].ToString();
                var numTxt = UIFactory.CreateText(cupImg, lbl, used ? 24 : 50, tc,
                    TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 18);
                if (!used && shade != CupShade.White) UIFactory.AddTextOutline(numTxt, new Color32(6, 8, 12, 245), 2.4f);
                UIFactory.Stretch(numTxt.rectTransform, 4, 4);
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
                _status = "7개 성배 비밀 배치 서버 전송 완료 — 상대 배치 대기 중...";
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
                _status = "7라운드 성배 대결 개시!";
                MaybeRunAI();
            }
            RebuildUI();
        }

        private void OnPickCup(int actor, int cupIdx)
        {
            if (_mode == MatchMode.OnlineMultiplayer && _app.NetClient.IsConnected)
            {
                _app.NetClient.SendJson(NetProtocol.GradationPickCup(cupIdx));
                _status = $"{cupIdx + 1}번 성배 제출 전송 완료 — 서버 판정 대기 중...";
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
                    _status = $"AI(선공)가 {GradationEngine.GetShadeLabel(GradationEngine.GetShade(c))} 성배를 냈습니다! 대응 성배를 선택하세요.";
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
