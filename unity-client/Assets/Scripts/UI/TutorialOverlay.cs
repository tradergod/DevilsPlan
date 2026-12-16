using System;
using MindArena.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MindArena.UI
{
    /// <summary>
    /// 30-Second Interactive 3-Step Tutorial Modal for each of the 5 MVP games.
    /// Automatically shown on first launch (persisted via PlayerPrefs) and reopenable via TopBar '?' button.
    /// </summary>
    public sealed class TutorialOverlay : MonoBehaviour
    {
        private struct TutStep
        {
            public string Badge;
            public string Title;
            public string Body;
            public string Tip;
        }

        private GameId _gameId;
        private TutStep[] _steps;
        private int _index;
        private RectTransform _modalRoot;
        private Action _onClose;

        public static void ShowIfFirstTime(Transform canvasRoot, GameId gameId)
        {
            string prefKey = "mindarena_tut_seen_" + gameId;
            if (PlayerPrefs.GetInt(prefKey, 0) == 1) return;
            Show(canvasRoot, gameId, () => PlayerPrefs.SetInt(prefKey, 1));
        }

        public static void Show(Transform canvasRoot, GameId gameId, Action onClose = null)
        {
            var go = new GameObject("TutorialOverlay", typeof(RectTransform));
            go.transform.SetParent(canvasRoot, false);
            var rt = go.GetComponent<RectTransform>();
            UIFactory.Stretch(rt);
            var tut = go.AddComponent<TutorialOverlay>();
            tut.Init(gameId, onClose);
        }

        private void Init(GameId gameId, Action onClose)
        {
            _gameId = gameId;
            _onClose = onClose;
            _steps = BuildSteps(gameId);
            _index = 0;

            // Dimmed backdrop
            UIFactory.CreatePanel(transform, "Backdrop", new Color32(8, 10, 16, 220), true);
            _modalRoot = UIFactory.CreatePanel(transform, "ModalCard", UIFactory.Panel, false);
            _modalRoot.anchorMin = new Vector2(0.06f, 0.22f);
            _modalRoot.anchorMax = new Vector2(0.94f, 0.78f);
            _modalRoot.offsetMin = Vector2.zero;
            _modalRoot.offsetMax = Vector2.zero;
            RenderStep();
        }

        private void RenderStep()
        {
            UIFactory.ClearChildren(_modalRoot);
            var v = UIFactory.CreateVBox(_modalRoot, "TutVBox", 18f, 32);
            UIFactory.Stretch(v);

            var s = _steps[_index];
            var badge = UIFactory.CreateText(v, $"30초 튜토리얼 ({_index + 1}/{_steps.Length})  ·  {s.Badge}",
                22, UIFactory.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            badge.gameObject.AddComponent<LayoutElement>().minHeight = 36f;

            var title = UIFactory.CreateText(v, s.Title, 34, UIFactory.TextMain, TextAnchor.MiddleLeft, FontStyle.Bold);
            title.gameObject.AddComponent<LayoutElement>().minHeight = 56f;

            var bodyBox = UIFactory.CreatePanel(v, "BodyBox", UIFactory.PanelLight, false);
            bodyBox.gameObject.AddComponent<LayoutElement>().minHeight = 320f;
            var bt = UIFactory.CreateText(bodyBox, s.Body, 25, UIFactory.TextMain, TextAnchor.UpperLeft);
            UIFactory.Stretch(bt.rectTransform, 22, 22);

            var tipBox = UIFactory.CreatePanel(v, "TipBox", new Color32(42, 34, 18, 255), false);
            tipBox.gameObject.AddComponent<LayoutElement>().minHeight = 120f;
            var tt = UIFactory.CreateText(tipBox, "★ 필승 팁: " + s.Tip, 22, UIFactory.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIFactory.Stretch(tt.rectTransform, 20, 12);

            var btnRow = UIFactory.CreateHBox(v, "NavRow", 14f, 82f);
            if (_index > 0)
            {
                UIFactory.CreateButton(btnRow, "← 이전", UIFactory.PanelLight, UIFactory.TextMain, () =>
                {
                    _index--; RenderStep();
                }, 24, 82f);
            }
            else
            {
                UIFactory.CreateButton(btnRow, "건너뛰기", UIFactory.PanelLight, UIFactory.TextMuted, CloseModal, 24, 82f);
            }

            bool isLast = _index == _steps.Length - 1;
            UIFactory.CreateButton(btnRow, isLast ? "규칙 이해 완료 · 바로 시작!" : "다음 단계 →",
                isLast ? UIFactory.Emerald : UIFactory.Gold, UIFactory.TextDark, () =>
                {
                    if (isLast) CloseModal();
                    else { _index++; RenderStep(); }
                }, 26, 82f);
        }

        private void CloseModal()
        {
            _onClose?.Invoke();
            Destroy(gameObject);
        }

        private static TutStep[] BuildSteps(GameId gameId)
        {
            switch (gameId)
            {
                case GameId.WallGo2:
                    return new[]
                    {
                        new TutStep { Badge = "벽바둑 2 · 목표", Title = "내 말이 속한 독립 영토(집)를 가장 넓게!", Body = "7×7 보드에서 매 턴 [말 이동] 후 [인접 벽 설치]를 번갈아 진행합니다.\n모든 플레이어의 말이 벽으로 완전히 분리되면 종료되며, 내 말이 포함된 방의 총 칸 수로 승부를 가립니다.", Tip = "동점 시 가장 넓은 단일 방의 크기로 승리합니다!" },
                        new TutStep { Badge = "벽바둑 2 · 비대칭 말", Title = "사각(직진) vs 원형(꺾기) · 제자리 불가!", Body = "• ■ 사각 말: 상하좌우 한 방향으로 1~2칸 직진 (꺾기 불가)\n• ● 원형 말: 1칸 이동 또는 1칸 후 90° 꺾어 1칸 이동 (직선 2칸 불가)\n• 제자리(0칸) 이동은 절대 금지됩니다!", Tip = "3인전에서는 1인당 '벽 부수기' 1회를 아껴 막판에 상대 대영토를 돌파하세요." },
                        new TutStep { Badge = "벽바둑 2 · 조작법", Title = "터치 3번으로 한 턴 완료!", Body = "1) 내 말을 터치 → 초록색 이동 가능 칸 확인\n2) 초록 칸을 터치해 이동 완료\n3) 하단 [위/오른쪽/아래/왼쪽 벽] 버튼을 눌러 벽을 세우면 턴 종료!", Tip = "상대 사각 말 앞에 ㄱ자 벽을 세우면 코너에 완전히 가둘 수 있습니다." }
                    };
                case GameId.EquationTrafficLight:
                    return new[]
                    {
                        new TutStep { Badge = "수식 신호등 · 목표", Title = "상대의 9칸 비밀 등식을 먼저 맞혀라!", Body = "서로 9칸짜리 참인 등식을 비밀로 작성한 뒤, 턴마다 추측을 제출해 초록/노랑/빨강 피드백을 받습니다.\n9칸 전체가 초록색이 되는 쪽이 즉시 승리합니다!", Tip = "같은 턴에 양측이 동시에 맞히면 무승부 재경기가 됩니다." },
                        new TutStep { Badge = "수식 신호등 · 핵심 규칙", Title = "정답은 엄격, 추측은 문법 자유!", Body = "• 정답 등식: 0~9, +-*/=^ 사용, 연산 우선순위(^ → ×/÷ → +/-), 기호 연속 및 0선행(05) 금지.\n• ★ 추측 입력: 수학적으로 틀려도, 기호가 연속되어도 9칸만 채우면 제출 가능!", Tip = "1턴에 '123456789', 2턴에 '0+-*/=^12'를 넣으면 2턴 만에 정답 문자 구성을 100% 해독합니다!" },
                        new TutStep { Badge = "수식 신호등 · 신호등 판정", Title = "초록 · 노랑 · 빨강 정확히 읽기", Body = "• 초록: 문자와 위치 모두 정확!\n• 노랑: 정답에 포함되지만 위치가 틀림\n• 빨강: 정답에 없거나 정답 보유 개수를 초과함", Tip = "방어 시 같은 숫자/기호 중복(예: 2^5-16=16)을 쓰면 상대 추리를 크게 늦출 수 있습니다." }
                    };
                case GameId.PointGomoku:
                    return new[]
                    {
                        new TutStep { Badge = "포인트 오목 · 목표", Title = "비밀 배팅으로 돌을 따내 정확히 5목 완성!", Body = "15×15 오목판에서 매 라운드 3개 교차점을 두고 포인트를 비밀 배팅해 돌을 놓습니다.\n가로·세로·대각선으로 정확히 5목을 완성하면 승리! (6목 이상 장목은 승리 불인정)", Tip = "매 라운드 기본 10pt + 이전 남은 포인트의 절반(버림)이 이월됩니다!" },
                        new TutStep { Badge = "포인트 오목 · 핵심 함정", Title = "동점 시 '비선택자'가 돌을 차지한다!", Body = "1) 선공이 가로·세로·대각선 연속 빈 3점을 지정합니다.\n2) 양측이 세 점에 각 최소 1pt 이상 비밀 배팅합니다.\n3) 더 높은 포인트를 건 쪽이 착수하되, 동점이면 3점을 고르지 않은 상대(비선택자)가 착수합니다!", Tip = "선공일 때는 급소 1곳보다 '2개 급소가 동시에 걸린 3점'을 고르는 것이 핵심입니다." },
                        new TutStep { Badge = "포인트 오목 · 조작법", Title = "3점 탭 → 확정 → 포인트 배분!", Body = "내 선공 차례에는 빈 칸 3곳을 차례로 터치한 뒤 [연속 3점 확정]을 누르세요.\n배팅 단계에서는 P1/P2/P3 슬롯의 -/+ 버튼으로 포인트를 나누어 제출합니다.", Tip = "한 라운드를 아껴 이월 우위(13pt vs 10pt)를 만든 뒤 결정적 4목 턴에 몰아치세요!" }
                    };
                case GameId.Gradation:
                    return new[]
                    {
                        new TutStep { Badge = "그라데이션 · 목표", Title = "대칭 명도 7통으로 펼치는 7라운드 심리전!", Body = "7개 통(1~7번)에 숫자 큐브(0~9, 각 최대 2개)를 오름차순(1≤2≤…≤7) · 총합 30 이하로 비밀 배치합니다.\n7라운드 동안 1통씩 개봉해 큰 숫자가 +1점! 다득점자가 승리합니다.", Tip = "직전 라운드 승자가 다음 라운드 선공을 잡습니다." },
                        new TutStep { Badge = "그라데이션 · 대칭 색상의 비밀", Title = "검정 통은 1번(최약)일까, 7번(최강)일까?", Body = "• 1번 = 7번: 검정 (양 극단 동일 색상!)\n• 2번 = 6번: 진회색  |  3번 = 5번: 연회색\n• 4번: 유일한 흰색 통!\n후공은 선공이 낸 통의 '겉 색상'만 보고 대응 통을 골라야 합니다!", Tip = "선공일 때 1번 검정 통(0)을 미끼로 던져 상대의 최강패(7번)를 소모시키세요!" },
                        new TutStep { Badge = "그라데이션 · 역산 공략", Title = "합계 30 제한을 이용해 상대 남은 패 역산!", Body = "4번 흰 통이 '5'로 공개되었다면 1~3번은 모두 5 이하, 5~7번은 모두 5 이상입니다.\n공개된 숫자들을 30에서 빼가며 후반부 상대 남은 패를 100% 읽어내세요!", Tip = "추천 세팅 버튼으로 밸런스형 [0,1,5,5,6,6,7] (합 30)을 바로 체험할 수 있습니다." }
                    };
                default:
                    return new[]
                    {
                        new TutStep { Badge = "저격 홀덤 · 목표", Title = "75칩을 먼저 모아 탈출하라!", Body = "1~10 숫자 각 4장(총 40장, 무늬/플러시 없음) 덱으로 진행하는 홀덤입니다.\n초기 60칩에서 75칩 이상이 되는 즉시 75칩을 반납하고 안전하게 생존 이탈합니다!", Tip = "1명이 75칩을 들고 빠질 때마다 테이블 전체 칩 파이가 급격히 줄어듭니다." },
                        new TutStep { Badge = "저격 홀덤 · 핵심 반전", Title = "쇼다운 직전 '족보 저격'으로 1등 패를 죽여라!", Body = "공유 카드 4장이 모두 열린 2차 베팅 직후, 생존자들이 순서대로 족보 1개를 지목해 '저격'합니다.\n저격당한 족보와 정확히 일치하는 패는 포카드라도 즉시 '죽은 패(최하위)'가 됩니다!", Tip = "★ 예외 규칙: 풀하우스는 반드시 '트리플 숫자' 기준으로 선언합니다 (7-7-7-3-3 → 7 풀하우스)!" },
                        new TutStep { Badge = "저격 홀덤 · 심리전", Title = "너무 강하게 베팅하면 100% 저격당한다!", Body = "최강 족보(넛츠)를 들고 크게 레이즈하면 상대가 정확히 저격해 무효화합니다.\n일부러 약하게 베팅해 속이거나, 2등 족보로 들어가 1등 족보를 내가 직접 저격해 팟을 차지하세요!", Tip = "베팅 상한은 핸드 참여자 중 '가장 칩이 적은 사람'의 보유 칩을 넘을 수 없습니다." }
                    };
            }
        }
    }
}
