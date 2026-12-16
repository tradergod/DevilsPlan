# -*- coding: utf-8 -*-
"""
Devil's Plan Season 2: Death Room (17 Games/Stages) Visual Rulebook Diagram Generator
Generates crisp 1280x760 dark-luxury Korean rule diagrams for every Season 2 game.
"""
import math
import os
from PIL import Image, ImageDraw, ImageFont

OUT_DIR = r"h:\Workspace\DevilsPlan\docs\images"
os.makedirs(OUT_DIR, exist_ok=True)

FONT_REG = r"C:\Windows\Fonts\malgun.ttf"
FONT_BOLD = r"C:\Windows\Fonts\malgunbd.ttf"

def fnt(size, bold=False):
    return ImageFont.truetype(FONT_BOLD if bold else FONT_REG, size)

BG = (14, 17, 26)
PANEL = (23, 28, 42)
PANEL2 = (31, 38, 56)
BORDER = (58, 70, 98)
GOLD = (218, 178, 76)
GOLD_DIM = (150, 120, 48)
CRIMSON = (230, 68, 86)
BLUE = (74, 158, 255)
EMERALD = (46, 204, 113)
PURPLE = (165, 105, 255)
AMBER = (245, 166, 35)
CYAN = (56, 217, 224)
TEXT = (240, 244, 252)
MUTED = (162, 173, 196)
DARK_TEXT = (18, 22, 32)
W, H = 1280, 760

def new_canvas(match_tag, title_kr, title_en, meta_line):
    img = Image.new("RGB", (W, H), BG)
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, W, 98], fill=(19, 23, 36))
    d.line([0, 98, W, 98], fill=CRIMSON, width=2)
    d.rounded_rectangle([32, 22, 178, 52], radius=8, fill=CRIMSON)
    d.text((105, 37), "SEASON 2", fill=TEXT, font=fnt(15, True), anchor="mm")
    bcol = GOLD if "결승" in match_tag else (PURPLE if "히든" in match_tag else (CRIMSON if "감옥" in match_tag else BLUE))
    d.rounded_rectangle([190, 22, 376, 52], radius=8, fill=bcol)
    d.text((283, 37), match_tag, fill=DARK_TEXT if bcol == GOLD else TEXT, font=fnt(15, True), anchor="mm")
    d.text((396, 36), f"{title_kr}  ", fill=TEXT, font=fnt(27, True), anchor="lm")
    tw = d.textlength(f"{title_kr}  ", font=fnt(27, True))
    d.text((396 + tw, 40), title_en, fill=GOLD, font=fnt(17, False), anchor="lm")
    d.text((34, 76), meta_line, fill=MUTED, font=fnt(15, False), anchor="lm")
    d.line([32, H - 36, W - 32, H - 36], fill=BORDER, width=1)
    d.text((34, H - 18), "DEVIL'S PLAN VISUAL RULEBOOK  |  안드로이드 멀티플레이어 게임 기획·설계용 도식", fill=MUTED, font=fnt(13), anchor="lm")
    d.text((W - 34, H - 18), "SEASON 2: DEATH ROOM (2025)", fill=CRIMSON, font=fnt(13, True), anchor="rm")
    return img, d

def draw_panel(d, box, title=None, border=BORDER, fill=PANEL):
    d.rounded_rectangle(box, radius=14, fill=fill, outline=border, width=2)
    if title:
        x0, y0, x1, y1 = box
        d.rounded_rectangle([x0, y0, x1, y0 + 38], radius=14, fill=PANEL2)
        d.rectangle([x0, y0 + 24, x1, y0 + 38], fill=PANEL2)
        d.line([x0, y0 + 38, x1, y0 + 38], fill=border, width=1)
        d.text((x0 + 16, y0 + 19), title, fill=GOLD, font=fnt(16, True), anchor="lm")

def draw_wrapped(d, x, y, max_w, text, font, fill=TEXT, line_gap=6):
    lines = []
    for para in text.split("\n"):
        cur = ""
        for ch in para:
            if d.textlength(cur + ch, font=font) > max_w and cur:
                lines.append(cur)
                cur = ch
            else:
                cur += ch
        lines.append(cur)
    cy = y
    for ln in lines:
        d.text((x, cy), ln, fill=fill, font=font)
        cy += font.size + line_gap
    return cy

def draw_arrow(d, x1, y1, x2, y2, fill=GOLD, width=3, head=9):
    d.line([x1, y1, x2, y2], fill=fill, width=width)
    ang = math.atan2(y2 - y1, x2 - x1)
    p1 = (x2 - head * math.cos(ang - 0.45), y2 - head * math.sin(ang - 0.45))
    p2 = (x2 - head * math.cos(ang + 0.45), y2 - head * math.sin(ang + 0.45))
    d.polygon([(x2, y2), p1, p2], fill=fill)

