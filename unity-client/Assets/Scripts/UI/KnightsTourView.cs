using System.Collections.Generic;
using MindArena.Core;
using MindArena.Core.KnightsTour;
using MindArena.Core.UI;
using UnityEngine;
using UnityEngine.UI;

namespace MindArena.UI
{
    /// <summary>
    /// Responsive 1-Player Hidden Stage: The Knight's Tour (기사의 여행 — Difficulty 2/5).
    /// Progressive 6x6 -> 7x7 -> 8x8 Diablo/WoW Obsidian & Antique-Gold Chessboard,
    /// sculpted Horned Devil Chess Knight piece, 7x7 odd-board parity visual guide,
    /// Undo, Reset, and Warnsdorff's Rule optimal strategy hint!
    /// </summary>
    public sealed class KnightsTourView : MonoBehaviour
    {
        private MindArenaApp _app;
        private RectTransform _root;
        private KnightsTourEngine _engine;

        private int _boardSize = 6;
        private GridPos? _hintSquare;
        private float _elapsedSeconds;
        private string _status = "1단계 (6×6): 체스판의 원하는 칸을 터치해 기사의 여행을 시작하세요!";

        // Pooled UI refs
        private Text _topSubtitle;
        private Button _btn6;
        private Button _btn7;
        private Button _btn8;
        private Text _statusText;
        private RectTransform _boardSquare;
        private Image[,] _cellImages;
        private Image[,] _knightImages;
        private Text[,] _cellLabels;
        private RectTransform _footerRoot;

        public void Initialize(MindArenaApp app, RectTransform root, MatchMode mode)
        {
            _app = app;
            _root = root;
            BuildStaticShell();
            StartStage(6);
        }

        private void BuildStaticShell()
        {
            UIFactory.ClearChildren(_root);
            var vbox = UIFactory.CreateVBox(_root, "KnightsTourVBox", 10f, 16);
            UIFactory.Stretch(vbox);

            var top = UIFactory.BuildTopBarWithRefs(vbox, "기사의 여행 (Knight's Tour)", "",
                () => _app.ReturnToLobby(this),
                () => _app.ShowTutorial(GameId.KnightsTour));
            _topSubtitle = top.Subtitle;

            var stageRow = UIFactory.CreateHBox(vbox, "StageRow", 10f, 64f);
            _btn6 = UIFactory.CreateButton(stageRow, "1단계 6×6", UIFactory.Gold, UIFactory.TextDark, () => StartStage(6), 25, 64f);
            _btn7 = UIFactory.CreateButton(stageRow, "2단계 7×7", UIFactory.PanelLight, UIFactory.TextMain, () => StartStage(7), 25, 64f);
            _btn8 = UIFactory.CreateButton(stageRow, "3단계 8×8", UIFactory.PanelLight, UIFactory.TextMain, () => StartStage(8), 25, 64f);

            var (_, statusLbl) = UIFactory.CreateLeafBanner(vbox, "StatusBanner", "", 24, UIFactory.Gold, height: 64f);
            _statusText = statusLbl;

            // Responsive 1:1 Square Board Container
            var (_, sq) = UIFactory.CreateSquareBoardContainer(vbox, "ChessBoardHolder", UIFactory.Panel, UIFactory.BgDark, minHeight: 540f, pad: 16f);
            _boardSquare = sq;

            _footerRoot = UIFactory.CreateOrnamentalPanel(vbox, "FooterRoot", Color.white, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(_footerRoot, 122f);
        }

        private void StartStage(int size)
        {
            _boardSize = size;
            _engine = new KnightsTourEngine(size);
            _hintSquare = null;
            _elapsedSeconds = 0f;
            _status = size == 7
                ? "2단계 (7×7 홀수 판): 반드시 황금빛 모서리 색 칸에서 출발해야 완주 가능합니다!"
                : $"{(size == 6 ? "1단계 (6×6)" : "3단계 (8×8)")}: 출발할 칸을 터치해 모든 {size * size}칸을 한 번씩 밟으세요!";

            BuildBoardGrid(size);
            RefreshUI();
        }

        private void BuildBoardGrid(int n)
        {
            UIFactory.ClearChildren(_boardSquare);
            _cellImages = new Image[n, n];
            _knightImages = new Image[n, n];
            _cellLabels = new Text[n, n];

            var tileSprite = ArtLibrary.WallGoTileObsidian;

            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    var pos = new GridPos(r, c);
                    var cellGo = new GameObject($"KT_{r}_{c}", typeof(RectTransform), typeof(Image), typeof(Button));
                    cellGo.transform.SetParent(_boardSquare, false);

                    var a = ResponsiveLayoutMath.ComputeGridCellAnchors(r, c, n, insetFraction: 0.028f);
                    UIFactory.SetNormalizedAnchors(cellGo.GetComponent<RectTransform>(), a.MinX, a.MinY, a.MaxX, a.MaxY);

                    var img = cellGo.GetComponent<Image>();
                    if (tileSprite != null) img.sprite = tileSprite;
                    img.raycastTarget = true;

                    var btn = cellGo.GetComponent<Button>();
                    btn.targetGraphic = img;
                    btn.onClick.AddListener(() => OnCellTap(pos));

                    var knightRt = UIFactory.CreateImage(cellGo.transform, "DevilKnight", null, new Color(1, 1, 1, 0),
                        stretch: true, raycast: false, sliced: false, preserveAspect: true);
                    UIFactory.Stretch(knightRt, 3, 3);

                    var lbl = UIFactory.CreateText(cellGo.transform, "", 28, UIFactory.TextMain,
                        TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 16);
                    UIFactory.AddTextOutline(lbl);
                    UIFactory.Stretch(lbl.rectTransform, 4, 4);

                    _cellImages[r, c] = img;
                    _knightImages[r, c] = knightRt.GetComponent<Image>();
                    _cellLabels[r, c] = lbl;
                }
            }
        }

