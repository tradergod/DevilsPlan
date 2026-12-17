using System.Linq;
using MindArena.Core;
using MindArena.Core.EquationTrafficLight;
using MindArena.Core.Protocol;
using UnityEngine;
using UnityEngine.UI;

namespace MindArena.UI
{
    /// <summary>
    /// Responsive Equation Traffic Light View with Diablo/WoW carved alchemy rune stone tablets,
    /// gilded autumn-leaf status banner, ancient parchment rules scroll (족자),
    /// scrollable full guess history, and enlarged high-legibility keypad & typography.
    /// </summary>
    public sealed class EquationTrafficLightView : MonoBehaviour, IOnlineGameView
    {
        private MindArenaApp _app;
        private RectTransform _root;
        private MatchMode _mode;
        private EquationTrafficLightEngine _engine;
        private readonly SystemRng _rng = new SystemRng();

        private int _activeLocalPlayer = 0;
        private string _roomCode = "";
        private string _buffer = "";
        private string _status = "내 비밀 9칸 정답 등식을 입력하세요 (또는 랜덤 추천 버튼 클릭)";

        public void OnOnlineStateUpdate(string fullEnvelopeJson, int mySeat, string roomCode)
        {
            _activeLocalPlayer = mySeat;
            _roomCode = roomCode;
            string phase = NetProtocol.ReadString(fullEnvelopeJson, "phase", "SetupSecrets");
            int turn = NetProtocol.ReadInt(fullEnvelopeJson, "turn", 1);
            int winner = NetProtocol.ReadInt(fullEnvelopeJson, "winner", -1);
            if (phase == "Finished")
                _status = winner == -2 ? $"[방 {roomCode}] 동시 정답 무승부!" : $"[방 {roomCode}] P{winner + 1} 승리!";
            else if (phase == "Guessing")
                _status = $"[방 {roomCode} · P{mySeat + 1}] 턴 {turn} — 9칸 추측을 제출하세요 (상대 정답: {NetProtocol.ReadString(fullEnvelopeJson, "opponentSecret", "?????????")})";
            else
                _status = $"[방 {roomCode} · P{mySeat + 1}] 9칸 비밀 정답 등식을 등록하세요.";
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
            _engine = new EquationTrafficLightEngine();
            _activeLocalPlayer = 0;
            _buffer = "";
            if (_mode == MatchMode.VsAI)
            {
                _engine.SetSecret(1, _engine.GenerateAISecret(_rng));
                _status = "AI 정답 수식 준비 완료! 내 9칸 정답 수식을 입력하거나 랜덤 생성하세요.";
            }
            else
            {
                _status = "P1 비밀 9칸 정답 등식을 설정하세요 (상대방 보지 않게 주의!).";
            }
            RebuildUI();
        }