# ==========================================================
# S2-H1: 기사의 여행 (The Knight's Tour)
# ==========================================================
def make_s2_h1():
    img, d = new_canvas("생활동 히든", "기사의 여행", "The Knight's Tour",
                        "인원: 1인 도전 (피스 1개 지불 · 실패 시 탈락 없음)  |  60분 내 6×6 → 7×7 → 8×8 연속 완주  |  보상: +10피스")
    draw_panel(d, [32, 118, 600, 706], "나이트(Knight) 'ㄱ'자 이동 & 7×7 홀수 판 패리티 원리")
    gx0, gy0, cs = 78, 178, 66
    path = [(0,0),(2,1),(4,0),(5,2),(6,0),(4,1),(2,0),(0,1)]
    for r in range(7):
        for c in range(7):
            x, y = gx0 + c * cs, gy0 + r * cs
            is_dark = (r + c) % 2 == 0
            fc = (44, 52, 74) if is_dark else (82, 92, 118)
            d.rectangle([x, y, x + cs - 2, y + cs - 2], fill=fc, outline=BORDER, width=1)
    # Draw knight moves
    for i in range(len(path) - 1):
        r1, c1 = path[i]
        r2, c2 = path[i + 1]
        draw_arrow(d, gx0 + c1 * cs + cs // 2, gy0 + r1 * cs + cs // 2,
                   gx0 + c2 * cs + cs // 2, gy0 + r2 * cs + cs // 2, fill=GOLD, width=3, head=8)
    for idx, (r, c) in enumerate(path):
        px, py = gx0 + c * cs + cs // 2, gy0 + r * cs + cs // 2
        d.ellipse([px - 18, py - 18, px + 18, py + 18], fill=EMERALD if idx == 0 else BLUE, outline=TEXT, width=2)
        d.text((px, py), f"{idx+1}", fill=DARK_TEXT if idx == 0 else TEXT, font=fnt(15, True), anchor="mm")
    d.text((316, 660), "7×7(49칸): 짙은 색 25칸 vs 밝은 색 24칸 → 반드시 모서리 색(25칸)에서 출발!", fill=AMBER, font=fnt(13, True), anchor="mm")

    draw_panel(d, [624, 118, 1248, 372], "선행 소품 퍼즐 '시계' 해금 & 3단계 스테이지")
    d.rounded_rectangle([646, 176, 1226, 250], radius=10, fill=PANEL2, outline=PURPLE, width=2)
    d.text((936, 198), "시계 뒷면 구멍 속 주사위 6면 = 'JULIET' → 5자리 돌림판에 'ROMEO' 입력!", fill=PURPLE, font=fnt(14, True), anchor="mm")
    d.text((936, 228), "해금 후 생활동에서 피스 1개 지불하고 비밀의 방 입장 (기름종이·필기구 허용)", fill=TEXT, font=fnt(13), anchor="mm")
    stages = [("1단계: 6×6", "36칸", BLUE), ("2단계: 7×7", "49칸 (패리티!)", AMBER), ("3단계: 8×8", "64칸 (최종)", GOLD)]
    sx = 656
    for i, (st, sub, col) in enumerate(stages):
        d.rounded_rectangle([sx, 270, sx + 170, 350], radius=10, fill=PANEL2, outline=col, width=2)
        d.text((sx + 85, 298), st, fill=col, font=fnt(16, True), anchor="mm")
        d.text((sx + 85, 326), sub, fill=TEXT, font=fnt(13), anchor="mm")
        if i < 2:
            draw_arrow(d, sx + 174, 310, sx + 194, 310, fill=GOLD, width=3, head=7)
        sx += 196

    draw_panel(d, [624, 392, 1248, 706], "필승 알고리즘: 워른스도르프 규칙 (Warnsdorff's Rule)")
    draw_wrapped(d, 646, 448, 580,
                 "• 규칙 목표: 체스 나이트('ㄱ'자 이동: 직선 2칸 + 수직 1칸)로 보드의\n"
                 "  모든 칸을 중복 없이 단 한 번씩만 밟아 해밀턴 경로를 완성!\n\n"
                 "• 핵심 해법 1 (워른스도르프 규칙):\n"
                 "  현재 칸에서 갈 수 있는 미방문 후보들 중, '앞으로 빠져나갈 출구 수(차수)가\n"
                 "  가장 적은 칸'을 우선 선택하면 막다른 길에 갇히지 않고 끝까지 완주!\n\n"
                 "• 핵심 해법 2 (외곽 프레임 우선 + 보상 활용):\n"
                 "  모서리·테두리부터 감아 돌며 중앙을 마지막에 채움.\n"
                 "  성공 시 피스 +10개(원하는 순간 즉시 수령 가능한 보관권) 획득!",
                 fnt(14), TEXT, 8)
    img.save(os.path.join(OUT_DIR, "s2_h1_knights_tour.png"))

# ==========================================================
# S2-H2: 열쇠 찾기 (우물)
# ==========================================================
def make_s2_h2():
    img, d = new_canvas("감옥동 히든", "열쇠 찾기 (우물)", "Find the Key",
                        "인원: 1인 도전 (하수구 진입)  |  제한 10분 · 찬물 급수(잠수 필수)  |  승 +10피스 / 실패 즉시 탈락!")
    draw_panel(d, [32, 118, 630, 706], "우물 밀실 단면 & 'Find the key' 첫 글자 암호 시퀀스")
    # Well illustration
    d.rounded_rectangle([76, 180, 586, 616], radius=16, fill=(20, 26, 40), outline=BORDER, width=3)
    # Water rising bottom half
    d.rectangle([78, 412, 584, 614], fill=(22, 62, 102))
    d.line([78, 412, 584, 412], fill=CYAN, width=3)
    d.text((331, 396), "▲ 수위 상승 (가슴~머리 높이 찬물 급수 — 하단 블록 잠수 입력 필수!)", fill=CYAN, font=fnt(12, True), anchor="mm")
    # Monitor hint
    d.rounded_rectangle([196, 196, 466, 256], radius=10, fill=(14, 18, 28), outline=GOLD, width=2)
    d.text((331, 216), "모니터 힌트 문구 (정답 암호문!)", fill=MUTED, font=fnt(11), anchor="mm")
    d.text((331, 239), "F I N D   T H E   K E Y", fill=GOLD, font=fnt(18, True), anchor="mm")
    # 10 button sequence
    seq = [("1. F", "Fox"), ("2. I", "Ice"), ("3. N", "Nose"), ("4. D", "Dog"), ("5. T", "Tree"),
           ("6. H", "Heart"), ("7. E", "Elephant"), ("8. K", "Knife"), ("9. E", "Elephant"), ("10. Y", "Yellow")]
    for i, (code, word) in enumerate(seq):
        r, c = divmod(i, 5)
        bx = 96 + c * 96
        by = 280 + r * 172
        underwater = (r == 1)
        d.rounded_rectangle([bx, by, bx + 86, by + 76], radius=8,
                            fill=(18, 46, 80) if underwater else PANEL2, outline=CYAN if underwater else GOLD, width=2)
        d.text((bx + 43, by + 24), code, fill=GOLD, font=fnt(15, True), anchor="mm")
        d.text((bx + 43, by + 52), word, fill=TEXT, font=fnt(12), anchor="mm")
    d.text((331, 654), "힌트 문구의 알파벳 10글자 순서대로 해당 첫 글자 그림 버튼을 벽면에서 누르기!", fill=EMERALD, font=fnt(13, True), anchor="mm")

    draw_panel(d, [654, 118, 1248, 706], "극한 리스크 규칙 & 생존 공략")
    draw_wrapped(d, 676, 180, 550,
                 "■ 입장 및 극단적 리스크\n"
                 "  • 감옥동 하수구 비밀 통로를 기어서 우물 밀실로 단독 입장.\n"
                 "  • 시작과 동시에 10분 카운트다운 + 상부에서 차가운 물 급수 개시.\n"
                 "  • 성공 보상: 열쇠 획득 & 금고 개방 시 급수 중단 + 피스 10개 즉시 지급!\n"
                 "  • 실패 페널티: 10분 초과 시 그 즉시 탈락 (생활동 히든과 정반대 리스크!).\n\n"
                 "■ 핵심 공략 포인트\n"
                 "  1. 발상의 전환(메타 암호 해석):\n"
                 "     모니터의 'Find the key'를 단순 안내문으로 넘기지 말고\n"
                 "     F-I-N-D-T-H-E-K-E-Y 10글자 약어 시퀀스임을 즉각 간파!\n"
                 "  2. 초반 2분 하단 벽면 스캔 최우선:\n"
                 "     물이 차오르면 아래쪽 그림 블록이 완전히 수몰되어 시야·체온 급감.\n"
                 "     물이 발목 높이일 때 하단 그림과 위치를 먼저 전부 외워야 잠수 성공!",
                 fnt(14), TEXT, 9)
    img.save(os.path.join(OUT_DIR, "s2_h2_find_the_key.png"))

# ==========================================================
# S2-01: 부패 경찰 (Crooked Cops)
# ==========================================================
def make_s2_01():
    img, d = new_canvas("1일차 메인 매치", "부패 경찰", "Crooked Cops",
                        "인원: 14명 (도둑 2 · 경찰 12 중 부패 경찰 2)  |  장르: 지하철 노선 숨겨진 이동 추적 + 배신자 추리  |  15라운드")
    draw_panel(d, [32, 118, 660, 706], "지하철 노선 추적 보드판 & 도둑·부패 경찰 무전 구조")
    nodes = {
        1:(120,220), 2:(270,210), 3:(430,220), 4:(570,250),
        5:(130,360), 6:(290,340), 7:(450,350), 8:(580,410),
        9:(150,510), 10:(320,490), 11:(490,530)
    }
    edges = [(1,2),(2,3),(3,4),(1,5),(2,6),(3,7),(4,8),(5,6),(6,7),(7,8),(5,9),(6,10),(7,10),(7,11),(8,11),(9,10),(10,11)]
    for u, v in edges:
        d.line([nodes[u], nodes[v]], fill=BORDER, width=4)
    # Thief hidden move 2->6->7
    draw_arrow(d, nodes[2][0], nodes[2][1], nodes[6][0], nodes[6][1], fill=CRIMSON, width=5, head=10)
    draw_arrow(d, nodes[6][0], nodes[6][1], nodes[7][0], nodes[7][1], fill=CRIMSON, width=5, head=10)
    for k, (nx, ny) in nodes.items():
        col = CRIMSON if k == 7 else (GOLD if k in (2, 6, 11) else BLUE)
        r = 26 if k in (6, 7) else 22
        d.ellipse([nx - r, ny - r, nx + r, ny + r], fill=PANEL2, outline=col, width=3)
        lbl = "도둑!" if k == 7 else ("흔적★" if k == 6 else f"역{k}")
        d.text((nx, ny), lbl, fill=col if k in (6, 7) else TEXT, font=fnt(12, True), anchor="mm")
    # Police tokens
    for k, plbl, pcol in [(3, "경찰A", BLUE), (10, "부패경찰X", PURPLE), (5, "경찰B", BLUE)]:
        nx, ny = nodes[k]
        d.rounded_rectangle([nx - 36, ny + 26, nx + 36, ny + 48], radius=6, fill=pcol)
        d.text((nx, ny + 37), plbl, fill=TEXT, font=fnt(11, True), anchor="mm")
    d.rounded_rectangle([54, 584, 638, 686], radius=10, fill=PANEL2, outline=CRIMSON, width=2)
    draw_wrapped(d, 70, 598, 554,
                 "• 도둑(2명): 매 라운드 최대 2칸 이동 (지나간 역의 숨겨진 피스 28개 중 획득)\n"
                 "  → 이동 완료 후 도둑의 현재 위치가 '부패 경찰 2명에게만' 무전 전달!\n"
                 "• 부패 경찰 사보타주: 도둑이 있는 역에 체포 시도 시 일부러 '실패' 처리 가능!",
                 fnt(13), TEXT, 6)

    draw_panel(d, [684, 118, 1248, 420], "3개 경찰 팀 구조 (12명 = 4명 × 3팀) & 진영 승리 조건")
    teams = [("경찰 1팀 (4명)", "부패 경찰 1명 잠복!", CRIMSON),
             ("경찰 2팀 (4명)", "부패 경찰 1명 잠복!", CRIMSON),
             ("경찰 3팀 (4명)", "순수 일반 경찰 4명! (깨끗한 팀)", EMERALD)]
    ty = 174
    for tn, td, col in teams:
        d.rounded_rectangle([706, ty, 1226, ty + 48], radius=8, fill=PANEL2, outline=col, width=2)
        d.text((724, ty + 24), tn, fill=col, font=fnt(15, True), anchor="lm")
        d.text((900, ty + 24), td, fill=TEXT, font=fnt(14), anchor="lm")
        ty += 56
    draw_wrapped(d, 706, 348, 520,
                 "• 일반 경찰 승리: 15라운드 내 도둑 2명 전원 체포\n"
                 "• 도둑+부패경찰 승리: 피스 12개 이상 탈취 OR 15라운드 생존",
                 fnt(14), GOLD, 6)

    draw_panel(d, [684, 440, 1248, 706], "경찰 2대 행동 (조사 vs 체포) & 필승 추리법")
    draw_wrapped(d, 706, 494, 520,
                 "1. 조사 (1칸 이동 후 지정): '게임 중 도둑이 이 역을 지난 적 있는가?'\n"
                 "   → 조사자 본인만 확인! 거짓 보고 가능 (부패 경찰 교란 핵심)\n"
                 "2. 체포: 현재 도둑이 있다고 확신하는 역 지목 → 성공 시 체포 & 피스 압수\n"
                 "3. 일반 경찰 핵심 전략:\n"
                 "   • 반드시 '부패 경찰 없는 깨끗한 4인 팀'이 1팀 존재함!\n"
                 "   • 같은 역을 다른 팀원이 교차 조사해 거짓말쟁이 색출 후,\n"
                 "     체포권은 검증된 일반 경찰에게만 맡겨 사보타주 차단!",
                 fnt(13), TEXT, 8)
    img.save(os.path.join(OUT_DIR, "s2_01_crooked_cops.png"))

# ==========================================================
# S2-02: 하나 빼기 (Remove One)
# ==========================================================
def make_s2_02():
    img, d = new_canvas("1일차 감옥 매치", "하나 빼기", "Remove One",
                        "인원: 7명  |  장르: 중복 제외 최소 숫자 선택 심리전  |  1~8 카드 · 18라운드 · 3/6/9/12/18R 생존 정산")
    draw_panel(d, [32, 118, 1248, 424], "라운드 진행 3단계 예시 (2장 공개 → 1장 최종 선택 → 단독 최솟값 승리!)")
    players = [
        ("플레이어 A", [1, 4], 4, "1 중복 회피 → 4 제출"),
        ("플레이어 B", [1, 2], 1, "1 제출 (D와 중복 무효!)"),
        ("플레이어 C", [2, 5], 2, "2 단독 최솟값! ★승리 (+2점)"),
        ("플레이어 D", [1, 6], 1, "1 제출 (B와 중복 무효!)"),
    ]
    px = 56
    for nm, hand, pick, res in players:
        win = (nm == "플레이어 C")
        d.rounded_rectangle([px, 174, px + 276, 396], radius=12, fill=(22, 48, 38) if win else PANEL2, outline=EMERALD if win else BORDER, width=3 if win else 2)
        d.text((px + 138, 198), nm, fill=EMERALD if win else GOLD, font=fnt(15, True), anchor="mm")
        for i, v in enumerate(hand):
            cx = px + 42 + i * 110
            chosen = (v == pick)
            d.rounded_rectangle([cx, 224, cx + 82, 314], radius=10, fill=GOLD if chosen else PANEL, outline=EMERALD if win and chosen else BLUE, width=3 if chosen else 1)
            d.text((cx + 41, 264), str(v), fill=DARK_TEXT if chosen else MUTED, font=fnt(30, True), anchor="mm")
            d.text((cx + 41, 300), "최종선택" if chosen else "1R 쿨타임", fill=DARK_TEXT if chosen else CRIMSON, font=fnt(10, True), anchor="mm")
        d.text((px + 138, 354), res, fill=EMERALD if win else TEXT, font=fnt(13, True), anchor="mm")
        px += 292

    draw_panel(d, [32, 444, 632, 706], "카드 소모 · 1라운드 쿨타임 · 6R/12R 전체 리셋")
    draw_wrapped(d, 54, 498, 560,
                 "• 승리 보상: 단독 최소 숫자 제출자 1명이 '그 숫자만큼' 승점 획득!\n"
                 "  (예: 숫자 5로 단독 승리하면 한 번에 +5점! 전원 중복 시 승자 없음)\n"
                 "• 최종 사용한 카드 1장: 게임에서 소모(제거)\n"
                 "• 선택 안 한 나머지 1장: '임시 보관 구역' 이동 → 바로 다음 1라운드 사용 불가!\n"
                 "• 전체 리셋: 6라운드 종료 후 & 12라운드 종료 후 전원 1~8 카드 풀충전!",
                 fnt(14), TEXT, 9)

    draw_panel(d, [656, 444, 1248, 706], "생존 체크포인트 (3·6·9·12·18R) & 핵심 전략")
    cp = ["3R\n1위 생존", "6R\n1위 생존\n(리셋)", "9R\n1위 생존", "12R\n1위 생존\n(리셋)", "18R\n최하위\n즉시 탈락!"]
    cx = 678
    for i, t in enumerate(cp):
        col = CRIMSON if i == 4 else (GOLD if i in (1, 3) else EMERALD)
        d.rounded_rectangle([cx, 498, cx + 98, 586], radius=10, fill=PANEL2, outline=col, width=2)
        d.text((cx + 49, 542), t, fill=col, font=fnt(12, True), anchor="mm")
        if i < 4:
            draw_arrow(d, cx + 100, 542, cx + 112, 542, fill=GOLD, width=2, head=5)
        cx += 112
    draw_wrapped(d, 678, 608, 550,
                 "• 고득점 틈새: 1~3은 극심하게 겹치므로 4~6을 끼워 넣어 일발 5~6점 노리기!\n"
                 "• 카운팅 저격: 리셋 전 4~6R에는 상대 남은 패+쿨타임을 추적해 확정 중복 저격!",
                 fnt(13), MUTED, 6)
    img.save(os.path.join(OUT_DIR, "s2_02_remove_one.png"))

# ==========================================================
# S2-03: 언노운 (Unknown)
# ==========================================================
def make_s2_03():
    img, d = new_canvas("2일차 메인 매치", "언노운", "Unknown",
                        "인원: 12명  |  장르: 히든 룰 추론 + 정육면체 주사위 굴리기 레이스  |  매 라운드 히든 룰 1개씩 공개")
    draw_panel(d, [32, 118, 620, 706], "6색 격자 보드 & 중앙 검은색 골인 지점")
    gx0, gy0, cs = 78, 180, 68
    palette_map = {'G':(68,74,88), 'R':(170,48,60), 'Y':(180,145,42), 'B':(48,108,185), 'E':(42,140,86), 'P':(120,74,180), 'W':(225,230,240), 'K':(12,14,20)}
    board = [
        "GGGGGGG",
        "GRYBEWG",
        "GBPWRYG",
        "GYWKBRG",
        "GWEPBYG",
        "GBRYEPG",
        "GGGGGGG",
    ]
    for r in range(7):
        for c in range(7):
            x, y = gx0 + c * cs, gy0 + r * cs
            ch = board[r][c]
            d.rectangle([x, y, x + cs - 3, y + cs - 3], fill=palette_map[ch], outline=GOLD if ch == 'K' else BORDER, width=3 if ch == 'K' else 1)
            if ch == 'K':
                d.text((x + cs // 2 - 1, y + cs // 2 - 1), "GOAL", fill=GOLD, font=fnt(15, True), anchor="mm")
            elif ch == 'W':
                d.text((x + cs // 2 - 1, y + cs // 2 - 1), "추방!", fill=CRIMSON, font=fnt(12, True), anchor="mm")
            elif r == 0 and c == 3:
                d.text((x + cs // 2 - 1, y + cs // 2 - 1), "출발", fill=TEXT, font=fnt(12, True), anchor="mm")
    # Cube token rolling
    d.rounded_rectangle([gx0 + 3 * cs + 10, gy0 + 1 * cs + 10, gx0 + 4 * cs - 12, gy0 + 2 * cs - 12], radius=8, fill=BLUE, outline=TEXT, width=3)
    d.text((gx0 + 3.5 * cs - 1, gy0 + 1.5 * cs - 1), "말", fill=TEXT, font=fnt(16, True), anchor="mm")
    draw_arrow(d, gx0 + 3.5 * cs, gy0 + 1.8 * cs, gx0 + 3.5 * cs, gy0 + 2.5 * cs, fill=GOLD, width=4, head=8)
    d.text((326, 676), "외곽 회색 = 출발 구역 | 내부 6색(빨·노·파·초·보·흰) | 중앙 검정 = 골인!", fill=GOLD, font=fnt(13, True), anchor="mm")

    draw_panel(d, [644, 118, 1248, 396], "정육면체 주사위 굴리기(Tumbling) & 흰색 추방 히든 룰")
    # Cube net illustration
    d.rounded_rectangle([670, 180, 770, 280], radius=12, fill=BLUE, outline=TEXT, width=3)
    d.text((720, 218), "윗면: 파랑", fill=TEXT, font=fnt(13, True), anchor="mm")
    d.text((720, 246), "(뒤쪽: 흰색)", fill=(235, 240, 255), font=fnt(12, True), anchor="mm")
    draw_arrow(d, 782, 230, 862, 230, fill=GOLD, width=4, head=10)
    d.text((822, 206), "앞으로\n1칸 굴림!", fill=GOLD, font=fnt(12, True), anchor="mm")
    d.rounded_rectangle([874, 180, 974, 280], radius=12, fill=(235, 238, 245), outline=CRIMSON, width=3)
    d.text((924, 218), "윗면: 흰색!", fill=CRIMSON, font=fnt(14, True), anchor="mm")
    d.text((924, 246), "추방 발동!", fill=DARK_TEXT, font=fnt(12, True), anchor="mm")
    draw_arrow(d, 986, 230, 1052, 230, fill=CRIMSON, width=4, head=10)
    d.rounded_rectangle([1062, 180, 1226, 280], radius=12, fill=(52, 22, 28), outline=CRIMSON, width=2)
    d.text((1144, 216), "추방의 징표!", fill=CRIMSON, font=fnt(15, True), anchor="mm")
    d.text((1144, 246), "회색 출발구역 복귀", fill=TEXT, font=fnt(12), anchor="mm")
    draw_wrapped(d, 668, 300, 560,
                 "• 흰색 추방 룰: 이동/밀림 결과 ① 말 윗면이 '흰색' OR ② '흰색 칸' 도달 시 즉시 추방!\n"
                 "• 딜러는 결과('추방!')만 선언하고 '왜 발동했는지'는 비밀 → 매 라운드 1개씩 공개.",
                 fnt(13), AMBER, 6)

    draw_panel(d, [644, 416, 1248, 706], "핵심 히든 룰(밀어내기·색상 연계) & 승리 전략")
    draw_wrapped(d, 668, 470, 560,
                 "• 밀어내기(Push): 다른 플레이어 말이 있는 칸으로 굴러 들어가면 상대 말을\n"
                 "  같은 방향으로 1칸 밀어 굴림! 밀려난 말은 일반 효과는 안 터지나 '추방'은 예외 적용!\n"
                 "• 색상 일치·추가 이동: 윗면 색과 바닥 칸 색 일치 또는 특수 조건 시 추가 이동 발동.\n"
                 "• 필승 전략:\n"
                 "  1. 주사위 6면 전개도 암산으로 3수 앞 윗면 색(특히 흰색 반대면)을 완벽 통제.\n"
                 "  2. 초반 1~2R 연합과 역할 분담 실험으로 히든 룰 선점 및 외부 비밀 유지.\n"
                 "  3. 선두 주자를 흰색 칸으로 밀어 넣어 출발점으로 날려버리는 공격적 Push!",
                 fnt(13), TEXT, 8)
    img.save(os.path.join(OUT_DIR, "s2_03_unknown.png"))

# ==========================================================
# S2-04: 시간 경매 (Time Auction)
# ==========================================================
def make_s2_04():
    img, d = new_canvas("2일차 감옥 매치", "시간 경매", "Time Auction",
                        "인원: 6명  |  장르: 10분(600초) 시간 자원 올페이 버튼 경매  |  19라운드 · 0.1초 단위 차감")
    draw_panel(d, [32, 118, 660, 706], "라운드별 비공개 실시간 버튼 입찰 (올페이 경매 예시)")
    bars = [("P1 (A)", 12.4, BLUE, "패배 (-12.4초 소모)"),
            ("P2 (B)", 35.0, EMERALD, "★낙찰! (+1표식 / -35.0초)"),
            ("P3 (C)", 0.0, MUTED, "즉시 포기 (0.0초 보존!)"),
            ("P4 (D)", 34.2, CRIMSON, "최악의 2등! (0표식 / -34.2초 소모)"),
            ("P5 (E)", 5.1, BLUE, "패배 (-5.1초 소모)"),
            ("P6 (F)", 0.0, MUTED, "즉시 포기 (0.0초 보존!)")]
    by = 186
    for nm, sec, col, note in bars:
        d.text((54, by + 18), nm, fill=TEXT, font=fnt(14, True), anchor="lm")
        bw = int(sec * 8.2)
        d.rounded_rectangle([140, by, 440, by + 36], radius=6, fill=PANEL2, outline=BORDER, width=1)
        if bw > 0:
            d.rounded_rectangle([140, by, 140 + bw, by + 36], radius=6, fill=col)
        d.text((150 + max(bw, 4), by + 18), f"{sec:.1f}초", fill=TEXT, font=fnt(13, True), anchor="lm")
        d.text((454, by + 18), note, fill=col if col != MUTED else MUTED, font=fnt(12, True), anchor="lm")
        by += 68
    d.rounded_rectangle([54, 608, 638, 684], radius=10, fill=(44, 34, 18), outline=GOLD, width=2)
    d.text((346, 632), "공개 정보: 오직 '낙찰자 이름 & 낙찰 시간(35.0초)'만 공개!", fill=GOLD, font=fnt(14, True), anchor="mm")
    d.text((346, 660), "타인의 사용 시간 및 잔여 시간은 완전 비공개! 0.1초 동률 시 표식 유찰(소멸)", fill=TEXT, font=fnt(12), anchor="mm")

    draw_panel(d, [684, 118, 1248, 706], "규칙 요약 & 올페이(All-Pay) 필승 공식")
    blocks = [
        ("초기 자원 & 목표", BLUE, "1인당 10분 00.0초(600초) 지급, 총 19라운드(승리 표식 19개).\n19R 종료 시 표식 1위 피스 +1개 / 최하위 1인 즉시 탈락!\n동점 시 '남은 시간이 더 많은 플레이어'가 상위 순위."),
        ("올페이(All-Pay) 철칙", CRIMSON, "낙찰 실패해도 버튼을 누르고 있던 시간은 전액 영구 차감!\n→ 아깝게 2등으로 지는 것이 최악의 패착.\n→ 들어갈 라운드는 확실히 길게, 쉴 라운드는 '0.0초 즉시 포기'!"),
        ("생존 커트라인 & 시간 카운팅", EMERALD, "19개 ÷ 6명 = 평균 3.17개 → 안정적으로 3~4개 확보 시 생존권.\n낙찰 기록을 메모/암산해 후반부 상대의 최대 잔여 시간을 역산하면,\n'상대 남은 시간 + 0.5초'로 100% 확정 낙찰 가능!"),
    ]
    y0 = 180
    for title, col, desc in blocks:
        d.rounded_rectangle([706, y0, 1226, y0 + 150], radius=12, fill=PANEL2, outline=col, width=2)
        d.text((726, y0 + 26), title, fill=col, font=fnt(16, True), anchor="lm")
        draw_wrapped(d, 726, y0 + 52, 480, desc, fnt(13), TEXT, 8)
        y0 += 166
    img.save(os.path.join(OUT_DIR, "s2_04_time_auction.png"))

# ==========================================================
# S2-05: 핼러윈 몬스터 (Halloween Monster)
# ==========================================================
def make_s2_05():
    img, d = new_canvas("3일차 메인 매치", "핼러윈 몬스터", "Halloween Monster",
                        "인원: 11명  |  장르: 3전장 RPG 몬스터 막타 사냥 + 히든 PvP 처치  |  최대 3인 동맹 균등 분배")
    draw_panel(d, [32, 118, 700, 444], "3개 전장 (이중 실선 = 공격 가능 구역!) & 막타 독식")
    mons = [("전장 1: 고블린", "HP ♥ 6", "전리품: 피스 +1", EMERALD),
            ("전장 2: 뱀파이어", "HP ♥ 10", "전리품: 시한폭탄", PURPLE),
            ("전장 3: 사신(특수)", "HP ♥ 14", "전리품: 피스 +2", CRIMSON)]
    mx = 58
    for nm, hp, loot, col in mons:
        # Double solid line!
        d.rectangle([mx, 178, mx + 196, 360], outline=GOLD, width=2)
        d.rectangle([mx + 6, 184, mx + 190, 354], fill=PANEL2, outline=GOLD, width=2)
        d.text((mx + 98, 214), nm, fill=col, font=fnt(15, True), anchor="mm")
        d.text((mx + 98, 260), hp, fill=CRIMSON, font=fnt(22, True), anchor="mm")
        d.rounded_rectangle([mx + 22, 298, mx + 174, 336], radius=6, fill=PANEL, outline=col, width=1)
        d.text((mx + 98, 317), loot, fill=GOLD, font=fnt(13, True), anchor="mm")
        mx += 212
    d.text((366, 396), "막타(Last Hit) 독식: 몬스터 HP를 0으로 만든 마지막 일격자만 승점+전리품 독식!", fill=GOLD, font=fnt(14, True), anchor="mm")
    d.text((366, 422), "기본 지급: 전원 승점(HP) ♥ 5 + 기본 무기 '단검'  |  매 라운드 순서대로 1회 의무 공격", fill=MUTED, font=fnt(13), anchor="mm")

    draw_panel(d, [724, 118, 1248, 444], "★ 충격의 히든 룰: 공격 순서 맨 끝 플레이어 = 공격 가능!")
    order = ["순서 1: 플레이어 A  (♥ 8)", "순서 2: 플레이어 B  (♥ 6)", "순서 3: ...  (♥ 5)", "순서 11 (맨 끝): 플레이어 X  (♥ 5)"]
    oy = 176
    for i, txt in enumerate(order):
        is_last = (i == 3)
        if is_last:
            # Double solid line around last player!
            d.rectangle([744, oy - 4, 1228, oy + 58], outline=CRIMSON, width=2)
            d.rectangle([750, oy + 2, 1222, oy + 52], fill=(56, 20, 26), outline=CRIMSON, width=2)
            d.text((986, oy + 27), txt + "  ← 이중 실선!", fill=CRIMSON, font=fnt(14, True), anchor="mm")
        else:
            d.rounded_rectangle([748, oy, 1224, oy + 40], radius=8, fill=PANEL2, outline=BORDER, width=1)
            d.text((766, oy + 20), txt, fill=TEXT, font=fnt(14), anchor="lm")
        oy += 52
    draw_wrapped(d, 746, 394, 480,
                 "→ 공격 순서표 맨 끝 칸에도 똑같은 '이중 실선' 표시! 무기로 공격해\n"
                 "  플레이어의 승점(♥HP)을 0 이하로 만들면 그 플레이어 즉시 탈락!!",
                 fnt(13), AMBER, 5)

    draw_panel(d, [32, 464, 1248, 706], "동맹 시스템 · 특수 무기 · 핵심 전략")
    draw_wrapped(d, 56, 520, 1170,
                 "• 공식 동맹 (최대 3명): 시작 전 딜러룸에서 결성 가능 → 모든 몬스터 사망 후 종료 시 동맹원 승점을 합산해 균등 분배! (1위 피스 +6개)\n"
                 "• 특수 무기 카드: 몬스터 처치 전리품으로 획득 (고화력 무기, 얼음, 시한폭탄, 독 등 상태이상 효과로 막타 및 PvP 킬 각 설계)\n"
                 "• 핵심 전략 1 (동맹 막타 설계): 앞선 동맹원 2명이 HP를 정확히 깎아두고 3번째 팀원이 막타로 전리품(피스+특수무기)을 독식.\n"
                 "• 핵심 전략 2 (공격 순서 관리): 히든 PvP 룰이 열린 뒤에는 절대 공격 순서 맨 끝(이중 실선)에 서지 않도록 순서를 통제하거나,\n"
                 "  반대로 경계 대상인 단독 강자를 맨 끝으로 몰아 특수 무기 집중 포화로 제거!",
                 fnt(14), TEXT, 10)
    img.save(os.path.join(OUT_DIR, "s2_05_halloween_monster.png"))

# ==========================================================
# S2-06: 저격 홀덤 (Sniper Hold'em)
# ==========================================================
def make_s2_06():
    img, d = new_canvas("3일차 감옥 매치", "저격 홀덤", "Sniper Hold'em",
                        "인원: 5명 (각 60칩)  |  40장 덱(1~10×4, 무늬없음)  |  칩 75개 달성 시 즉시 생존 이탈  |  쇼다운 직전 '족보 저격'!")
    draw_panel(d, [32, 118, 680, 444], "쇼다운 직전 '저격 선언' 역전극 예시")
    # Community cards
    d.text((356, 174), "공유 카드 4장 (플러시 없음 · 6장 중 최선 5장 조합)", fill=MUTED, font=fnt(13, True), anchor="mm")
    comm = ["7", "7", "8", "9"]
    for i, c in enumerate(comm):
        bx = 186 + i * 88
        d.rounded_rectangle([bx, 194, bx + 72, 272], radius=10, fill=(242, 244, 250), outline=GOLD, width=2)
        d.text((bx + 36, 233), c, fill=DARK_TEXT, font=fnt(28, True), anchor="mm")
    # Player A vs Player B
    d.rounded_rectangle([54, 294, 344, 424], radius=10, fill=(52, 22, 28), outline=CRIMSON, width=2)
    d.text((199, 316), "플레이어 A [손패: 7, 10]", fill=TEXT, font=fnt(14, True), anchor="mm")
    d.text((199, 344), "완성 족보: 7 트리플", fill=GOLD, font=fnt(16, True), anchor="mm")
    d.text((199, 376), "× B에게 '7 트리플 저격' 피격!", fill=CRIMSON, font=fnt(13, True), anchor="mm")
    d.text((199, 402), "→ 즉시 '죽은 패(최하위)' 무효화!", fill=CRIMSON, font=fnt(12), anchor="mm")

    d.rounded_rectangle([368, 294, 658, 424], radius=10, fill=(22, 50, 38), outline=EMERALD, width=2)
    d.text((513, 316), "플레이어 B [손패: 8, 2]", fill=TEXT, font=fnt(14, True), anchor="mm")
    d.text((513, 344), "완성 족보: 8 투페어 (8-8-7-7-9)", fill=EMERALD, font=fnt(15, True), anchor="mm")
    d.text((513, 376), "저격 회피 성공!", fill=EMERALD, font=fnt(13, True), anchor="mm")
    d.text((513, 402), "★ 팟(Pot) 전체 독식 승리!", fill=GOLD, font=fnt(14, True), anchor="mm")

    draw_panel(d, [704, 118, 1248, 444], "7대 족보 서열 & 저격 선언 표기법")
    ranks = [
        ("1. 포카드", "7 포카드 (7-7-7-7-X)", GOLD),
        ("2. 풀하우스 (★예외!)", "7 풀하우스 (트리플 숫자 기준! 7-7-7-3-3)", CRIMSON),
        ("3. 스트레이트", "10 스트레이트 (6-7-8-9-10)", PURPLE),
        ("4. 트리플", "7 트리플 (7-7-7-X-Y)", EMERALD),
        ("5. 투페어", "8 투페어 (높은 페어 기준)", BLUE),
        ("6. 원페어", "7 원페어", CYAN),
        ("7. 하이카드", "10 하이카드", MUTED),
    ]
    ry = 172
    for nm, ex, col in ranks:
        d.text((726, ry), nm, fill=col, font=fnt(14, True))
        d.text((904, ry), ex, fill=TEXT, font=fnt(13))
        ry += 36

    draw_panel(d, [32, 464, 1248, 706], "진행 순서 · 칩 파이 축소(300→75) · 심리전 전략")
    steps = ["기본 1칩(앤티)", "개인2장+공유2장\n→ 1차 베팅", "공유2장 추가(총4장)\n→ 2차 베팅", "★선부터 시계방향\n족보 1개 저격 선언!", "쇼다운 판정\n(저격패=즉시 최하위)"]
    sx = 56
    for i, st in enumerate(steps):
        d.rounded_rectangle([sx, 520, sx + 210, 588], radius=10, fill=PANEL2, outline=CRIMSON if i == 3 else GOLD, width=2)
        d.text((sx + 105, 554), st, fill=TEXT, font=fnt(13, True), anchor="mm")
        if i < 4:
            draw_arrow(d, sx + 212, 554, sx + 236, 554, fill=GOLD, width=2, head=7)
        sx += 238
    draw_wrapped(d, 56, 608, 1170,
                 "• 칩 75개 탈출 규칙: 5명×60칩=300칩 시작. 75칩 도달 즉시 75칩 반납 후 생존 이탈 → 테이블 파이가 300→225→150→75로 급감!\n"
                 "• 핵심 역심리: 최고의 패(넛츠)로 강하게 레이즈하면 100% 저격당해 죽음! 약하게 베팅해 속이거나 2등 족보로 들어가 1등 족보를 직접 저격!",
                 fnt(14), TEXT, 8)
    img.save(os.path.join(OUT_DIR, "s2_06_sniper_holdem.png"))

# ==========================================================
# S2-07: 보물섬 (Treasure Island)
# ==========================================================
def make_s2_07():
    img, d = new_canvas("4일차 메인 매치", "보물섬", "Treasure Island",
                        "인원: 8명  |  9×9 지도(출발 C2) · 화살표 경매(1,2,3,5,7R) & 탐색(4,6,8,9R)  |  보물상자 1 + 힌트상자 9")
    draw_panel(d, [32, 118, 600, 706], "9×9 보물섬 지도 & 화살표 경로 잇기 (출발점 C2)")
    gx0, gy0, cs = 78, 178, 52
    water = {(0,5),(0,6),(1,5),(1,6),(4,3),(4,4),(5,3),(5,4),(7,7),(8,7)}
    chests = {(1,7):("15점",GOLD), (3,1):("5점",BLUE), (6,6):("보물★",CRIMSON), (7,2):("12점",EMERALD), (2,4):("8점",AMBER)}
    for r in range(9):
        for c in range(9):
            x, y = gx0 + c * cs, gy0 + r * cs
            fc = (24, 60, 108) if (r, c) in water else (44, 52, 42)
            d.rectangle([x, y, x + cs - 2, y + cs - 2], fill=fc, outline=BORDER, width=1)
            if (r, c) == (1, 2):
                d.rounded_rectangle([x + 3, y + 3, x + cs - 5, y + cs - 5], radius=6, fill=EMERALD)
                d.text((x + cs // 2 - 1, y + cs // 2 - 1), "C2출발", fill=DARK_TEXT, font=fnt(11, True), anchor="mm")
            elif (r, c) in chests:
                lbl, col = chests[(r, c)]
                d.rounded_rectangle([x + 3, y + 3, x + cs - 5, y + cs - 5], radius=6, fill=PANEL2, outline=col, width=2)
                d.text((x + cs // 2 - 1, y + cs // 2 - 1), lbl, fill=col, font=fnt(11, True), anchor="mm")
    # Sample arrow path from C2 (1,2) -> (3,2) -> (3,5) -> (6,5) -> (6,6)
    pts = [(1,2),(3,2),(3,5),(6,5),(6,6)]
    for i in range(len(pts) - 1):
        r1, c1 = pts[i]
        r2, c2 = pts[i + 1]
        draw_arrow(d, gx0 + c1 * cs + 25, gy0 + r1 * cs + 25, gx0 + c2 * cs + 25, gy0 + r2 * cs + 25, fill=GOLD, width=4, head=8)
    d.text((316, 666), "규칙: C2 출발 → 화살표 빨간 점끼리 연결 · 중간 교차/장애물 통과 불가!", fill=GOLD, font=fnt(13, True), anchor="mm")

    draw_panel(d, [624, 118, 1248, 412], "9라운드 교대 진행 (경매 5회 / 섬 탐색 4회)")
    r_seq = [("1R", "경매", BLUE), ("2R", "경매", BLUE), ("3R", "경매", BLUE), ("4R", "탐색", EMERALD),
             ("5R", "경매", BLUE), ("6R", "탐색", EMERALD), ("7R", "경매", BLUE), ("8R", "탐색", EMERALD), ("9R", "탐색", EMERALD)]
    rx = 644
    for rn, tp, col in r_seq:
        d.rounded_rectangle([rx, 178, rx + 58, 242], radius=8, fill=PANEL2, outline=col, width=2)
        d.text((rx + 29, 198), rn, fill=TEXT, font=fnt(13, True), anchor="mm")
        d.text((rx + 29, 224), tp, fill=col, font=fnt(12, True), anchor="mm")
        rx += 65
    draw_wrapped(d, 646, 260, 580,
                 "• 경매 라운드: 칩 20개 시작. 비공개 최고 입찰자부터 매물 화살표(11~13개) 중 1개 선점.\n"
                 "• 탐색 라운드: 딜러룸(최대 3분)에서 화살표를 이어 상자 오픈! (동맹 화살표 1개 대여 가능)\n"
                 "• 상자 점수: 최초 오픈 시 고유 점수(5/8/12/15점) + 단서 획득 / 재오픈 시 5점 고정!\n"
                 "• 보물 상자(1개) 발견 즉시 게임 종료 + 상대 피스 강탈 등 특전!",
                 fnt(13), TEXT, 7)

    draw_panel(d, [624, 432, 1248, 706], "최종 승점별 피스 정산 & 전략")
    tiers = [("41점 이상", "+2 피스", GOLD), ("31~40점", "+1 피스", EMERALD), ("21~30점", "0 (유지)", MUTED), ("20점 이하", "-1 ~ -2 피스", CRIMSON)]
    tx = 646
    for rng, rw, col in tiers:
        d.rounded_rectangle([tx, 490, tx + 136, 568], radius=10, fill=PANEL2, outline=col, width=2)
        d.text((tx + 68, 514), rng, fill=TEXT, font=fnt(13, True), anchor="mm")
        d.text((tx + 68, 544), rw, fill=col, font=fnt(15, True), anchor="mm")
        tx += 146
    draw_wrapped(d, 646, 588, 580,
                 "• 사용 화살표 회수: 상자 오픈에 쓴 화살표는 그 라운드 회수 후 다음 R 반환.\n"
                 "• 핵심 전략: C2 출발점을 벗어나는 핵심 꺾임 화살표를 경매로 선점하고,\n"
                 "  동맹과 '1개 대여 규칙'을 교차 활용해 12·15점 상자 선점 후 보물 좌표 역산!",
                 fnt(13), TEXT, 7)
    img.save(os.path.join(OUT_DIR, "s2_07_treasure_island.png"))

# ==========================================================
# S2-08: 트리플 다이스 (Triple Dice)
# ==========================================================
def make_s2_08():
    img, d = new_canvas("4일차 감옥 매치", "트리플 다이스", "Triple Dice",
                        "인원: 4명  |  오픈 주사위 9개 + 히든 2개(빨강·파랑)  |  3개 조합 대결 + 승점 구간 예측(적중 시 ×2배)  |  4라운드")
    draw_panel(d, [32, 118, 660, 444], "개인 주사위 11개 구성 & 히든 마커 블러핑")
    # 9 white open dice
    d.text((54, 174), "오픈 주사위 9개 (전원 공개):", fill=TEXT, font=fnt(14, True))
    opens = [5, 5, 4, 3, 2, 1, 1, 6, 3]
    for i, v in enumerate(opens):
        bx = 54 + i * 64
        d.rounded_rectangle([bx, 202, bx + 54, 256], radius=10, fill=(238, 242, 250), outline=BORDER, width=2)
        d.text((bx + 27, 229), str(v), fill=DARK_TEXT, font=fnt(24, True), anchor="mm")
    # 2 hidden dice
    d.text((54, 276), "히든 주사위 2개 (다이스 타워 — 본인만 확인!):", fill=GOLD, font=fnt(14, True))
    d.rounded_rectangle([54, 304, 198, 368], radius=10, fill=(56, 20, 28), outline=CRIMSON, width=2)
    d.text((126, 336), "빨강 히든: [5]", fill=CRIMSON, font=fnt(16, True), anchor="mm")
    d.rounded_rectangle([214, 304, 358, 368], radius=10, fill=(20, 38, 68), outline=BLUE, width=2)
    d.text((286, 336), "파랑 히든: [2]", fill=BLUE, font=fnt(16, True), anchor="mm")
    draw_arrow(d, 370, 336, 422, 336, fill=GOLD, width=3, head=8)
    d.rounded_rectangle([432, 298, 640, 374], radius=10, fill=(38, 32, 16), outline=GOLD, width=2)
    d.text((536, 322), "제출: [5] [5] [빨강마커]", fill=GOLD, font=fnt(14, True), anchor="mm")
    d.text((536, 350), "→ 숨겨진 '5 트리플' 완성!", fill=EMERALD, font=fnt(13, True), anchor="mm")
    d.text((346, 408), "※ 전원 제출 완료 후 히든 주사위 숫자 일제 공개 (가짜 마커 블러핑 가능!)", fill=MUTED, font=fnt(13), anchor="mm")

    draw_panel(d, [684, 118, 1248, 444], "3개 주사위 족보 서열 & 대결 순위 점수")
    hands = [("1. 트리플", "같은 숫자 3개 (예: 6-6-6)", GOLD),
             ("2. 스트레이트", "연속 숫자 3개 (예: 4-5-6 / 5-6-1 불가)", EMERALD),
             ("3. 더블", "같은 숫자 2개 (예: 5-5-3)", BLUE),
             ("4. 싱글", "해당 없음 (높은 눈 순 비교)", MUTED)]
    hy = 176
    for nm, desc, col in hands:
        d.rounded_rectangle([706, hy, 1226, hy + 42], radius=8, fill=PANEL2, outline=col, width=1)
        d.text((722, hy + 21), nm, fill=col, font=fnt(14, True), anchor="lm")
        d.text((854, hy + 21), desc, fill=TEXT, font=fnt(13), anchor="lm")
        hy += 50
    d.rounded_rectangle([706, 384, 1226, 428], radius=8, fill=(24, 46, 36), outline=EMERALD, width=2)
    d.text((966, 406), "대결 순위 점수:  1위 +6점  |  2위 +3점  |  3위 +1점  |  4위 0점", fill=EMERALD, font=fnt(15, True), anchor="mm")

    draw_panel(d, [32, 464, 1248, 706], "라운드 점수 구간 예측 카드 4종 (적중 시 해당 라운드 획득 점수 ×2배!)")
    preds = [("ZERO", "0점 예측", "특수 보너스/방어", PURPLE),
             ("MIN", "1 ~ 6점", "적중 시 ×2배!", BLUE),
             ("MORE", "7 ~ 10점", "적중 시 ×2배!", EMERALD),
             ("MAX", "11점 이상", "적중 시 ×2배!", GOLD)]
    px = 64
    for nm, rng, rew, col in preds:
        d.rounded_rectangle([px, 520, px + 266, 616], radius=12, fill=PANEL2, outline=col, width=2)
        d.text((px + 133, 546), nm, fill=col, font=fnt(20, True), anchor="mm")
        d.text((px + 133, 574), rng, fill=TEXT, font=fnt(14, True), anchor="mm")
        d.text((px + 133, 598), rew, fill=AMBER, font=fnt(12, True), anchor="mm")
        px += 292
    d.text((640, 658), "★ 핵심 견제: 상대가 MORE/MAX를 찍었다고 판단되면 일부러 순위를 흔들어 상대의 2배 보너스를 깨뜨리는 전략이 치명적!",
           fill=AMBER, font=fnt(14, True), anchor="mm")
    img.save(os.path.join(OUT_DIR, "s2_08_triple_dice.png"))

# ==========================================================
# S2-09: 균형의 만칼라 (Balance Mancala)
# ==========================================================
def make_s2_09():
    img, d = new_canvas("5일차 메인 매치", "균형의 만칼라", "Balance Mancala",
                        "인원: 7명  |  3색(빨·파·초) 균형 점수 만칼라  |  누구든 한 색 30점 도달 시 종료  |  천사칸·악마칸 정치전")
    draw_panel(d, [32, 118, 632, 706], "만칼라 원형 보드: 3색 접시 + 천사칸(흰) & 악마칸(검)")
    cx, cy, R = 332, 418, 178
    pits = [("악마칸", (18,20,28), CRIMSON), ("빨강", (150,40,52), CRIMSON), ("파랑", (40,90,165), BLUE),
            ("초록", (34,125,74), EMERALD), ("빨강", (150,40,52), CRIMSON), ("파랑", (40,90,165), BLUE),
            ("천사칸", (235,240,250), GOLD), ("초록", (34,125,74), EMERALD), ("빨강", (150,40,52), CRIMSON),
            ("파랑", (40,90,165), BLUE), ("초록", (34,125,74), EMERALD), ("빨강", (150,40,52), CRIMSON)]
    d.ellipse([cx - R, cy - R, cx + R, cy + R], outline=GOLD_DIM, width=3)
    for i, (lbl, fc, oc) in enumerate(pits):
        ang = -math.pi / 2 + i * (2 * math.pi / len(pits))
        px, py = cx + R * math.cos(ang), cy + R * math.sin(ang)
        rad = 38 if lbl in ("악마칸", "천사칸") else 29
        d.ellipse([px - rad, py - rad, px + rad, py + rad], fill=fc, outline=oc, width=3)
        tcol = DARK_TEXT if lbl == "천사칸" else (CRIMSON if lbl == "악마칸" else TEXT)
        d.text((px, py), lbl, fill=tcol, font=fnt(13 if rad > 30 else 12, True), anchor="mm")
    d.rounded_rectangle([cx - 104, cy - 58, cx + 104, cy + 58], radius=12, fill=PANEL2, outline=GOLD, width=2)
    d.text((cx, cy - 30), "만칼라 파종 방식", fill=GOLD, font=fnt(15, True), anchor="mm")
    d.text((cx, cy - 2), "한 칸의 말들을 집어", fill=TEXT, font=fnt(13), anchor="mm")
    d.text((cx, cy + 18), "시계방향으로 1개씩 분배", fill=TEXT, font=fnt(13), anchor="mm")
    d.text((cx, cy + 38), "마지막 착지 칸 점수 획득!", fill=EMERALD, font=fnt(12, True), anchor="mm")
    d.text((332, 668), "흰 천사칸: 내 '최저 색' 점수 증가(균형↑)  |  검은 악마칸: 내 '최고 색' 점수 증가(균형 붕괴!)", fill=AMBER, font=fnt(12, True), anchor="mm")

    draw_panel(d, [656, 118, 1248, 444], "최종 점수 공식 & 편중 폭격 시뮬레이션")
    d.rounded_rectangle([680, 174, 1224, 232], radius=10, fill=(38, 32, 16), outline=GOLD, width=2)
    d.text((952, 203), "최종 점수 = 최저색 점수 - (최고색 점수 - 최저색 점수)", fill=GOLD, font=fnt(17, True), anchor="mm")

    d.rounded_rectangle([680, 250, 944, 422], radius=10, fill=(22, 48, 36), outline=EMERALD, width=2)
    d.text((812, 274), "균형형 A (안전!)", fill=EMERALD, font=fnt(15, True), anchor="mm")
    d.text((812, 308), "빨 18 / 파 19 / 초 18", fill=TEXT, font=fnt(15, True), anchor="mm")
    d.text((812, 342), "18 - (19 - 18) = 17점", fill=GOLD, font=fnt(18, True), anchor="mm")
    d.text((812, 382), "15점 초과 → 페널티 면제!", fill=EMERALD, font=fnt(13), anchor="mm")

    d.rounded_rectangle([960, 250, 1224, 422], radius=10, fill=(52, 22, 28), outline=CRIMSON, width=2)
    d.text((1092, 274), "편중형 B (악마칸 피격!)", fill=CRIMSON, font=fnt(15, True), anchor="mm")
    d.text((1092, 308), "빨 11 / 파 13 / 초 20", fill=TEXT, font=fnt(15, True), anchor="mm")
    d.text((1092, 342), "11 - (20 - 11) = 2점!", fill=CRIMSON, font=fnt(18, True), anchor="mm")
    d.text((1092, 382), "15점 이하 → 피스 절반 몰수!", fill=CRIMSON, font=fnt(13), anchor="mm")

    draw_panel(d, [656, 464, 1248, 706], "치명적 피스 페널티 & 연합 정치전")
    draw_wrapped(d, 680, 520, 548,
                 "• 종료 트리거: 어느 1명이라도 단일 색 점수가 30점 이상 도달 시 즉시 종료!\n"
                 "• 15점 이하 페널티: 보유 피스의 절반(소수점 버림) 강제 차감!\n"
                 "• 1위의 최하위 피스 약탈: 최종 1위가 최하위의 피스 5개를 약탈 (0개 시 즉시 탈락!).\n"
                 "• 핵심 정치전: 다수 연합이 표적의 말을 '악마칸'에 계속 꽂아 단일 색만 30점으로\n"
                 "  터뜨리면, 표적은 마이너스 점수로 피스 절반 몰수 + 5개 약탈까지 당해 즉사!",
                 fnt(13), TEXT, 9)
    img.save(os.path.join(OUT_DIR, "s2_09_balance_mancala.png"))

# ==========================================================
# S2-10: 벽바둑 (Wall Go - Season 2 Original)
# ==========================================================
def make_s2_10():
    img, d = new_canvas("5일차 감옥 매치", "벽바둑 (시즌 2 오리지널)", "Wall Go",
                        "인원: 3명 (각 말 2개)  |  7×7 보드  |  0·1·2칸 이동(제자리·꺾기 허용) + 인접 벽 1개 의무 설치")
    draw_panel(d, [32, 118, 592, 706], "7×7 보드판: 이동 + 벽 설치 & 독립 영역(집) 계산")
    gx0, gy0, cs = 78, 178, 66
    # Color isolated regions
    p1_area = {(0,0),(0,1),(0,2),(1,0),(1,1),(1,2),(2,0),(2,1),(2,2)}
    p2_area = {(0,4),(0,5),(0,6),(1,4),(1,5),(1,6),(2,5),(2,6)}
    p3_area = {(5,0),(5,1),(6,0),(6,1)}
    for r in range(7):
        for c in range(7):
            x, y = gx0 + c * cs, gy0 + r * cs
            fc = (24, 58, 96) if (r,c) in p1_area else ((22, 68, 48) if (r,c) in p2_area else ((68, 26, 36) if (r,c) in p3_area else PANEL2))
            d.rectangle([x, y, x + cs - 2, y + cs - 2], fill=fc, outline=BORDER, width=1)
    # Draw walls (thick gold lines)
    walls_v = [(0,3),(1,3),(2,3),(5,2),(6,2)]
    walls_h = [(3,0),(3,1),(3,2),(5,0),(5,1)]
    for r, c in walls_v:
        x = gx0 + c * cs - 1
        d.line([x, gy0 + r * cs, x, gy0 + (r + 1) * cs], fill=GOLD, width=6)
    for r, c in walls_h:
        y = gy0 + r * cs - 1
        d.line([gx0 + c * cs, y, gx0 + (c + 1) * cs, y], fill=GOLD, width=6)
    # Pieces
    pcs = [((1,1), BLUE, "P1"), ((4,4), BLUE, "P1"), ((1,5), EMERALD, "P2"), ((4,6), EMERALD, "P2"), ((6,0), CRIMSON, "P3"), ((5,5), CRIMSON, "P3")]
    for (r, c), col, lbl in pcs:
        px, py = gx0 + c * cs + cs // 2, gy0 + r * cs + cs // 2
        d.ellipse([px - 20, py - 20, px + 20, py + 20], fill=col, outline=TEXT, width=2)
        d.text((px, py), lbl, fill=TEXT, font=fnt(13, True), anchor="mm")
    d.text((312, 668), "P1 영역(9칸) · P2 영역(8칸) · P3 구석 갇힘(4칸) → 모든 말 완전 분리 시 종국!", fill=GOLD, font=fnt(12, True), anchor="mm")

    draw_panel(d, [616, 118, 1248, 434], "턴 진행 2단계 (이동 0~2칸 → 벽 1개 의무 설치)")
    d.rounded_rectangle([640, 176, 922, 344], radius=12, fill=PANEL2, outline=BLUE, width=2)
    d.text((781, 202), "① 말 이동 (0, 1, 2칸)", fill=BLUE, font=fnt(16, True), anchor="mm")
    draw_wrapped(d, 656, 228, 250,
                 "• 내 말 2개 중 1개 선택\n"
                 "• 상하좌우 직교 0~2칸 이동\n"
                 "• 1칸 후 90° 꺾기 허용!\n"
                 "• 0칸(제자리)도 허용!\n"
                 "  (벽·타 말 통과 불가)", fnt(13), TEXT, 6)
    draw_arrow(d, 926, 260, 954, 260, fill=GOLD, width=3, head=8)
    d.rounded_rectangle([958, 176, 1226, 344], radius=12, fill=PANEL2, outline=GOLD, width=2)
    d.text((1092, 202), "② 벽 설치 (의무!)", fill=GOLD, font=fnt(16, True), anchor="mm")
    draw_wrapped(d, 974, 228, 236,
                 "• 방금 이동을 마친 말의\n"
                 "  상하좌우 4변 중 빈 변\n"
                 "  1곳에 반드시 벽 설치!\n"
                 "• 설치된 벽은 영구 유지\n"
                 "• 턴당 제한시간 약 90초", fnt(13), TEXT, 6)
    d.text((932, 386), "※ 시즌 3 '벽바둑 2'와의 차이: 시즌 2는 모든 말이 동일 성능(0~2칸 자유 이동)!", fill=AMBER, font=fnt(13, True), anchor="mm")

    draw_panel(d, [616, 454, 1248, 706], "종료 판정 · 동점 처리 · 3인전 핵심 전략")
    draw_wrapped(d, 640, 510, 586,
                 "• 종료 조건: 모든 플레이어의 말들이 벽으로 완전히 분리되어 서로 만날 수 없을 때 종료.\n"
                 "• 영역 계산: 내 말이 속한 독립 영역 칸 수 총합 (내 말 2개가 같은 방이면 1번만 계산).\n"
                 "• 동점 처리: 총 칸 수 동률 시 '가장 넓은 단일 방(영역)'의 크기가 큰 쪽 상위.\n"
                 "• 핵심 전략: 3인전에서는 2:1 포위로 구석에 갇히면 즉사! 초반에 2개 말을 중앙~사분면에\n"
                 "  넓게 분산 배치하고, 마지막 봉쇄(1칸 틈 닫기) 타이밍을 쥐어 종료권을 장악하라!",
                 fnt(13), TEXT, 9)
    img.save(os.path.join(OUT_DIR, "s2_10_wall_go.png"))

# ==========================================================
# S2-11: 의심 베팅 (Doubt and Bet)
# ==========================================================
def make_s2_11():
    img, d = new_canvas("6일차 메인 매치", "의심 베팅", "Doubt and Bet",
                        "인원: 4명 (준결승 · 피스 1위 결승 직행!)  |  60장(5색×10 + 레인보우×10)  |  라이어스 다이스 + 포커 베팅")
    draw_panel(d, [32, 118, 632, 424], "60장 카드 구성 & 슬롯(5개) ↔ 피스 경제")
    colors = [("빨강", CRIMSON), ("노랑", AMBER), ("초록", EMERALD), ("파랑", BLUE), ("보라", PURPLE), ("레인보우(조커!)", GOLD)]
    for i, (cn, col) in enumerate(colors):
        r, c = divmod(i, 3)
        bx, by = 56 + c * 188, 174 + r * 74
        d.rounded_rectangle([bx, by, bx + 174, by + 60], radius=10, fill=PANEL2, outline=col, width=2)
        d.text((bx + 87, by + 22), cn, fill=col, font=fnt(14, True), anchor="mm")
        d.text((bx + 87, by + 44), "각 10장", fill=TEXT, font=fnt(12), anchor="mm")
    draw_wrapped(d, 56, 332, 556,
                 "• 레인보우 규칙: 색으로 직접 선언 불가! 단, 판정 시 어떤 색에나 자동 합산!\n"
                 "• 슬롯 5개 + 슬롯칩 4개 시작: 슬롯칩 1개 = 피스 1개 환전.\n"
                 "  패배해 슬롯칩을 잃으면 카드 받는 슬롯 1개 감소 (피스 1개로 복구 가능).",
                 fnt(13), TEXT, 6)

    draw_panel(d, [656, 118, 1248, 424], "라운드 진행 & 의심 후 포커식 베팅 공방")
    steps = [
        ("① 개수 선언 (3분)", BLUE, "테이블 전체 카드 중 특정 색 최소 장수(1~20) 선언 + 칩/피스 1개+ 베팅"),
        ("② 인정 (Accept)", EMERALD, "이전 선언자 칩 회수 → 본인이 '더 많은 장수'로 새 선언(색 변경 자유)"),
        ("② 의심 (Doubt)", CRIMSON, "거짓 선언 지목! → 즉시 [콜 / 레이즈 / 포기(Fold)] 포커 베팅 돌입!"),
        ("③ 전체 공개 판정", GOLD, "실제(선언색+레인보우) ≥ 선언장수 → 선언자 승 / 미만 → 의심자 승!"),
    ]
    sy = 172
    for t, col, desc in steps:
        d.rounded_rectangle([678, sy, 1226, sy + 52], radius=8, fill=PANEL2, outline=col, width=2)
        d.text((694, sy + 16), t, fill=col, font=fnt(14, True), anchor="lm")
        d.text((694, sy + 37), desc, fill=TEXT, font=fnt(12), anchor="lm")
        sy += 60

    draw_panel(d, [32, 444, 1248, 706], "기댓값 암산 공식 & 후반 피스 차감 규칙")
    d.rounded_rectangle([56, 502, 620, 680], radius=12, fill=PANEL2, outline=GOLD, width=2)
    draw_wrapped(d, 74, 518, 530,
                 "■ 기댓값(1/3 법칙) 예시:\n"
                 "  • 60장 중 [특정 색 10 + 레인보우 10] = 20장 = 정확히 1/3 확률!\n"
                 "  • 4명×5장=20장일 때 내 카드 5장을 뺀 상대 15장의 기댓값 = 5장.\n"
                 "  • 내 손에 빨강+레인보우가 3장 있다면? → 전체 기댓값은 약 8장!\n"
                 "    따라서 '빨강 6~7장' 선언은 수학적으로 매우 안전!",
                 fnt(13), TEXT, 8)
    d.rounded_rectangle([644, 502, 1224, 680], radius=12, fill=PANEL2, outline=CRIMSON, width=2)
    draw_wrapped(d, 662, 518, 546,
                 "■ 후반 압박 & 포커 심리전:\n"
                 "  • 15라운드부터 5라운드마다(15, 20, 25R…) 피스 강제 차감!\n"
                 "  • 의심 후 레이즈/폴드가 가능하므로, 레인보우를 다수 쥐고 낮게 불러\n"
                 "    상대의 의심을 유도한 뒤 빅 레이즈로 피스를 빼앗는 함정이 강력!\n"
                 "  • 종료 시 피스 1위 = 결승전 직행 / 남은 2명 = 6일차 감옥 매치!",
                 fnt(13), TEXT, 8)
    img.save(os.path.join(OUT_DIR, "s2_11_doubt_and_bet.png"))

# ==========================================================
# S2-12: 수식 피라미드 (Equation Pyramid)
# ==========================================================
def make_s2_12():
    img, d = new_canvas("6일차 감옥 매치", "수식 피라미드", "Equation Pyramid",
                        "인원: 2명 (1:1 결승 진출전)  |  10칸 피라미드(A~J) 중 3칸 조합 타깃 넘버  |  10라운드 × 3분  |  정답 +1 / 오답·중복 -1")
    draw_panel(d, [32, 118, 636, 706], "10칸 수식 피라미드 (A~J) & 타깃 넘버 = 19 예시")
    pyr = [[("A", "+5")], [("B", "×3"), ("C", "+4")], [("D", "-2"), ("E", "×7"), ("F", "÷2")],
           [("G", "+9"), ("H", "-6"), ("I", "×2"), ("J", "+1")]]
    hl = {"A", "B", "C"}
    cx_mid = 334
    y0 = 196
    for r_idx, row in enumerate(pyr):
        n = len(row)
        start_x = cx_mid - (n - 1) * 116 / 2
        y = y0 + r_idx * 96
        for c_idx, (lbl, expr) in enumerate(row):
            x = start_x + c_idx * 116
            is_h = lbl in hl
            d.rounded_rectangle([x - 48, y - 36, x + 48, y + 36], radius=12,
                                fill=(46, 38, 18) if is_h else PANEL2, outline=GOLD if is_h else BLUE, width=3 if is_h else 2)
            d.text((x - 32, y - 20), lbl, fill=GOLD if is_h else MUTED, font=fnt(13, True), anchor="mm")
            d.text((x + 4, y + 6), expr, fill=TEXT, font=fnt(24, True), anchor="mm")
    d.rounded_rectangle([66, 568, 602, 684], radius=12, fill=(22, 48, 36), outline=EMERALD, width=2)
    d.text((334, 594), "타깃 넘버 = 19  |  첫 번째 칸의 부호는 무조건 무시!", fill=GOLD, font=fnt(15, True), anchor="mm")
    d.text((334, 626), "정답 ① \"A, B, C\" → 5 × 3 + 4 = 19  (+1점!)", fill=EMERALD, font=fnt(15, True), anchor="mm")
    d.text((334, 656), "정답 ② \"C, A, B\" → 4 + 5 × 3 = 19  (순서 다른 교환 조합도 +1점!)", fill=CYAN, font=fnt(14, True), anchor="mm")

    draw_panel(d, [660, 118, 1248, 706], "진행 규칙 & 연쇄 득점 필승법")
    draw_wrapped(d, 684, 178, 540,
                 "■ 핵심 규칙 (총 10라운드, 라운드당 3분)\n"
                 "  1. 10개 칸 중 서로 다른 3칸을 순서대로 선택 (중복 칸 불가).\n"
                 "  2. 1번째 칸의 앞 연산 부호는 무시하고 숫자만 취함!\n"
                 "     (예: B(×3)를 맨 먼저 고르면 그냥 숫자 '3'으로 시작)\n"
                 "  3. 사칙연산 우선순위 엄격 적용 (곱셈·나눗셈 먼저, 덧셈·뺄셈 나중).\n"
                 "  4. 버저 후 알파벳 3개 선언:\n"
                 "     • 미선언 유효 수식 정답: +1점\n"
                 "     • 오답 / 시간초과 / 이미 나온 조합 중복 선언: -1점\n"
                 "  5. 3분 경과 OR 모든 정답 소진 시 라운드 종료 → 10R 누적 다득점자 결승 진출!\n\n"
                 "■ 천재적 필승 전략\n"
                 "  • 교환법칙 연쇄 독식: A×B+C=19를 찾자마자 즉시 C+A×B, B×A+C 등\n"
                 "    순서만 바꾼 파생 정답을 연속 버저로 쓸어 담아 단번에 +2~4점 독식!\n"
                 "  • 곱셈(×) 앵커링: 720가지 전체를 보지 말고 ×·÷ 칸부터 축을 잡아 역산!",
                 fnt(14), TEXT, 9)
    img.save(os.path.join(OUT_DIR, "s2_12_equation_pyramid.png"))

# ==========================================================
# S2-13: 빅 스몰 (Big or Small)
# ==========================================================
def make_s2_13():
    img, d = new_canvas("7일차 결승 1경기", "빅 스몰", "Big or Small",
                        "인원: 2명 (1:1)  |  18라운드 (대결/베팅 역할 교대)  |  개인 카드 0~10(11장) vs 딜러 카드 1~9(9장)  |  초기 10칩")
    draw_panel(d, [32, 118, 1248, 434], "1라운드 대결·베팅 이중 정산 구조 예시")
    # Dealer card
    d.rounded_rectangle([72, 186, 252, 396], radius=14, fill=(38, 32, 18), outline=GOLD, width=3)
    d.text((162, 214), "딜러 카드 (공개)", fill=GOLD, font=fnt(14, True), anchor="mm")
    d.rounded_rectangle([118, 240, 206, 344], radius=10, fill=(242,244,250), outline=GOLD, width=2)
    d.text((162, 292), "4", fill=DARK_TEXT, font=fnt(40, True), anchor="mm")
    d.text((162, 370), "1~9 덱 중 1장", fill=MUTED, font=fnt(12), anchor="mm")

    d.text((294, 290), "VS", fill=CRIMSON, font=fnt(28, True), anchor="mm")

    # Contester card
    d.rounded_rectangle([336, 186, 616, 396], radius=14, fill=PANEL2, outline=BLUE, width=3)
    d.text((476, 214), "대결 플레이어 A (비공개 제출)", fill=BLUE, font=fnt(14, True), anchor="mm")
    d.rounded_rectangle([432, 240, 520, 344], radius=10, fill=BLUE, outline=TEXT, width=2)
    d.text((476, 292), "9", fill=TEXT, font=fnt(40, True), anchor="mm")
    d.text((476, 370), "9 > 4 → 차이만큼 +5칩 획득!", fill=EMERALD, font=fnt(14, True), anchor="mm")

    draw_arrow(d, 626, 290, 686, 290, fill=GOLD, width=4, head=10)

    # Bettor
    d.rounded_rectangle([698, 186, 1216, 396], radius=14, fill=PANEL2, outline=EMERALD, width=3)
    d.text((957, 214), "베팅 플레이어 B (대소 예측 + 자유 베팅)", fill=EMERALD, font=fnt(15, True), anchor="mm")
    d.rounded_rectangle([730, 244, 940, 316], radius=10, fill=(22, 54, 38), outline=EMERALD, width=2)
    d.text((835, 268), "선언: BIG (크다)", fill=EMERALD, font=fnt(16, True), anchor="mm")
    d.text((835, 296), "베팅액: 4칩 (0~올인 자유)", fill=TEXT, font=fnt(13), anchor="mm")
    d.rounded_rectangle([962, 244, 1188, 316], radius=10, fill=(44, 36, 18), outline=GOLD, width=2)
    d.text((1075, 268), "적중 시: 2배 반환 (+4칩)", fill=GOLD, font=fnt(14, True), anchor="mm")
    d.text((1075, 296), "실패: 몰수 / 무승부: 환불", fill=MUTED, font=fnt(12), anchor="mm")
    d.text((957, 360), "★ 함정 역심리: 딜러 카드 '3'일 때 A가 일부러 '0'을 내면 BIG 올인한 B 즉사!", fill=CRIMSON, font=fnt(13, True), anchor="mm")

    draw_panel(d, [32, 454, 1248, 706], "승리 조건 · 카드 카운팅 · 결승 심리전 전략")
    draw_wrapped(d, 56, 512, 1170,
                 "• 게임 구조: 각자 0~10 카드 11장 + 초기 칩 10개 시작. 매 라운드 '대결'과 '베팅' 역할을 교대하며 총 18라운드 진행 (각 9회씩).\n"
                 "• 승리 조건: 18라운드 종료 시 칩이 더 많은 쪽 승리! 단, 진행 중 상대 칩을 0개로 만들면 즉시 KO 승리!\n"
                 "• 완벽한 카드 카운팅: 11장 중 9장만 사용하므로(2장 남음), 후반부(14~18R)에는 상대 남은 카드 3~4장을 완벽히 좁혀낼 수 있음.\n"
                 "• 필승 전략: 대결 플레이어일 때 딜러 카드가 극단값(1~2 또는 8~9)이면 상대가 대형 베팅을 걸 확률이 높음 → '0'이나 '10' 트랩 투하!",
                 fnt(14), TEXT, 10)
    img.save(os.path.join(OUT_DIR, "s2_13_big_small.png"))

# ==========================================================
# S2-14: 바그찰 (Bagh-Chal)
# ==========================================================
def make_s2_14():
    img, d = new_canvas("7일차 결승 2경기", "바그찰 (더블 보드)", "Bagh-Chal",
                        "인원: 2명 (1:1)  |  5×5 보드 2개 동시 진행 (호랑이 4 vs 염소 20 교차 역할)  |  호랑이 5포획 승 / 염소 호랑이 봉쇄 승")
    draw_panel(d, [32, 118, 592, 706], "5×5 바그찰 보드판 (초기 배치 & 호랑이 점프 포획)")
    gx0, gy0, step = 92, 196, 104
    bw = step * 4
    # Horizontal & Vertical lines
    for i in range(5):
        d.line([gx0 + i * step, gy0, gx0 + i * step, gy0 + bw], fill=GOLD_DIM, width=2)
        d.line([gx0, gy0 + i * step, gx0 + bw, gy0 + i * step], fill=GOLD_DIM, width=2)
    # Bagh-Chal exact diagonal lines (even parity sum connections)
    d.line([gx0, gy0, gx0 + bw, gy0 + bw], fill=GOLD_DIM, width=2)
    d.line([gx0 + bw, gy0, gx0, gy0 + bw], fill=GOLD_DIM, width=2)
    d.line([gx0 + 2 * step, gy0, gx0, gy0 + 2 * step], fill=GOLD_DIM, width=2)
    d.line([gx0 + 2 * step, gy0, gx0 + bw, gy0 + 2 * step], fill=GOLD_DIM, width=2)
    d.line([gx0, gy0 + 2 * step, gx0 + 2 * step, gy0 + bw], fill=GOLD_DIM, width=2)
    d.line([gx0 + bw, gy0 + 2 * step, gx0 + 2 * step, gy0 + bw], fill=GOLD_DIM, width=2)
    # Nodes
    for r in range(5):
        for c in range(5):
            px, py = gx0 + c * step, gy0 + r * step
            d.ellipse([px - 7, py - 7, px + 7, py + 7], fill=PANEL2, outline=GOLD, width=2)
    # Tigers at corners + sample jump
    tigers = [(0,0), (0,4), (4,0), (2,2)]
    goats = [(0,2), (1,2), (2,3), (3,3), (4,2), (3,1)]
    for r, c in tigers:
        px, py = gx0 + c * step, gy0 + r * step
        d.ellipse([px - 22, py - 22, px + 22, py + 22], fill=CRIMSON, outline=GOLD, width=3)
        d.text((px, py), "호", fill=TEXT, font=fnt(16, True), anchor="mm")
    for r, c in goats:
        px, py = gx0 + c * step, gy0 + r * step
        d.ellipse([px - 18, py - 18, px + 18, py + 18], fill=EMERALD, outline=TEXT, width=2)
        d.text((px, py), "염", fill=DARK_TEXT, font=fnt(14, True), anchor="mm")
    # Jump capture arrow (2,2) -> (2,4) jumping over goat (2,3)
    draw_arrow(d, gx0 + 2 * step + 22, gy0 + 2 * step, gx0 + 4 * step - 12, gy0 + 2 * step, fill=AMBER, width=4, head=10)
    d.text((312, 650), "점프 포획: 인접 염소 너머 빈칸으로 직선/대각선 점프 시 염소 제거!", fill=AMBER, font=fnt(13, True), anchor="mm")
    d.text((312, 676), "외곽 변의 염소는 뒤 칸이 없어 안전! (2중 지지 벽 구축이 염소 정석)", fill=EMERALD, font=fnt(12), anchor="mm")

    draw_panel(d, [616, 118, 1248, 396], "시즌 2 결승 특수 포맷: 더블 보드 동시 진행")
    d.rounded_rectangle([644, 178, 916, 306], radius=12, fill=PANEL2, outline=BLUE, width=2)
    d.text((780, 204), "보드 A", fill=GOLD, font=fnt(16, True), anchor="mm")
    d.text((780, 238), "플레이어 1 = 염소 (선공)", fill=EMERALD, font=fnt(14, True), anchor="mm")
    d.text((780, 268), "플레이어 2 = 호랑이", fill=CRIMSON, font=fnt(14, True), anchor="mm")

    d.rounded_rectangle([948, 178, 1220, 306], radius=12, fill=PANEL2, outline=PURPLE, width=2)
    d.text((1084, 204), "보드 B (동시 진행)", fill=GOLD, font=fnt(16, True), anchor="mm")
    d.text((1084, 238), "플레이어 1 = 호랑이", fill=CRIMSON, font=fnt(14, True), anchor="mm")
    d.text((1084, 268), "플레이어 2 = 염소 (선공)", fill=EMERALD, font=fnt(14, True), anchor="mm")
    d.text((932, 344), "2승 0패 또는 1승 1무 시 매치 승리! (1승 1패 동률 시 재경기)", fill=GOLD, font=fnt(14, True), anchor="mm")

    draw_panel(d, [616, 416, 1248, 706], "진영별 규칙 & 승리 조건")
    draw_wrapped(d, 640, 472, 586,
                 "■ 염소 (20마리 · 선공) — 승리 조건: 호랑이 4마리 전원 이동 불가(완전 봉쇄)!\n"
                 "  • 1단계(배치): 초반 20수는 빈 점에 염소 1마리씩 배치 (다 놓기 전 이동 불가!)\n"
                 "  • 2단계(이동): 20마리 배치 완료 후 선을 따라 인접 빈 점으로 1칸 이동.\n\n"
                 "■ 호랑이 (4마리 · 4모서리 시작) — 승리 조건: 염소 5마리 포획!\n"
                 "  • 1칸 이동 OR 인접 염소 뛰어넘어 빈 점 착지(1턴 1마리 포획, 연속 점프 불가).\n"
                 "  • 핵심 전략: 8방향이 열린 중앙 교차점(3,3) 장악 후 동시 위협 포크(Fork) 형성!",
                 fnt(13), TEXT, 9)
    img.save(os.path.join(OUT_DIR, "s2_14_bagh_chal.png"))

# ==========================================================
# S2-15: 질문과 진실 (Question and Truth)
# ==========================================================
def make_s2_15():
    img, d = new_canvas("7일차 결승 3경기", "질문과 진실", "Question and Truth",
                        "인원: 2명 (최종 결정전)  |  52장 중 8장 문양별 오름차순 배치  |  토큰 10개 입찰(+2 지급 · 5개 이하 경고등)")
    draw_panel(d, [32, 118, 1248, 392], "핵심 정렬 규칙: 1~8번 카드 배치 (같은 문양끼리만 왼쪽→오른쪽 오름차순!)")
    cards = [("1번","♠2",BLUE), ("2번","♥4",CRIMSON), ("3번","♠5",BLUE), ("4번","♦3",AMBER),
             ("5번","♣10",EMERALD), ("6번","♠9",BLUE), ("7번","♦7",AMBER), ("8번","♥K(13)",CRIMSON)]
    cx = 62
    for pos, val, col in cards:
        d.rounded_rectangle([cx, 180, cx + 132, 314], radius=12, fill=PANEL2, outline=col, width=3)
        d.text((cx + 66, 206), pos, fill=MUTED, font=fnt(13, True), anchor="mm")
        d.text((cx + 66, 256), val, fill=col, font=fnt(24, True), anchor="mm")
        cx += 146
    d.text((640, 348), "검증:  ♠(2 < 5 < 9) OK!   |   ♥(4 < 13) OK!   |   ♦(3 < 7) OK!   |   ♣(10) OK!   (A=1, J=11, Q=12, K=13)",
           fill=EMERALD, font=fnt(14, True), anchor="mm")

    draw_panel(d, [32, 412, 632, 706], "토큰 입찰 경제학 & 경고등(5개 이하) 심리 장치")
    draw_wrapped(d, 56, 468, 556,
                 "• 초기 토큰: 양측 10개 시작 (제한시간 30초 내 0~전액 비공개 동시 입찰).\n"
                 "• 소모 & 충전: 승패 무관 제출 토큰 소모 → 직후 양측 기본 토큰 +2개 지급!\n"
                 "• 동점 시: 토큰 회수 +2개 지급 후 즉시 재입찰!\n"
                 "• ★ 경고등 시스템:\n"
                 "  보유 토큰이 5개 이하로 떨어지면 상대에게 보이는 '경고등 ON'!\n"
                 "  → 상대 경고등이 켜지면 내가 정확히 '6개'를 걸어 100% 입찰 승리 가능!",
                 fnt(14), TEXT, 9)

    draw_panel(d, [656, 412, 1248, 706], "입찰 승자의 2가지 행동권 (질문 vs 진실)")
    d.rounded_rectangle([680, 468, 1224, 564], radius=10, fill=PANEL2, outline=BLUE, width=2)
    d.text((700, 492), "① 질문하기 (Question)", fill=BLUE, font=fnt(16, True), anchor="lm")
    draw_wrapped(d, 700, 514, 510, "특정 문양 위치, 구간 합, 숫자 존재 여부 등을 질문 (중복 질문 허용) → 상대는 반드시 진실만 답변!", fnt(13), TEXT, 5)
    d.rounded_rectangle([680, 580, 1224, 682], radius=10, fill=(22, 50, 38), outline=GOLD, width=2)
    d.text((700, 604), "② 진실 선언하기 (Truth — 정답 도전)", fill=GOLD, font=fnt(16, True), anchor="lm")
    draw_wrapped(d, 700, 626, 510, "상대 1~8번 카드의 문양+숫자 8장을 모두 정확히 선언 → 완벽 일치 시 즉시 최종 우승! (오답 시 큰 페널티)", fnt(13), TEXT, 5)
    img.save(os.path.join(OUT_DIR, "s2_15_question_and_truth.png"))

if __name__ == "__main__":
    funcs = [make_s2_h1, make_s2_h2, make_s2_01, make_s2_02, make_s2_03, make_s2_04,
             make_s2_05, make_s2_06, make_s2_07, make_s2_08, make_s2_09, make_s2_10,
             make_s2_11, make_s2_12, make_s2_13, make_s2_14, make_s2_15]
    for fn in funcs:
        fn()
    print(f"Generated {len(funcs)} Season 2 diagrams in {OUT_DIR}")