        private void Update()
        {
            if (_engine != null && _engine.State == KnightsTourState.Playing)
            {
                _elapsedSeconds += Time.unscaledDeltaTime;
                UpdateTopSubtitle();
            }
        }

        private void UpdateTopSubtitle()
        {
            int mins = Mathf.FloorToInt(_elapsedSeconds / 60f);
            int secs = Mathf.FloorToInt(_elapsedSeconds % 60f);
            _topSubtitle.text = $"{_boardSize}×{_boardSize} | 방문: {_engine.VisitedCount}/{_engine.TotalCells}칸 | 시간 {mins:00}:{secs:00} | 힌트 {_engine.HintsUsed}회";
        }

        private void RefreshUI()
        {
            if (_engine == null || _cellImages == null) return;
            UpdateTopSubtitle();
            _statusText.text = _status;

            UIFactory.ApplyButtonTheme(_btn6.GetComponent<Image>(), _btn6.GetComponentInChildren<Text>(),
                _boardSize == 6 ? UIFactory.Gold : UIFactory.PanelLight, _boardSize == 6 ? UIFactory.TextDark : UIFactory.TextMain);
            UIFactory.ApplyButtonTheme(_btn7.GetComponent<Image>(), _btn7.GetComponentInChildren<Text>(),
                _boardSize == 7 ? UIFactory.Gold : UIFactory.PanelLight, _boardSize == 7 ? UIFactory.TextDark : UIFactory.TextMain);
            UIFactory.ApplyButtonTheme(_btn8.GetComponent<Image>(), _btn8.GetComponentInChildren<Text>(),
                _boardSize == 8 ? UIFactory.Gold : UIFactory.PanelLight, _boardSize == 8 ? UIFactory.TextDark : UIFactory.TextMain);

            var legal = new HashSet<GridPos>(_engine.GetLegalMoves());
            var knightSprite = ArtLibrary.DevilKnightPiece;
            int n = _engine.BoardSize;

            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    var pos = new GridPos(r, c);
                    int order = _engine.VisitOrder[r, c];
                    bool isCurrent = _engine.VisitedCount > 0 && _engine.CurrentPos == pos;
                    bool isLegal = legal.Contains(pos);
                    bool isHint = _hintSquare.HasValue && _hintSquare.Value == pos;
                    bool isLightSq = (r + c) % 2 == 0;

                    var img = _cellImages[r, c];
                    var kImg = _knightImages[r, c];
                    var lbl = _cellLabels[r, c];

                    if (isCurrent)
                    {
                        img.color = new Color32(255, 224, 128, 255);
                        if (knightSprite != null)
                        {
                            kImg.sprite = knightSprite;
                            kImg.color = Color.white;
                            lbl.alignment = TextAnchor.LowerRight;
                            lbl.fontSize = 20;
                            lbl.text = order.ToString();
                            lbl.color = UIFactory.Gold;
                        }
                        else
                        {
                            kImg.sprite = null;
                            kImg.color = new Color(1, 1, 1, 0);
                            lbl.alignment = TextAnchor.MiddleCenter;
                            lbl.fontSize = 28;
                            lbl.text = $"♞\n{order}";
                            lbl.color = UIFactory.Gold;
                        }
                    }
                    else if (order > 0)
                    {
                        kImg.sprite = null;
                        kImg.color = new Color(1, 1, 1, 0);
                        img.color = new Color32(118, 152, 222, 255); // Visited arcane-blue path stone
                        lbl.alignment = TextAnchor.MiddleCenter;
                        lbl.fontSize = 26;
                        lbl.text = order.ToString();
                        lbl.color = UIFactory.TextMain;
                    }
                    else if (isHint)
                    {
                        kImg.sprite = null;
                        kImg.color = new Color(1, 1, 1, 0);
                        img.color = new Color32(255, 214, 92, 255);
                        lbl.alignment = TextAnchor.MiddleCenter;
                        lbl.fontSize = 24;
                        lbl.text = "★추천";
                        lbl.color = UIFactory.Gold;
                    }
                    else if (isLegal)
                    {
                        kImg.sprite = null;
                        kImg.color = new Color(1, 1, 1, 0);
                        img.color = new Color32(120, 250, 168, 255);
                        lbl.alignment = TextAnchor.MiddleCenter;
                        lbl.fontSize = 22;
                        lbl.text = "●";
                        lbl.color = UIFactory.Gold;
                    }
                    else
                    {
                        kImg.sprite = null;
                        kImg.color = new Color(1, 1, 1, 0);
                        if (_engine.State == KnightsTourState.PickStart && _boardSize == 7 && isLightSq)
                            img.color = new Color32(246, 214, 156, 255); // Highlight valid 7x7 start parity
                        else
                            img.color = isLightSq ? new Color32(226, 206, 174, 255) : new Color32(142, 150, 174, 255);
                        lbl.text = "";
                    }
                }
            }

            // Footer action buttons
            UIFactory.ClearChildren(_footerRoot);
            var fv = UIFactory.CreateVBox(_footerRoot, "FooterV", 8f, 18);
            UIFactory.Stretch(fv);
            var row = UIFactory.CreateHBox(fv, "ActionRow", 10f, 84f);

            if (_engine.State == KnightsTourState.Solved && _boardSize < 8)
            {
                int nextSize = _boardSize + 1;
                UIFactory.CreateButton(row, $"★ 완주 성공! 다음 {nextSize}×{nextSize} 도전 →",
                    UIFactory.Emerald, UIFactory.TextDark, () => StartStage(nextSize), 28, 84f);
            }
            else
            {
                var undoBtn = UIFactory.CreateButton(row, "← 한 수 무르기", UIFactory.PanelLight, UIFactory.TextMain, OnUndo, 25, 84f);
                undoBtn.interactable = _engine.VisitedCount > 0;

                UIFactory.CreateButton(row, "★ 전략 힌트", UIFactory.Gold, UIFactory.TextDark, OnHint, 25, 84f);
                UIFactory.CreateButton(row, "↻ 초기화", UIFactory.Crimson, UIFactory.TextMain, () => StartStage(_boardSize), 25, 84f);
            }
        }

        private void OnCellTap(GridPos pos)
        {
            _hintSquare = null;
            var res = _engine.TapSquare(pos);
            _status = res.Message;
            RefreshUI();
        }

        private void OnUndo()
        {
            _hintSquare = null;
            var res = _engine.Undo();
            _status = res.Message;
            RefreshUI();
        }

        private void OnHint()
        {
            var hint = _engine.GetWarnsdorffHint(recordHint: true);
            if (hint.HasValue)
            {
                _hintSquare = hint.Value;
                _status = $"워른스도르프 법칙 추천: ★ 표시된 ({hint.Value.Row + 1},{hint.Value.Col + 1}) 칸으로 이동하세요! (막다른 길 최소화)";
            }
            else
            {
                _status = "더 이상 이동할 칸이 없습니다. [← 한 수 무르기]로 되돌아보세요!";
            }
            RefreshUI();
        }
    }
}