        private void RebuildUI()
        {
            UIFactory.ClearChildren(_root);
            var vbox = UIFactory.CreateVBox(_root, "EqVBox", 10f, 16);
            UIFactory.Stretch(vbox);

            string roomSuffix = _mode == MatchMode.OnlineMultiplayer && !string.IsNullOrEmpty(_roomCode) ? $" | 방 [{_roomCode}]" : "";
            UIFactory.BuildTopBar(vbox, "수식 신호등 (9칸 등식)",
                $"턴 {_engine.CurrentTurn} | 우선순위: ^ → ×/÷ → +/-{roomSuffix}",
                () => _app.ReturnToLobby(this),
                () => _app.ShowTutorial(GameId.EquationTrafficLight));

            UIFactory.CreateLeafBanner(vbox, "StatusBanner", _status, 25, UIFactory.Gold, height: 64f);

            // Current 9-tile carved obsidian alchemy rune preview
            var previewRow = UIFactory.CreateHBox(vbox, "PreviewRow", 6f, 100f);
            var neutralRune = ArtLibrary.EquationRuneNeutral;
            for (int i = 0; i < EquationTrafficLightEngine.EquationLength; i++)
            {
                string ch = i < _buffer.Length ? _buffer[i].ToString() : "";
                bool filled = i < _buffer.Length;
                var tile = neutralRune != null
                    ? UIFactory.CreateImage(previewRow, $"Slot_{i}", neutralRune,
                        filled ? new Color32(255, 240, 200, 255) : Color.white, stretch: false, raycast: false)
                    : UIFactory.CreatePanel(previewRow, $"Slot_{i}", filled ? new Color32(44, 58, 86, 255) : UIFactory.PanelLight, stretch: false, raycast: false);
                var t = UIFactory.CreateText(tile, ch, 46, filled ? UIFactory.Gold : UIFactory.TextMain,
                    TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 24);
                UIFactory.AddTextOutline(t);
                UIFactory.Stretch(t.rectTransform, 4, 4);
            }

            // Scrollable History / Ancient Scroll Setup Guide container
            var histPanel = UIFactory.CreateOrnamentalPanel(vbox, "HistPanel", Color.white, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(histPanel, preferred: 540f, min: 320f, flexible: 1f);
            var (_, hv) = UIFactory.CreateScrollView(histPanel, "HistScroll", 12f, 20);

            if (_engine.Phase == EquationPhase.SetupSecrets)
            {
                UIFactory.CreateScrollCard(hv, "SetupRulesScroll",
                    "■ 정답 등식 작성 규칙\n• 정확히 9칸, 참인 등식 ('=' 1개 이상 필수)\n• 기호 연속 불가 / 0으로 시작하는 다자리 수(05) 불가\n• 예시: 2^5-16=16  |  12*4-8=40  |  3^3-12=15",
                    fontSize: 25, preferredHeight: 248f, minHeight: 210f, flexible: 0f,
                    align: TextAnchor.MiddleLeft, style: FontStyle.Bold);

                UIFactory.CreateButton(hv, "유효 9칸 정답 수식 랜덤 자동 입력", UIFactory.Purple, UIFactory.TextMain, () =>
                {
                    _buffer = _engine.GenerateAISecret(_rng);
                    RebuildUI();
                }, 27, 82f);
            }
            else
            {
                var myHist = _engine.History[_activeLocalPlayer];
                var title = UIFactory.CreateText(hv, $"P{_activeLocalPlayer + 1} 추측 기록 ({myHist.Count}회 · 초록=위치일치 / 노랑=포함 / 빨강=없음)",
                    24, UIFactory.Gold, TextAnchor.MiddleLeft, FontStyle.Bold, bestFit: true, minBestFit: 18);
                UIFactory.AddTextShadow(title);
                UIFactory.SetLayoutHeight(title, 40f);

                foreach (var rec in myHist.AsEnumerable().Reverse())
                {
                    var row = UIFactory.CreateHBox(hv, $"Rec_{rec.TurnNumber}", 6f, 78f);
                    for (int i = 0; i < EquationTrafficLightEngine.EquationLength; i++)
                    {
                        var fb = rec.Feedback[i];
                        var sp = ArtLibrary.GetEquationRune(fb);
                        Color fallbackBg = fb == TrafficLightColor.Green ? new Color32(28, 132, 74, 255)
                            : (fb == TrafficLightColor.Yellow ? new Color32(174, 126, 22, 255)
                            : new Color32(132, 36, 46, 255));
                        var cell = sp != null
                            ? UIFactory.CreateImage(row, $"C_{i}", sp, Color.white, stretch: false, raycast: false)
                            : UIFactory.CreatePanel(row, $"C_{i}", fallbackBg, stretch: false, raycast: false);
                        var ct = UIFactory.CreateText(cell, rec.Guess[i].ToString(), 38, UIFactory.TextMain,
                            TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 22);
                        UIFactory.AddTextOutline(ct, new Color32(8, 10, 14, 245), 2.0f);
                        UIFactory.Stretch(ct.rectTransform, 4, 4);
                    }
                }
            }

            if (_engine.Phase == EquationPhase.Finished)
            {
                string resMsg = _engine.WinnerId == -2
                    ? "동시 정답 무승부! 재경기를 진행하세요!"
                    : $"P{_engine.WinnerId + 1} 최종 승리! (P1={_engine.RevealSecret(0)} / P2={_engine.RevealSecret(1)})";
                UIFactory.CreateButton(vbox, resMsg + "\n[터치하여 새 게임]", UIFactory.Emerald, UIFactory.TextDark, StartMatch, 26, 114f);
                return;
            }

            // Custom 18-key Equation Keypad with big sculpted RPG buttons
            string[][] keypadRows =
            {
                new[] { "1", "2", "3", "4", "5", "+" },
                new[] { "6", "7", "8", "9", "0", "-" },
                new[] { "*", "/", "=", "^", "⌫", "초기화" }
            };
            foreach (var krow in keypadRows)
            {
                var hr = UIFactory.CreateHBox(vbox, "KeyRow", 8f, 84f);
                foreach (var key in krow)
                {
                    string k = key;
                    Color kbg = (k == "⌫" || k == "초기화") ? UIFactory.Crimson : (char.IsDigit(k[0]) ? UIFactory.PanelLight : UIFactory.Blue);
                    UIFactory.CreateButton(hr, k, kbg, UIFactory.TextMain, () => OnKeyTap(k), k == "초기화" ? 24 : 32, 84f);
                }
            }

            string submitLbl = _engine.Phase == EquationPhase.SetupSecrets ? "비밀 정답 수식 확정" : "9칸 추측 제출 (문법 자유!)";
            UIFactory.CreateButton(vbox, submitLbl, UIFactory.Gold, UIFactory.TextDark, OnSubmit, 28, 88f);
        }

        private void OnKeyTap(string key)
        {
            if (key == "초기화") _buffer = "";
            else if (key == "⌫") { if (_buffer.Length > 0) _buffer = _buffer.Substring(0, _buffer.Length - 1); }
            else if (_buffer.Length < EquationTrafficLightEngine.EquationLength) _buffer += key;
            RebuildUI();
        }

        private void OnSubmit()
        {
            if (_mode == MatchMode.OnlineMultiplayer && _app.NetClient.IsConnected)
            {
                if (_engine.Phase == EquationPhase.SetupSecrets)
                {
                    var check = EquationTrafficLightEngine.ValidateSecretEquation(_buffer);
                    if (!check.Ok) { _status = "오류: " + check.Message; RebuildUI(); return; }
                    _app.NetClient.SendJson(NetProtocol.EquationSetSecret(_buffer));
                    _engine.SetSecret(_activeLocalPlayer, _buffer);
                }
                else
                {
                    var check = EquationTrafficLightEngine.ValidateGuess(_buffer);
                    if (!check.Ok) { _status = "오류: " + check.Message; RebuildUI(); return; }
                    _app.NetClient.SendJson(NetProtocol.EquationGuess(_buffer));
                }
                _buffer = "";
                _status = "서버에 전송 완료 — 상대방 입력 대기 중...";
                RebuildUI();
                return;
            }

            if (_engine.Phase == EquationPhase.SetupSecrets)
            {
                var res = _engine.SetSecret(_activeLocalPlayer, _buffer);
                if (!res.Ok) { _status = "오류: " + res.Message; RebuildUI(); return; }
                _buffer = "";
                if (_engine.Phase == EquationPhase.SetupSecrets)
                {
                    _activeLocalPlayer = 1;
                    _status = "P1 등록 완료! 이제 P2의 비밀 9칸 등식을 입력하세요.";
                }
                else
                {
                    _activeLocalPlayer = 0;
                    _status = "전원 등록 완료! 1턴 추측을 입력하세요 (팁: '123456789' 전체 스캔!).";
                }
            }
            else if (_engine.Phase == EquationPhase.Guessing)
            {
                var res = _engine.SubmitGuess(_activeLocalPlayer, _buffer, out var rec);
                if (!res.Ok) { _status = "오류: " + res.Message; RebuildUI(); return; }
                _buffer = "";

                if (_mode == MatchMode.VsAI && _engine.Phase == EquationPhase.Guessing)
                {
                    string aiGuess = _engine.ChooseAIGuess(1, _rng);
                    _engine.SubmitGuess(1, aiGuess, out _);
                    _status = _engine.Phase == EquationPhase.Finished
                        ? "경기 종료!"
                        : $"AI 추측 완료 ({aiGuess}). 다음 턴 추측을 입력하세요!";
                }
                else if (_mode == MatchMode.LocalPassAndPlay && _engine.Phase == EquationPhase.Guessing)
                {
                    _activeLocalPlayer = 1 - _activeLocalPlayer;
                    _status = $"P{_activeLocalPlayer + 1} 차례입니다!";
                }
            }
            RebuildUI();
        }
    }
}
