# -*- coding: utf-8 -*-
"""
Devil's Plan Season 3: Dead Again (27 Games/Minigames/Exile/Finals) Visual Rulebook Diagram Generator
Generates crisp 1280x760 dark-luxury Korean rule diagrams for every Season 3 game.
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
    d.line([0, 98, W, 98], fill=PURPLE, width=2)
    d.rounded_rectangle([32, 22, 178, 52], radius=8, fill=PURPLE)
    d.text((105, 37), "SEASON 3", fill=TEXT, font=fnt(15, True), anchor="mm")
    bcol = GOLD if "결승" in match_tag else (AMBER if "유배" in match_tag or "히든" in match_tag else (CRIMSON if "감옥" in match_tag else (CYAN if "미니" in match_tag else BLUE)))
    d.rounded_rectangle([190, 22, 382, 52], radius=8, fill=bcol)
    d.text((286, 37), match_tag, fill=DARK_TEXT if bcol in (GOLD, AMBER, CYAN) else TEXT, font=fnt(15, True), anchor="mm")
    d.text((402, 36), f"{title_kr}  ", fill=TEXT, font=fnt(26, True), anchor="lm")
    tw = d.textlength(f"{title_kr}  ", font=fnt(26, True))
    d.text((402 + tw, 40), title_en, fill=GOLD, font=fnt(17, False), anchor="lm")
    d.text((34, 76), meta_line, fill=MUTED, font=fnt(15, False), anchor="lm")
    d.line([32, H - 36, W - 32, H - 36], fill=BORDER, width=1)
    d.text((34, H - 18), "DEVIL'S PLAN VISUAL RULEBOOK  |  안드로이드 멀티플레이어 게임 기획·설계용 도식", fill=MUTED, font=fnt(13), anchor="lm")
    d.text((W - 34, H - 18), "SEASON 3: DEAD AGAIN (2026)", fill=PURPLE, font=fnt(13, True), anchor="rm")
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
# S3-01: 양자택일 (Either Or)
# ==========================================================
def make_s3_01():
    img, d = new_canvas("1일차 메인 매치", "양자택일", "Either Or",
                        "인원: 16명 (역대 최다)  |  10개 선택 + 4개 미니게임 = 14단계 순차 비공개  |  1~6위 생활동 · 7~14위 감옥동 · 15~16위 탈락")
    draw_panel(d, [32, 118, 1248, 412], "총 14단계 순차 공개 타임라인 (선택 10회 + 미니게임 4회)")
    timeline = [
        ("선택1", BLUE), ("미니1\n큐브세기", CYAN), ("선택2", BLUE), ("선택3", BLUE), ("미니2\n네모세기", CYAN),
        ("선택4\n공공vs개인", GOLD), ("선택5~8", BLUE), ("미니3\n잔디깔기", CYAN), ("선택9", BLUE), ("미니4\n기억포커", CYAN), ("선택10\n최종", CRIMSON)
    ]
    tx = 54
    for i, (lbl, col) in enumerate(timeline):
        bw = 96 if "\n" in lbl else 78
        d.rounded_rectangle([tx, 184, tx + bw, 286], radius=10, fill=PANEL2, outline=col, width=2)
        d.text((tx + bw / 2, 235), lbl, fill=col if col != BLUE else TEXT, font=fnt(13, True), anchor="mm")
        if i < len(timeline) - 1:
            draw_arrow(d, tx + bw + 2, 235, tx + bw + 14, 235, fill=GOLD_DIM, width=2, head=5)
        tx += bw + 16
    # Dilemma callout
    d.rounded_rectangle([54, 308, 1226, 392], radius=10, fill=(38, 30, 18), outline=GOLD, width=2)
    d.text((640, 334), "대표 딜레마 [선택 4]:  공공의 이익 (9명+ 선택 시 상금의 징표 +1억 원)  VS  개인의 이익 (본인 승점 +5점)", fill=GOLD, font=fnt(15, True), anchor="mm")
    d.text((640, 366), "단말기 비공개 입력 → 매 단계마다 16명 전원 누적 승점이 중앙 전광판에 실시간 공개되어 즉각 배신자 색출!", fill=TEXT, font=fnt(13), anchor="mm")

    draw_panel(d, [32, 434, 632, 706], "순위 커트라인 & 시즌 3 신규 시스템 연동")
    cuts = [("1위", "생활동 + 연맹의 징표 (감옥동 1명 구제권!)", GOLD),
            ("2~6위", "생활동 입소 (안전 생존)", EMERALD),
            ("7~14위", "감옥동 이동 → 1일차 감옥 매치(무거운 13) 출전", AMBER),
            ("15~16위", "즉시 탈락 → 빨간 문 선택 시 '유배지' 입장!", CRIMSON)]
    cy = 490
    for rk, desc, col in cuts:
        d.rounded_rectangle([54, cy, 610, cy + 44], radius=8, fill=PANEL2, outline=col, width=2)
        d.text((74, cy + 22), rk, fill=col, font=fnt(15, True), anchor="lm")
        d.text((166, cy + 22), desc, fill=TEXT, font=fnt(13), anchor="lm")
        cy += 52

    draw_panel(d, [656, 434, 1248, 706], "안드로이드 멀티 구현 핵심 & 전략")
    draw_wrapped(d, 680, 492, 546,
                 "• 사전 비공개 구조: 다음 선택지가 무엇인지 모르므로 실시간 순위표를 보고\n"
                 "  '6위 이내 안착'과 '15~16위 탈락선 회피' 경계선을 끊임없이 조절해야 함.\n"
                 "• 미니게임 연동: 각 미니게임 전 '참여/배율/포지션'을 양자택일로 베팅해\n"
                 "  자신의 강점(공간·수리·암기)에 승부수를 던지는 구조.\n"
                 "• 모바일 적용 팁: 16인 파티 모드/시즌 옴니버스 라운드 엔진의 완벽한 템플릿!",
                 fnt(14), TEXT, 9)
    img.save(os.path.join(OUT_DIR, "s3_01_either_or.png"))

# ==========================================================
# S3-01-1: 큐브 세기 (Count the Cubes)
# ==========================================================
def make_s3_01_1():
    img, d = new_canvas("1일차 미니게임 1", "큐브 세기", "Count the Cubes",
                        "인원: 16명  |  입체 적층 정육면체 총개수 카운팅  |  선착순 정답 승점  |  오답 시 20초 재제출 쿨타임!")
    draw_panel(d, [32, 118, 636, 706], "입체 큐브 적층 예시 & '기둥별 높이 합산법' 파훼")
    # Draw isometric-like height map (4x4 base with heights)
    heights = [[3,2,1,0],[2,2,1,1],[1,1,1,0],[1,0,0,0]]
    gx0, gy0, cs = 96, 200, 96
    for r in range(4):
        for c in range(4):
            h = heights[r][c]
            x, y = gx0 + c * cs, gy0 + r * cs
            fc = (46, 38, 18) if h == 3 else ((24, 52, 82) if h == 2 else ((24, 62, 48) if h == 1 else PANEL))
            oc = GOLD if h == 3 else (BLUE if h == 2 else (EMERALD if h == 1 else BORDER))
            d.rounded_rectangle([x, y, x + cs - 8, y + cs - 8], radius=10, fill=fc, outline=oc, width=2)
            d.text((x + cs // 2 - 4, y + 32), f"{h}층" if h > 0 else "-", fill=oc if h > 0 else MUTED, font=fnt(22, True), anchor="mm")
            if h > 0:
                d.text((x + cs // 2 - 4, y + 66), f"(+{h})", fill=TEXT, font=fnt(13), anchor="mm")
    d.rounded_rectangle([72, 600, 596, 682], radius=10, fill=PANEL2, outline=GOLD, width=2)
    d.text((334, 626), "기둥별 높이 합산 = (3+2+1) + (2+2+1+1) + (1+1+1) + (1) = 총 16개!", fill=GOLD, font=fnt(14, True), anchor="mm")
    d.text((334, 656), "눈에 보이지 않는 뒤쪽·아래쪽 지지 큐브를 절대 놓치지 않는 정석 해법!", fill=TEXT, font=fnt(12), anchor="mm")

    draw_panel(d, [660, 118, 1248, 706], "진행 규칙 & 20초 쿨타임 리스크")
    draw_wrapped(d, 684, 180, 540,
                 "■ 규칙 요약\n"
                 "  • 화면에 3D로 무작위 쌓인 정육면체(큐브) 덩어리가 공개됨.\n"
                 "  • 공중에 떠 있는 큐브는 없으므로, 위층 큐브 아래에는 반드시 지지 큐브 존재.\n"
                 "  • 개인 단말기에 정확한 총개수를 입력해 선착순으로 승점 획득.\n\n"
                 "■ 핵심 페널티: 오답 20초 쿨타임!\n"
                 "  • 급하게 찍어서 1개라도 틀리면 20초 동안 입력창이 잠겨 치명적 손실!\n"
                 "  • 5초 더 투자해 '층별 단면(1층+2층+3층)'과 '기둥별 높이' 2가지 방식으로\n"
                 "    이중 검산 후 단 한 번에 정답을 제출하는 것이 최고 승률 전략.",
                 fnt(14), TEXT, 10)
    img.save(os.path.join(OUT_DIR, "s3_01_1_count_cubes.png"))

# ==========================================================
# S3-01-2: 네모 세기 (Count the Rectangles / Sum Box)
# ==========================================================
def make_s3_01_2():
    img, d = new_canvas("1일차 미니게임 2", "네모 세기", "Count the Rectangles (Sum Box)",
                        "인원: 16명  |  숫자+빈칸(0) 격자판에서 내부 합 = 타깃 넘버인 모든 직사각형 개수 카운팅")
    draw_panel(d, [32, 118, 636, 706], "빈칸(=0) 확장 곱셈 원리 예시 (타깃 넘버 = 5)")
    grid = [[0, 2, 3, 0], [0, 0, 5, 0], [1, 4, 0, 0], [0, 0, 0, 5]]
    gx0, gy0, cs = 112, 190, 96
    for r in range(4):
        for c in range(4):
            x, y = gx0 + c * cs, gy0 + r * cs
            v = grid[r][c]
            d.rectangle([x, y, x + cs - 4, y + cs - 4], fill=PANEL2 if v > 0 else (20, 24, 34), outline=BORDER, width=2)
            d.text((x + cs // 2 - 2, y + cs // 2 - 2), str(v) if v > 0 else "빈(0)", fill=GOLD if v > 0 else MUTED, font=fnt(24 if v > 0 else 15, True), anchor="mm")
    # Highlight 4 expanded rectangles on row 0 around (2,3)
    d.rectangle([gx0 + 1 * cs - 3, gy0 - 3, gx0 + 3 * cs + 1, gy0 + cs + 1], outline=EMERALD, width=4)
    d.rectangle([gx0 - 7, gy0 - 7, gx0 + 4 * cs + 5, gy0 + cs + 5], outline=CYAN, width=3)
    d.rounded_rectangle([66, 594, 602, 684], radius=10, fill=PANEL2, outline=CYAN, width=2)
    d.text((334, 620), "1행 [0, 2, 3, 0] → 핵심 Seed (2,3) 합=5 하나에서 4개 네모 파생!", fill=CYAN, font=fnt(14, True), anchor="mm")
    d.text((334, 650), "(2,3) · (0,2,3) · (2,3,0) · (0,2,3,0) = (좌0개수+1)×(우0개수+1) = 2×2 = 4개!", fill=GOLD, font=fnt(13, True), anchor="mm")

    draw_panel(d, [660, 118, 1248, 706], "세부 규칙 & 체계적 무오류 카운팅 공식")
    draw_wrapped(d, 684, 180, 540,
                 "■ 세부 판정 규칙\n"
                 "  • 1×1 정사각형, 큰 정사각형, 가로·세로 직사각형 모두 '네모'에 포함.\n"
                 "  • 빈칸은 숫자 '0'으로 계산 (합에 영향을 주지 않으므로 경계 확장 가능!).\n"
                 "  • 영역이 일부 겹치더라도 경계 좌표가 다르면 서로 다른 네모로 개별 카운트.\n\n"
                 "■ 필승 파훼법: Seed + 0 확장 곱셈법\n"
                 "  1. 먼저 빈칸(0)을 제외하고 합이 타깃 넘버가 되는 최소 양수 직사각형(Seed)\n"
                 "     조합들을 크기순(1×1 → 1×2 → 2×2…)으로 빠짐없이 리스트업!\n"
                 "  2. 각 Seed마다 상·하·좌·우로 연속된 빈칸(0)이 몇 줄인지 세어\n"
                 "     경우의 수를 곱셈으로 산출하면 눈으로 세는 것보다 5배 빠르고 0오차!",
                 fnt(14), TEXT, 10)
    img.save(os.path.join(OUT_DIR, "s3_01_2_count_rectangles.png"))

# ==========================================================
# S3-01-3: 잔디 깔기 (Lay the Grass - S3 Minigame)
# ==========================================================
def make_s3_01_3():
    img, d = new_canvas("1일차 미니게임 3", "잔디 깔기", "Lay the Grass",
                        "인원: 16명  |  114칸 공원 판 · 7종 폴리오미노(3·4·6·7·9·11·13)  |  작은 타일부터 선배치! (회전O·뒤집기X)")
    draw_panel(d, [32, 118, 660, 706], "7종 타일 (번호 = 칸 수 = 승점) & 배치 순서 역전 딜레마")
    tiles = [(3, EMERALD, "1순위 선배치"), (4, EMERALD, "안정 확보"), (6, BLUE, "중형 밸런스"),
             (7, BLUE, "중형 밸런스"), (9, AMBER, "고득점 도전"), (11, CRIMSON, "공간 부족 주의"), (13, CRIMSON, "최후 배치·폭사위험!")]
    ty = 176
    for sz, col, note in tiles:
        d.rounded_rectangle([54, ty, 638, ty + 62], radius=10, fill=PANEL2, outline=col, width=2)
        d.rounded_rectangle([68, ty + 11, 148, ty + 51], radius=8, fill=col)
        d.text((108, ty + 31), f"{sz}번", fill=DARK_TEXT, font=fnt(18, True), anchor="mm")
        d.text((168, ty + 20), f"칸 수 {sz}칸 → 배치 성공 시 +{sz}점 (실패 시 0점!)", fill=TEXT, font=fnt(14, True), anchor="lm")
        d.text((168, ty + 43), note, fill=col, font=fnt(12, True), anchor="lm")
        ty += 72

    draw_panel(d, [684, 118, 1248, 706], "선택 순서 vs 배치 순서 치킨게임 구조")
    draw_wrapped(d, 706, 178, 520,
                 "■ 2단계 역순 진행 구조\n"
                 "  1. 타일 공개 선택: 현재 누적 승점이 '낮은' 하위권부터 원하는 타일 1종을\n"
                 "     공개 선택 (중복 선택 가능, 변경 불가).\n"
                 "  2. 타일 배치 순서: 선택한 타일 번호가 '작은' 플레이어(3→4→6→…→13)\n"
                 "     순서대로 114칸 공원 판에 배치!\n"
                 "  3. 배치 제약: 회전(90°/180°/270°)은 자유, 앞뒤 뒤집기(거울 반전)는 불가!\n"
                 "     기존 타일과 겹치거나 판 밖으로 나가면 배치 실패(0점).\n\n"
                 "■ 핵심 치킨게임 전략\n"
                 "  • 16명이 선택한 타일 칸 수 총합이 114칸을 초과하면 후반 대형 타일(11·13)\n"
                 "    선택자들은 넣을 공간이 사라져 전원 0점 폭사!\n"
                 "  • 앞선 선택자들의 칸 수 합계를 실시간 암산해 114칸 여유 면적을 계산하고,\n"
                 "    중형 타일(6~9)로 선배치해 경쟁자의 대형 타일 공간을 쪼개는 견제가 핵심!",
                 fnt(14), TEXT, 9)
    img.save(os.path.join(OUT_DIR, "s3_01_3_lay_the_grass.png"))

# ==========================================================
# S3-01-4: 기억 포커 (Memory Poker)
# ==========================================================
def make_s3_01_4():
    img, d = new_canvas("1일차 미니게임 4", "기억 포커", "Memory Poker",
                        "인원: 1:1 / 전원  |  4×4 카드 16장 20초 암기 + 중앙 공유 카드 3장  |  2장 선택해 최고 5장 포커 족보 대결")
    draw_panel(d, [32, 118, 600, 706], "4×4 트럼프 카드 16장 (20초 공개 후 전원 뒤집기!)")
    deck16 = ["♠A","♥7","♦K","♣10", "♦2","♠Q","♣4","♥9", "♠K","♣8","♥J","♦5", "♣A","♠9","♦10","♥3"]
    picks = {5, 8} # ♠Q, ♠K
    gx0, gy0, cw, ch = 84, 180, 108, 118
    for i, cstr in enumerate(deck16):
        r, c = divmod(i, 4)
        x, y = gx0 + c * (cw + 12), gy0 + r * (ch + 10)
        is_red = ("♥" in cstr or "♦" in cstr)
        picked = i in picks
        d.rounded_rectangle([x, y, x + cw, y + ch], radius=10, fill=(46, 38, 18) if picked else (240, 242, 248), outline=GOLD if picked else BORDER, width=4 if picked else 2)
        d.text((x + cw / 2, y + ch / 2 - 6), cstr, fill=GOLD if picked else (CRIMSON if is_red else DARK_TEXT), font=fnt(24, True), anchor="mm")
        if picked:
            d.text((x + cw / 2, y + ch - 18), "마커 선택!", fill=EMERALD, font=fnt(11, True), anchor="mm")
    d.text((316, 686), "20초 후 뒷면 전환 → 기억으로 2장 마커 배치 → 중앙 공유 3장과 합쳐 5장 족보!", fill=GOLD, font=fnt(12, True), anchor="mm")

    draw_panel(d, [624, 118, 1248, 376], "중앙 공유 카드 3장 공개 & 5장 족보 완성 예시")
    comm = ["♠10", "♠J", "♦10"]
    for i, cstr in enumerate(comm):
        bx = 736 + i * 140
        d.rounded_rectangle([bx, 180, bx + 116, 304], radius=12, fill=(242, 244, 250), outline=CYAN, width=3)
        d.text((bx + 58, 242), cstr, fill=CRIMSON if "♦" in cstr else DARK_TEXT, font=fnt(28, True), anchor="mm")
    d.text((936, 336), "공유 [♠10, ♠J, ♦10] + 기억 선택 [♠Q, ♠K] → ♠10-J-Q-K + ♠A면 로티플!", fill=EMERALD, font=fnt(14, True), anchor="mm")

    draw_panel(d, [624, 396, 1248, 706], "진행 절차 & 20초 청킹(Chunking) 암기 전략")
    draw_wrapped(d, 648, 454, 578,
                 "1. 4×4 배열의 16장 카드가 앞면으로 20초간 공개됨.\n"
                 "2. 20초 후 모든 카드가 뒷면으로 뒤집히고, 중앙에 공유 카드 3장 공개.\n"
                 "3. 플레이어가 뒤집힌 16장 중 2장을 골라 마커를 올려놓고 공개 →\n"
                 "   표준 포커 족보(로티플 > 스티플 > 포카드 > 풀하우스 > 플러시 > 스트레이트…)\n"
                 "   비교로 승자 결정!\n\n"
                 "★ 20초 필승 암기법: 16장을 다 외우려 하지 말고, ① 같은 문양 3장 이상 몰린\n"
                 "   '플러시 클러스터'와 ② 같은 숫자 쌍('트리플/포카드 후보') + A·K·Q 위치만\n"
                 "   집중 청킹하면 어떤 공유 카드가 나와도 고족보를 즉시 조합 가능!",
                 fnt(13), TEXT, 9)
    img.save(os.path.join(OUT_DIR, "s3_01_4_memory_poker.png"))

# ==========================================================
# S3-02: 무거운 13 (Heavy 13)
# ==========================================================
def make_s3_02():
    img, d = new_canvas("1일차 감옥 매치", "무거운 13", "Heavy 13",
                        "인원: 7명 (감옥동)  |  바위 카드 0~6 + 칩 7개(레인보우 1 포함)  |  14라운드(7R 리필)  |  받침대 합 ≥ 13 버스트 벌점!")
    draw_panel(d, [32, 118, 660, 706], "3색 공용 받침대 & '합 13 이상 버스트' 벌점 계산 예시")
    stands = [
        ("빨강 받침대", CRIMSON, [3, 4, 2, 1], "+4 올리면 합 14 → 버스트!!"),
        ("초록 받침대", EMERALD, [5, 2], "현재 합 7 (여유 5)"),
        ("파랑 받침대", BLUE, [6, 5], "현재 합 11 (위험! 2만 올라가도 폭발)"),
    ]
    sx = 56
    for nm, col, rocks, note in stands:
        d.rounded_rectangle([sx, 178, sx + 186, 560], radius=12, fill=PANEL2, outline=col, width=3)
        d.text((sx + 93, 204), nm, fill=col, font=fnt(15, True), anchor="mm")
        tot = sum(rocks)
        d.text((sx + 93, 232), f"누적 합: {tot} ({len(rocks)}개)", fill=TEXT, font=fnt(14, True), anchor="mm")
        by = 474
        for rv in rocks:
            d.rounded_rectangle([sx + 36, by, sx + 150, by + 42], radius=8, fill=PANEL, outline=col, width=2)
            d.text((sx + 93, by + 21), f"바위 [{rv}]", fill=TEXT, font=fnt(15, True), anchor="mm")
            by -= 50
        d.rounded_rectangle([sx + 10, 522, sx + 176, 552], radius=6, fill=col)
        d.text((sx + 93, 537), "받침대", fill=DARK_TEXT, font=fnt(13, True), anchor="mm")
        sx += 200
    d.rounded_rectangle([56, 582, 638, 686], radius=10, fill=(52, 22, 28), outline=CRIMSON, width=2)
    draw_wrapped(d, 72, 598, 550,
                 "★ 버스트 정산 핵심 (합이 아니라 '기존 바위 개수'가 벌점!):\n"
                 "• 빨강(기존 4개, 합 10)에 바위 [4]를 올려 합 14 ≥ 13이 되면?\n"
                 "  → 방금 올린 [4] 제외, 기존 4개만큼 벌점 +4점! 방금 [4]는 새 시작 바위로 잔류!",
                 fnt(13), TEXT, 6)

    draw_panel(d, [684, 118, 1248, 706], "배치 우선순위 · 패스(Pass) · 14라운드 규칙")
    draw_wrapped(d, 708, 178, 518,
                 "■ 개인 지급품 (7라운드 종료 시 카드·칩만 리필, 받침대는 유지!)\n"
                 "  • 바위 카드 7장: 0, 1, 2, 3, 4, 5, 6\n"
                 "  • 색깔 칩 7개: 빨강 2, 초록 2, 파랑 2, 레인보우 칩 1개\n\n"
                 "■ 라운드 배치 순서 (동시 제출 → 공개)\n"
                 "  1순위: 레인보우 칩 제출자 (3개 받침대 중 원하는 곳 자유 선택!)\n"
                 "  2순위: 숫자가 큰 바위 카드 순 (6 → 5 → … → 0 / 동률 시 선 기준 시계방향)\n"
                 "  • 패스(Pass): 라운드당 1회 순서를 맨 뒤로 미루기 가능 (맨 끝 순서는 불가)\n\n"
                 "■ 종료·동점 & 전략\n"
                 "  • 14R 종료 후 누적 벌점 최다 하위 2명 탈락 (동점 시 후반에 벌점 받은 쪽 하위).\n"
                 "  • 작은 숫자(0,1,2)가 많이 쌓인 받침대가 벌점 폭탄! 큰 숫자(5,6)로 먼저 빠져나가거나\n"
                 "    레인보우 칩으로 합 12를 만들어 뒷사람을 폭사시키는 심리전이 핵심!",
                 fnt(13), TEXT, 9)
    img.save(os.path.join(OUT_DIR, "s3_02_heavy_13.png"))

# ==========================================================
# S3-03: 미스터리 거래소 (Mystery Exchange)
# ==========================================================
def make_s3_03():
    img, d = new_canvas("2일차 메인 매치", "미스터리 거래소", "Mystery Exchange",
                        "인원: 12명  |  7개 가상 주식 · 초기 10,000원(최저 100원) · 자금 10만 원 · 24라운드  |  숨겨진 주가 변동 규칙 추리")
    draw_panel(d, [32, 118, 660, 444], "7개 가상 주식 종목 (종목명에 변동 성향 말장난 힌트 내포!)")
    stocks = [("맛소금융", BLUE), ("무조건설", EMERALD), ("방어제철", CYAN), ("알트엔터", PURPLE),
              ("열림보안", AMBER), ("코요테크", GOLD), ("후자전자", CRIMSON)]
    for i, (sn, col) in enumerate(stocks):
        r, c = divmod(i, 2)
        bx, by = 56 + c * 296, 174 + r * 62
        d.rounded_rectangle([bx, by, bx + 280, by + 50], radius=8, fill=PANEL2, outline=col, width=2)
        d.text((bx + 20, by + 25), sn, fill=col, font=fnt(15, True), anchor="lm")
        d.text((bx + 264, by + 25), "초기 10,000원", fill=TEXT, font=fnt(13), anchor="rm")
    d.rounded_rectangle([352, 360, 632, 410], radius=8, fill=(38, 32, 16), outline=GOLD, width=2)
    d.text((492, 385), "최저 주가 100원 / 총 24라운드", fill=GOLD, font=fnt(13, True), anchor="mm")

    draw_panel(d, [684, 118, 1248, 444], "특수 기능: '시크릿(Secret)' & 피스 활용")
    draw_wrapped(d, 708, 178, 518,
                 "• 시크릿(Secret) — 게임 중 1인당 1회 사용:\n"
                 "  특정 종목을 지정해 '2라운드 동안 가격·거래량·보유량 비공개' 처리!\n"
                 "  → 시크릿 발동 여부 자체가 특정 종목의 숨겨진 주가 공식 트리거!\n\n"
                 "• 피스(Piece) 활용 2가지:\n"
                 "  ① 특정 종목의 숨겨진 변동 공식 힌트 열람 구매\n"
                 "  ② 추가 거래 현금으로 환전해 자금 화력전에 투입!\n\n"
                 "• 상금의 징표 미션: 최종 자산 1,000만 원 이상 달성 시 상금 +1억 원!",
                 fnt(13), TEXT, 8)

    draw_panel(d, [32, 464, 1248, 706], "24라운드 운영 흐름 & 연맹 펌핑 vs 먹튀 심리전")
    steps = ["1. 직전 R 주가·거래량 분석", "2. 소액 실험 거래로\n숨겨진 변동 공식 해독", "3. 피스 힌트 구매 &\n연맹 공동 매수 설계", "4. 시크릿 발동으로\n타 연맹 정보 차단", "5. 24R 최종 자산 정산\n(1위 징표 / 최하위 탈락)"]
    sx = 54
    for i, st in enumerate(steps):
        d.rounded_rectangle([sx, 522, sx + 216, 602], radius=10, fill=PANEL2, outline=GOLD if i in (2, 4) else BLUE, width=2)
        d.text((sx + 108, 562), st, fill=TEXT, font=fnt(13, True), anchor="mm")
        if i < 4:
            draw_arrow(d, sx + 218, 562, sx + 236, 562, fill=GOLD, width=2, head=6)
        sx += 238
    d.text((640, 656), "★ 핵심 심리전: 1,000만 원 달성을 위한 다수 연합 펌핑 vs 먼저 고점에 팔아치우는 '먹튀 배신' 사이의 신뢰 게임!",
           fill=AMBER, font=fnt(14, True), anchor="mm")
    img.save(os.path.join(OUT_DIR, "s3_03_mystery_exchange.png"))

# ==========================================================
# S3-04: 러시안 룰렛 (Russian Roulette)
# ==========================================================
def make_s3_04():
    img, d = new_canvas("2일차 감옥 매치", "러시안 룰렛", "Russian Roulette",
                        "인원: 6명 (원형 착석)  |  6약실 리볼버 (실탄 2발 · 공포탄 4발)  |  비공개 16크레딧  |  3명 0크레딧 시 즉시 격발(2명 탈락!)")
    draw_panel(d, [32, 118, 620, 706], "6약실 리볼버 실린더 & 인접 조사·회전·조작 구조")
    cx, cy, R = 326, 412, 168
    d.ellipse([cx - R - 20, cy - R - 20, cx + R + 20, cy + R + 20], fill=(28, 32, 46), outline=GOLD, width=3)
    d.ellipse([cx - 56, cy - 56, cx + 56, cy + 56], fill=PANEL, outline=BORDER, width=2)
    d.text((cx, cy - 8), "실탄 2발", fill=CRIMSON, font=fnt(15, True), anchor="mm")
    d.text((cx, cy + 14), "공포탄 4발", fill=MUTED, font=fnt(13), anchor="mm")
    chambers = [("1번·P1", True), ("2번·P2", False), ("3번·P3", False), ("4번·P4", True), ("5번·P5", False), ("6번·P6", False)]
    for i, (lbl, live) in enumerate(chambers):
        ang = -math.pi / 2 + i * (2 * math.pi / 6)
        px, py = cx + (R - 46) * math.cos(ang), cy + (R - 46) * math.sin(ang)
        d.ellipse([px - 42, py - 42, px + 42, py + 42], fill=(66, 20, 28) if live else PANEL2, outline=CRIMSON if live else BLUE, width=3)
        d.text((px, py - 8), lbl, fill=TEXT, font=fnt(13, True), anchor="mm")
        d.text((px, py + 14), "실탄(비공개)" if live else "빈 칸?", fill=CRIMSON if live else MUTED, font=fnt(11, True), anchor="mm")
    d.text((326, 654), "종료 트리거: 6명 중 '3명이 0크레딧'이 되는 즉시 현 위치대로 6약실 동시 격발!", fill=CRIMSON, font=fnt(13, True), anchor="mm")
    d.text((326, 680), "실탄 2발 피탄자 2명 즉시 탈락 → 빨간 문 선택 시 유배지 이동", fill=MUTED, font=fnt(12), anchor="mm")

    draw_panel(d, [644, 118, 1248, 706], "3계열 액션 비용 (초기 비공개 16크레딧) & 심리전")
    acts = [
        ("1. 조사 — 정보 파악 (인접 약실 2개 확인)", BLUE,
         "• 공개 조사 (1크레딧): 인접 2약실의 실탄 개수를 전원에게 공개.\n"
         "• 비공개 조사 (2크레딧): 인접 2약실의 실탄 개수를 본인만 독점 확인!"),
        ("2. 회전 — 총구 조준 변경", GOLD,
         "• 1칸 회전 (3크레딧) / 2칸 회전 (4크레딧)\n"
         "• 격발 시 각 약실이 향하는 플레이어 매핑을 회전시켜 실탄 회피 & 조준!"),
        ("3. 조작 — 탄환 위치 비밀 교환", CRIMSON,
         "• 1~3크레딧을 비밀 투입해 조작 조건을 채우면 인접 두 약실 탄환을 비밀 맞교환!\n"
         "• 실제로 바꿨는지(또는 가짜인지) 타인이 몰라 정보 오염·블러핑 유발!"),
        ("★ 핵심 생존 전략", EMERALD,
         "• 크레딧을 너무 빨리 쓰면 막판 회전 대응력을 잃고, 너무 아끼면 남들이\n"
         "  3명 0크레딧을 맞춰 게임을 끝낼 때 총구 앞에 묶임 → 종료권 타이밍 장악 필수!"),
    ]
    ay = 176
    for t, col, desc in acts:
        d.rounded_rectangle([668, ay, 1224, ay + 116], radius=10, fill=PANEL2, outline=col, width=2)
        d.text((686, ay + 22), t, fill=col, font=fnt(15, True), anchor="lm")
        draw_wrapped(d, 686, ay + 44, 518, desc, fnt(13), TEXT, 6)
        ay += 126
    img.save(os.path.join(OUT_DIR, "s3_04_russian_roulette.png"))

# ==========================================================
# S3-05: 보석 암시장 (Gem Black Market)
# ==========================================================
def make_s3_05():
    img, d = new_canvas("3일차 메인 매치", "보석 암시장", "Gem Black Market",
                        "인원: 9명  |  보석 11장 + 폭탄 2장(-6,-4)  |  최종 점수 = [내 개인 승점 × 내 마니또 개인 승점]  |  피스 경매 선공")
    draw_panel(d, [32, 118, 636, 444], "총 13장 카드 구성 (보석 11장 + 폭탄 2장)")
    gems = [("다이아몬드 (2장)", CYAN, "숫자: 5, 6 (최고 득점)"),
            ("금 (2장)", GOLD, "숫자: 4, 5"),
            ("은 (3장)", (200,208,220), "숫자: 2, 3, 3"),
            ("동 (4장)", (205,127,50), "숫자: 1, 1, 2, 2"),
            ("폭탄 카드 (2장!)", CRIMSON, "숫자: -6, -4 (보유 시 강력 감점!)")]
    gy = 174
    for nm, col, desc in gems:
        d.rounded_rectangle([54, gy, 614, gy + 44], radius=8, fill=PANEL2, outline=col, width=2)
        d.text((74, gy + 22), nm, fill=col, font=fnt(14, True), anchor="lm")
        d.text((254, gy + 22), desc, fill=TEXT, font=fnt(13), anchor="lm")
        gy += 50

    draw_panel(d, [660, 118, 1248, 444], "순환 마니또 사슬 & 충격의 곱셈 정산!")
    # Circular manitto chain A->B->C->D...
    pts = [(820, 224), (1088, 224), (1140, 344), (954, 404), (768, 344)]
    names = ["A (+6)", "B (+5)", "C (+3)", "...", "G (-4 폭탄!)"]
    for i in range(len(pts)):
        x1, y1 = pts[i]
        x2, y2 = pts[(i + 1) % len(pts)]
        draw_arrow(d, x1 + (x2-x1)*0.22, y1 + (y2-y1)*0.22, x1 + (x2-x1)*0.78, y1 + (y2-y1)*0.78, fill=GOLD, width=3, head=8)
    for (px, py), nm in zip(pts, names):
        col = CRIMSON if "-" in nm else BLUE
        d.rounded_rectangle([px - 62, py - 22, px + 62, py + 22], radius=10, fill=PANEL2, outline=col, width=2)
        d.text((px, py), nm, fill=col if "-" in nm else TEXT, font=fnt(13, True), anchor="mm")
    d.text((954, 294), "내가 누구의 마니또인지(→)만 공개!\n누가 내 마니또인지(←)는 비공개!", fill=AMBER, font=fnt(13, True), anchor="mm")

    draw_panel(d, [32, 464, 1248, 706], "진행 규칙 · 음수×음수 반전 · 동점 처리")
    draw_wrapped(d, 56, 520, 1170,
                 "• 진행 흐름: 매 라운드 비공개 피스 경매로 선공 결정 → 플레이어 간 카드 교환 또는 '비공개 구매자 칸'과 교환·확인하며\n"
                 "  구매자 칸에 놓인 보석 종류를 추리! 종료 시 구매자 칸과 일치하는 내 보석 합 + 폭탄(-6/-4) = 개인 승점.\n"
                 "• 최종 승점 = [내 개인 승점 × 내 마니또의 개인 승점]  (동점 시 곱셈 전 '개인 승점'이 높은 쪽 상위!)\n"
                 "• ★ 폭탄 반전 예시: A가 개인 승점 +6을 모았는데 내 마니또 G가 폭탄으로 -4면 A = 6 × (-4) = -24로 최하위 추락!\n"
                 "  반대로 내 마니또가 음수일 것 같으면 나도 의도적으로 음수(-4)를 만들어 (-4) × (-4) = +16 대역전 가능!",
                 fnt(14), TEXT, 10)
    img.save(os.path.join(OUT_DIR, "s3_05_gem_black_market.png"))

# ==========================================================
# S3-06: 돼지 저금통 (Piggy Bank)
# ==========================================================
def make_s3_06():
    img, d = new_canvas("3일차 감옥 매치", "돼지 저금통", "Piggy Bank",
                        "인원: 4명  |  저금통 5개 (초기 각 흑1·백1) · 메모 금지  |  1~5개 투입·선언→20초 대답→10초 의심  |  5점 선취 종료")
    draw_panel(d, [32, 118, 660, 706], "5개 저금통 × 2색(흑·백) = 10개 변수 실시간 암기 구조")
    for i in range(5):
        bx = 56 + i * 118
        d.rounded_rectangle([bx, 184, bx + 106, 332], radius=14, fill=PANEL2, outline=GOLD if i == 0 else BLUE, width=2)
        d.text((bx + 53, 210), f"저금통 #{i+1}", fill=GOLD, font=fnt(14, True), anchor="mm")
        d.ellipse([bx + 20, 232, bx + 48, 260], fill=(20, 22, 28), outline=TEXT, width=2)
        d.text((bx + 74, 246), f"흑 {1 + (i % 3)}개", fill=TEXT, font=fnt(13, True), anchor="mm")
        d.ellipse([bx + 20, 274, bx + 48, 302], fill=(242, 244, 250), outline=GOLD, width=2)
        d.text((bx + 74, 288), f"백 {1 + ((i+1) % 2)}개", fill=TEXT, font=fnt(13, True), anchor="mm")
    # Flow diagram
    flow = [("① 아래칸 저금통에\n흑·백 합 1~5개 투입\n(사실대로 공개 선언)", BLUE),
            ("② 원하는 타인 위칸 전달\n→ 상대 기존 위칸이\n아래칸으로 내려옴", CYAN),
            ("③ 받은 사람 20초 대답\n'지정색(흑↔백 교대)'\n총 개수 암산 답변", GOLD),
            ("④ 타인 3명 10초 의심\n틀림: 답자-1 / 의심+1\n맞음: 의심자-1", CRIMSON)]
    fx = 54
    for i, (txt, col) in enumerate(flow):
        d.rounded_rectangle([fx, 368, fx + 138, 520], radius=10, fill=PANEL2, outline=col, width=2)
        d.text((fx + 69, 444), txt, fill=TEXT, font=fnt(12, True), anchor="mm")
        if i < 3:
            draw_arrow(d, fx + 140, 444, fx + 150, 444, fill=GOLD, width=2, head=5)
        fx += 150
    d.rounded_rectangle([54, 548, 638, 682], radius=10, fill=(38, 32, 18), outline=AMBER, width=2)
    draw_wrapped(d, 72, 566, 550,
                 "★ 특수 역전 장치 — 리셋(Reset) & 도전(Challenge):\n"
                 "• 4명 중 3명이 '리셋' 선택 → 모든 저금통이 초기 상태(흑1·백1)로 리셋!\n"
                 "• 이때 리셋을 거부한 남은 1명에게 전체 저금통 상태를 맞히는 '도전' 기회 부여!\n"
                 "  → 성공 시 대폭 가점(+3점)으로 일발 역전! / 실패 시 감점(-2점)!",
                 fnt(13), TEXT, 7)

    draw_panel(d, [684, 118, 1248, 706], "진행 예시 & 기억 과부하 공격 전략")
    draw_wrapped(d, 708, 180, 518,
                 "■ 실전 1~2턴 예시\n"
                 "  • 1번 저금통(초기 흑1·백1)에 A가 '흑 3, 백 1 넣습니다' 선언 후 B에게 전달\n"
                 "    → 1번 누적 상태: [흑 4, 백 2].\n"
                 "  • 이번 턴 지정 색이 '흑'이므로 B가 20초 안에 '4개'라고 정확히 대답.\n"
                 "  • 3턴 뒤 기억이 꼬인 C가 1번을 받고 '흑 6개'라 오답을 말하자,\n"
                 "    A가 10초 내 의심 버저 → 저금통 개봉 확인! A(+1점), C(-1점), 1번 교체!\n\n"
                 "■ 필승 심리전 포인트\n"
                 "  1. 기억 과부하 공격: '흑 2 + 백 3'처럼 애매한 합을 연속으로 한 표적에게\n"
                 "     집중 패스해 암산 실수를 유발!\n"
                 "  2. 의심 발동 후 교체 관리: 의심으로 개봉된 저금통은 새 통(흑1·백1)으로\n"
                 "     바뀌므로 즉시 기억 슬롯을 1·1로 초기화!\n"
                 "  3. 선두는 리셋으로 판 정화, 꼴찌는 10개 완벽 암기 후 '도전(+3점)' 노리기!",
                 fnt(13), TEXT, 9)
    img.save(os.path.join(OUT_DIR, "s3_06_piggy_bank.png"))

# ==========================================================
# S3-07: 경매 빙고 (Auction Bingo)
# ==========================================================
def make_s3_07():
    img, d = new_canvas("4일차 메인 매치", "경매 빙고", "Auction Bingo",
                        "인원: 7명  |  3×3 빙고판 · 7라운드 올페이 비밀 경매 · 30원 비분할 코인  |  도형 선택 인원수 = 낙찰 수량!")
    draw_panel(d, [32, 118, 560, 706], "3×3 공용 빙고판 & 비분할 코인 30원 (10개)")
    shapes = [["●","▲","★"], ["★","●","▲"], ["▲","★","●"]]
    cols = {"●":BLUE, "▲":EMERALD, "★":GOLD}
    gx0, gy0, cs = 112, 178, 108
    for r in range(3):
        for c in range(3):
            x, y = gx0 + c * cs, gy0 + r * cs
            sh = shapes[r][c]
            filled = (r == 0) or (c == 0)
            d.rounded_rectangle([x, y, x + cs - 8, y + cs - 8], radius=12, fill=(38, 34, 18) if filled else PANEL2, outline=cols[sh], width=3 if filled else 2)
            d.text((x + cs // 2 - 4, y + cs // 2 - 4), sh, fill=cols[sh], font=fnt(40, True), anchor="mm")
    # Highlight bingo lines
    d.line([gx0, gy0 + 50, gx0 + 3 * cs - 8, gy0 + 50], fill=GOLD, width=5)
    # Coins display
    d.text((296, 526), "개인 보유 코인 30원 (거스름돈·쪼개기 절대 불가!)", fill=CRIMSON, font=fnt(14, True), anchor="mm")
    coins = ["1원×3", "2원×3", "3원×2", "5원×1", "10원×1"]
    cx = 56
    for cn in coins:
        d.rounded_rectangle([cx, 550, cx + 90, 600], radius=10, fill=PANEL2, outline=GOLD, width=2)
        d.text((cx + 45, 575), cn, fill=GOLD, font=fnt(14, True), anchor="mm")
        cx += 96
    d.text((296, 636), "피스 1개 = 코인 1원 추가 투입 가능  |  9칸 전체 완성 시 피스 +4개 보상!", fill=EMERALD, font=fnt(13, True), anchor="mm")
    d.text((296, 668), "※ 매 라운드 최소 1원 미입찰·코인 고갈 시 즉시 최하위 탈락!", fill=CRIMSON, font=fnt(13, True), anchor="mm")

    draw_panel(d, [584, 118, 1248, 706], "7라운드 비밀 경매 구조 (낙찰자 본인에게도 비공개!)")
    draw_wrapped(d, 608, 178, 618,
                 "■ 매 라운드 3단계\n"
                 "  1. 도형 선택 (15분): 네임 티켓 1장을 [● / ▲ / ★] 상자에 비공개 투입.\n"
                 "     → 종료 시 '도형별 선택 인원수'만 공개! (예: ● 4명 / ▲ 2명 / ★ 1명)\n"
                 "  2. 비공개 입찰 (20분): 최소 1원 이상 코인 제출 (낙찰 실패해도 전액 소멸!).\n"
                 "  3. 결과 발표:\n"
                 "     • 각 도형별 최고 입찰자 1명이 '그 도형 선택 인원수만큼' 대량 낙찰!\n"
                 "       (예: ★ 선택자 1명 → 1원만 내고 1개 확정! / ● 4명 중 최고가 → ● 4개 획득!)\n"
                 "     • ★ 극한의 정보 제한: 도형별 '낙찰가'만 공개되고 누가 땄는지는 본인도 모름!\n"
                 "       게다가 전체 7R 중 가장 비싼 1개 도형의 낙찰가는 끝까지 비밀!\n\n"
                 "■ 최종 정산 & 전략\n"
                 "  • 7R 후 획득 도형 일괄 공개 → 최대 빙고 줄이 나오도록 자동 최적 배치.\n"
                 "  • 동점 순위: ① 빙고 줄 수 → ② 채운 칸 수 → ③ 남은 코인 총액.\n"
                 "  • 핵심 전략: 1·2·3원 잔돈을 초반에 다 쓰면 후반에 10원 강제 출혈! 잔돈 관리 필수.",
                 fnt(13), TEXT, 9)
    img.save(os.path.join(OUT_DIR, "s3_07_auction_bingo.png"))

# ==========================================================
# S3-08: 벽바둑 2 (Wall Go 2)
# ==========================================================
def make_s3_08():
    img, d = new_canvas("4일차 감옥 매치", "벽바둑 2 (벽바둑 Ⅱ)", "Wall Go 2",
                        "인원: 1R 3인전(말2·벽부수기1회) → 2R 2인전(말4·벽부수기 불가)  |  제자리 불가 + 사각(직진)/원형(꺾기) 비대칭!")
    draw_panel(d, [32, 118, 636, 706], "시즌 3 신규 비대칭 말 2종 (제자리 이동 불가!)")
    # Square piece move grid (5x5 mini)
    d.text((184, 178), "[사각] 사각 말 (직진 특화)", fill=BLUE, font=fnt(16, True), anchor="mm")
    gx1, gy1, cs = 74, 200, 44
    sq_reach = {(0,2),(1,2),(3,2),(4,2),(2,0),(2,1),(2,3),(2,4)}
    for r in range(5):
        for c in range(5):
            x, y = gx1 + c * cs, gy1 + r * cs
            fc = (34, 76, 134) if (r,c) in sq_reach else PANEL2
            d.rectangle([x, y, x + cs - 2, y + cs - 2], fill=fc, outline=BLUE if (r,c) in sq_reach else BORDER, width=1)
            if (r,c) == (2,2):
                d.rectangle([x+6, y+6, x+cs-8, y+cs-8], fill=BLUE, outline=TEXT, width=2)
    d.text((184, 438), "상하좌우 한 방향 1~2칸 직진", fill=TEXT, font=fnt(13, True), anchor="mm")
    d.text((184, 460), "(꺾기 불가 · 제자리 불가!)", fill=CRIMSON, font=fnt(12), anchor="mm")

    # Circle piece move grid (5x5 mini)
    d.text((484, 178), "[원형] 원형 말 (꺾기·침투 특화)", fill=EMERALD, font=fnt(16, True), anchor="mm")
    gx2, gy2 = 374, 200
    ci_reach = {(1,2),(3,2),(2,1),(2,3),(1,1),(1,3),(3,1),(3,3)}
    for r in range(5):
        for c in range(5):
            x, y = gx2 + c * cs, gy2 + r * cs
            fc = (24, 96, 62) if (r,c) in ci_reach else PANEL2
            d.rectangle([x, y, x + cs - 2, y + cs - 2], fill=fc, outline=EMERALD if (r,c) in ci_reach else BORDER, width=1)
            if (r,c) == (2,2):
                d.ellipse([x+6, y+6, x+cs-8, y+cs-8], fill=EMERALD, outline=TEXT, width=2)
    d.text((484, 438), "1칸 OR 1칸 후 90° 꺾어 1칸", fill=TEXT, font=fnt(13, True), anchor="mm")
    d.text((484, 460), "(직선 2칸 불가 · 제자리 불가!)", fill=CRIMSON, font=fnt(12), anchor="mm")

    d.rounded_rectangle([54, 496, 614, 684], radius=12, fill=PANEL2, outline=GOLD, width=2)
    draw_wrapped(d, 72, 514, 524,
                 "■ 벽바둑 1(시즌2) vs 벽바둑 2(시즌3) 결정적 변화\n"
                 "  1. 제자리(0칸) 이동 삭제 → 매 턴 반드시 1칸 이상 이동 후 벽 설치!\n"
                 "  2. 사각(직진)·원형(꺾기) 이원화 → 사각은 좁은 코너에 갇히기 쉽고,\n"
                 "     원형은 벽 모서리를 돌아 상대 영토 틈새 침투에 특화!\n"
                 "  3. 3인전(1R) 한정 '벽 부수기 1회' 추가 → 완성된 상대 대영토 파괴!",
                 fnt(13), TEXT, 8)

    draw_panel(d, [660, 118, 1248, 706], "2라운드 토너먼트 구조 & 벽 부수기 전략")
    d.rounded_rectangle([684, 178, 1224, 316], radius=12, fill=PANEL2, outline=AMBER, width=2)
    d.text((704, 204), "1라운드: 3인전 (1위 생존 확정!)", fill=AMBER, font=fnt(16, True), anchor="lm")
    draw_wrapped(d, 704, 228, 500, "• 1인당 말 2개 (사각 1 + 원형 1) / 7×7 보드\n• ★ 특수 액션: 게임 중 1인당 '벽 부수기' 1회 사용 가능 (경로상 벽 파괴 돌파!)", fnt(13), TEXT, 7)

    d.rounded_rectangle([684, 336, 1224, 468], radius=12, fill=PANEL2, outline=CRIMSON, width=2)
    d.text((704, 362), "2라운드: 2인전 (패자 1명 최종 탈락!)", fill=CRIMSON, font=fnt(16, True), anchor="lm")
    draw_wrapped(d, 704, 386, 500, "• 1인당 말 4개 (사각 2 + 원형 2) / 7×7 보드\n• 벽 부수기 사용 불가 — 순수 4기물 비대칭 수읽기 진검승부!", fnt(13), TEXT, 7)

    draw_wrapped(d, 686, 496, 540,
                 "■ 핵심 필승 전략\n"
                 "  • 3인전에서는 '벽 부수기 1회'를 끝까지 아껴두어, 상대가 완벽히 닫았다고\n"
                 "    안심한 10칸 이상 거대 영토를 막판에 깨고 들어가 잠식하는 것이 정석!\n"
                 "  • 상대 사각 말의 이동 축 앞에 벽을 ㄱ자로 세우면 사각 말은 꺾지 못해\n"
                 "    즉시 활동 정지(봉쇄) 상태로 만들 수 있음.",
                 fnt(13), TEXT, 9)
    img.save(os.path.join(OUT_DIR, "s3_08_wall_go_2.png"))

# ==========================================================
# S3-09: 히든 워드 (Hidden Word)
# ==========================================================
def make_s3_09():
    img, d = new_canvas("5일차 메인 매치", "히든 워드", "Hidden Word",
                        "장르: AI 의미 유사도(0~100%) 언어 추리 공방  |  95% 컷오프 규칙  |  2라운드 배점 ×2배!")
    draw_panel(d, [32, 118, 660, 706], "AI 유사도 삼각측량 예시 (출제자 히든 워드 = '우산')")
    hints = [("1차 힌트: '태양'", 32, BLUE, "유도 미끼: 양산·선풍기 연상"),
             ("2차 힌트: '손잡이'", 58, EMERALD, "범위 압축: 손잡이 있는 물건"),
             ("3차 힌트: '장마'", 84, AMBER, "결정적 단서: 비+손잡이!"),
             ("금지선: '빗물우산'(96%)", 96, CRIMSON, "95% 이상 → 즉시 힌트 종료(컷오프)!")]
    hy = 182
    for lbl, pct, col, note in hints:
        d.text((56, hy), lbl, fill=col, font=fnt(15, True))
        d.rounded_rectangle([56, hy + 26, 560, hy + 56], radius=8, fill=PANEL2, outline=BORDER, width=1)
        bw = int(504 * pct / 100)
        d.rounded_rectangle([56, hy + 26, 56 + bw, hy + 56], radius=8, fill=col)
        d.text((572, hy + 41), f"{pct}%", fill=col, font=fnt(16, True), anchor="lm")
        d.text((56, hy + 66), note, fill=MUTED, font=fnt(12))
        hy += 108
    # 95% cutoff line
    x95 = 56 + int(504 * 0.95)
    d.line([x95, 178, x95, 608], fill=CRIMSON, width=2)
    d.text((x95 - 8, 624), "▲ 95% 컷오프선", fill=CRIMSON, font=fnt(12, True), anchor="rm")
    d.text((346, 664), "유사도 %의 높낮이를 교차 분석해 공통 교집합 명사 '우산'을 추리!", fill=GOLD, font=fnt(14, True), anchor="mm")

    draw_panel(d, [684, 118, 1248, 706], "공격/방어 배점 구조 (2라운드 ×2배) & 전략")
    d.rounded_rectangle([708, 180, 1224, 342], radius=12, fill=PANEL2, outline=GOLD, width=2)
    d.text((966, 206), "점수 정산표 (본선 기준)", fill=GOLD, font=fnt(16, True), anchor="mm")
    rows = [("추리자 정답 (공격 성공)", "+1점", "+2점 (2R)"),
            ("출제자 1차 방어 성공", "+1점", "+2점 (2R)"),
            ("출제자 2차 방어 성공", "+2점", "+4점 (2R)"),
            ("출제자 3차 방어 성공", "+3점", "+6점 (2R)")]
    ry = 236
    for l, r1, r2 in rows:
        d.text((728, ry), l, fill=TEXT, font=fnt(13))
        d.text((990, ry), r1, fill=BLUE, font=fnt(13, True))
        d.text((1110, ry), r2, fill=EMERALD, font=fnt(13, True))
        ry += 24
    draw_wrapped(d, 708, 368, 516,
                 "■ 진행 흐름\n"
                 "  1. 봉투 속 명사 후보 중 1개를 자신의 '히든 워드'로 비공개 지정.\n"
                 "  2. 돌아가며 1명이 출제자(방어), 나머지가 추리자(공격) 역할 수행.\n"
                 "  3. 총 3차에 걸쳐 힌트 제시 → 매 힌트마다 AI 의미 유사도(%) 공개.\n"
                 "  4. 95% 이상 힌트가 나오면 그 즉시 해당 차수 힌트 종료 & 정답 입력!\n\n"
                 "■ 안드로이드 구현 팁 & 전략\n"
                 "  • 출제자는 AI 임베딩 유사도가 높지 않으면서 인간에게 엉뚱한 카테고리를\n"
                 "    심어주는 우회 힌트 설계 / 모바일 앱에서는 경량 한국어 워드 임베딩(FastText\n"
                 "    또는 사전계산 유사도 행렬)으로 오프라인/저지연 완벽 구현 가능!",
                 fnt(13), TEXT, 9)
    img.save(os.path.join(OUT_DIR, "s3_09_hidden_word.png"))

# ==========================================================
# S3-10: 수식의 탑 (Tower of Equations)
# ==========================================================
def make_s3_10():
    img, d = new_canvas("5일차 감옥 매치", "수식의 탑", "Tower of Equations",
                        "16개 블록 (4개 기둥)  |  묶음 이동·상하 뒤집기 = 각 1회  |  5분 버저(+1/-1) + 2분 언더비드(+2/-2)  |  7점 선취 종료")
    draw_panel(d, [32, 118, 660, 706], "4개 기둥 수식 블록 & '묶음 상하 뒤집기 1회' 마법!")
    towers = [
        ("기둥 1", ["×3", "+6", "6", "-2"]),
        ("기둥 2", ["+4", "2", "×5"]),
        ("기둥 3", ["÷2", "+8", "3"]),
        ("기둥 4 (완성 예)", ["6", "+6", "×3"]),
    ]
    tx = 56
    for i, (tn, blks) in enumerate(towers):
        is_ans = (i == 3)
        d.text((tx + 68, 184), tn, fill=EMERALD if is_ans else GOLD, font=fnt(14, True), anchor="mm")
        d.line([tx + 68, 206, tx + 68, 520], fill=BORDER, width=4)
        by = 468
        for blk in reversed(blks):
            no_op = blk.isdigit()
            d.rounded_rectangle([tx + 14, by, tx + 122, by + 46], radius=8,
                                fill=(44, 36, 18) if no_op else PANEL2, outline=GOLD if no_op else (EMERALD if is_ans else BLUE), width=2)
            d.text((tx + 68, by + 23), blk, fill=GOLD if no_op else TEXT, font=fnt(20, True), anchor="mm")
            by -= 56
        d.rectangle([tx + 4, 520, tx + 132, 534], fill=GOLD_DIM)
        tx += 150
    d.rounded_rectangle([54, 558, 638, 684], radius=10, fill=(22, 48, 36), outline=EMERALD, width=2)
    draw_wrapped(d, 72, 574, 550,
                 "• 수식 판독 규칙: 맨 위(꼭대기)는 반드시 '기호 없는 순수 숫자'!\n"
                 "  위→아래로 읽으며 곱셈·나눗셈 우선! 기둥 4 예: 6 + 6 × 3 = 6 + 18 = 24!\n"
                 "• ★ 묶음 상하 뒤집기: 위에서 원하는 개수만큼 통째로 들어 '뒤집어' 놓기도 1회!",
                 fnt(13), TEXT, 7)

    draw_panel(d, [684, 118, 1248, 706], "2단계 버저·언더비드 입찰 & 고위험 점수제")
    d.rounded_rectangle([708, 178, 1224, 310], radius=12, fill=PANEL2, outline=BLUE, width=2)
    d.text((726, 204), "1단계: 최초 버저 선언 (제한 5분 — 암산 전용!)", fill=BLUE, font=fnt(15, True), anchor="lm")
    draw_wrapped(d, 726, 228, 480, "블록을 만지지 않고 타깃 넘버+목표 층수를 만들 최소 이동 횟수를 암산해 선착순 버저 선언!\n→ 실전 성공 시 +1점 / 실패 시 -1점", fnt(13), TEXT, 7)

    d.rounded_rectangle([708, 330, 1224, 466], radius=12, fill=PANEL2, outline=CRIMSON, width=2)
    d.text((726, 356), "2단계: 추가 언더비드 입찰 (제한 2분 — 1인 1회)", fill=CRIMSON, font=fnt(15, True), anchor="lm")
    draw_wrapped(d, 726, 380, 480, "최초 버저 즉시 타 플레이어에게 '더 적은 횟수'를 부를 2분 부여!\n최저 횟수 입찰자 1명만 실전 도전 → 성공 시 +2점 / 실패 시 -2점!", fnt(13), TEXT, 7)

    draw_wrapped(d, 708, 494, 518,
                 "■ 필승 전략 (7점 선취 종료)\n"
                 "  • 하노이의 탑과 달리 '제자리 상하 뒤집기'도 1회 인정! 역순으로 쌓인\n"
                 "    블록 덩어리를 단 1회 반전시켜 정답 수식으로 바꾸는 공간 감각이 핵심.\n"
                 "  • 상대가 안전하게 4회를 불렀다면 2분 안에 '뒤집기 단축'으로 3회·2회\n"
                 "    언더비드를 걸어 단숨에 +2점을 챙기는 저격 운영이 매우 강력!",
                 fnt(13), TEXT, 9)
    img.save(os.path.join(OUT_DIR, "s3_10_tower_of_equations.png"))

# ==========================================================
# S3-11: HIT, STAY
# ==========================================================
def make_s3_11():
    img, d = new_canvas("6일차 메인 매치", "HIT, STAY (힛, 스테이)", "HIT, STAY",
                        "인원: 5명 (준결승 · 1위 결승 직행)  |  8면체 한계 주사위(5~12)  |  35장 덱('-1' 7장!)  |  2단계 포커 베팅")
    draw_panel(d, [32, 118, 636, 444], "35장 카드 덱 구성 (매 라운드 재셔플) & 한계 주사위")
    d.rounded_rectangle([54, 176, 250, 266], radius=12, fill=(44, 36, 18), outline=GOLD, width=3)
    d.text((152, 204), "8면체 한계 주사위", fill=GOLD, font=fnt(14, True), anchor="mm")
    d.text((152, 236), "5 · 6 · 7 · 8 · 9 · 10 · 11 · 12", fill=TEXT, font=fnt(13, True), anchor="mm")

    d.rounded_rectangle([268, 176, 614, 266], radius=12, fill=(52, 22, 28), outline=CRIMSON, width=3)
    d.text((441, 204), "★ 게임의 핵심: '-1' 카드 7장!", fill=CRIMSON, font=fnt(15, True), anchor="mm")
    d.text((441, 236), "겉보기 버스트(합 초과)를 뒤집는 역블러핑 무기!", fill=TEXT, font=fnt(13), anchor="mm")

    deck_dist = [("-1", 7, CRIMSON), ("1", 7, BLUE), ("2", 6, BLUE), ("3", 5, CYAN), ("4", 4, EMERALD), ("5", 3, AMBER), ("6", 2, GOLD), ("7", 1, PURPLE)]
    dx = 54
    for val, cnt, col in deck_dist:
        d.rounded_rectangle([dx, 288, dx + 64, 418], radius=8, fill=PANEL2, outline=col, width=2)
        d.text((dx + 32, 326), val, fill=col, font=fnt(24, True), anchor="mm")
        d.text((dx + 32, 376), f"{cnt}장", fill=TEXT, font=fnt(14, True), anchor="mm")
        dx += 71

    draw_panel(d, [660, 118, 1248, 444], "비공개 '-1' 역블러핑 시뮬레이션 (한계 숫자 = 9)")
    d.rounded_rectangle([684, 178, 1224, 304], radius=12, fill=PANEL2, outline=EMERALD, width=2)
    d.text((704, 204), "플레이어 B 패: 공개 [6, 4(HIT)] = 겉보기 합 10 (버스트처럼 보임!)", fill=AMBER, font=fnt(14, True), anchor="lm")
    d.text((704, 236), "실제 비공개 2장: [-1, -1] → 실제 총합 = 6 + 4 - 1 - 1 = 8 (생존!!)", fill=EMERALD, font=fnt(15, True), anchor="lm")
    d.text((704, 270), "→ 상대가 B를 버스트로 착각할 때 2차 베팅 빅 레이즈로 팟 강탈!", fill=TEXT, font=fnt(13), anchor="lm")
    draw_wrapped(d, 686, 326, 536,
                 "• 기본 베팅(Ante): 1칩 시작 (10라운드마다 +1칩씩 인상 → 장기전 압박).\n"
                 "• 피스 환전: 보유 피스 1개 = 칩 1개 추가 환전 시작 / 칩 0개 탈락!",
                 fnt(13), MUTED, 7)

    draw_panel(d, [32, 464, 1248, 706], "라운드 6단계 진행 순서 (1차 베팅 → HIT/STAY → 2차 베팅 → 쇼다운)")
    steps = ["1. 앤티 1칩 &\n한계 주사위(5~12)", "2. 3장 배분\n(1장 공개·2장 비밀)", "3. 1차 베팅\n(콜/레이즈/폴드)", "4. HIT(공개+1장)\nOR STAY(확정)", "5. 2차 최종 베팅\n(최소칩 상한)", "6. 쇼다운\n한계 이하 최고합 승!"]
    sx = 48
    for i, st in enumerate(steps):
        d.rounded_rectangle([sx, 524, sx + 184, 610], radius=10, fill=PANEL2, outline=GOLD if i in (3, 5) else BLUE, width=2)
        d.text((sx + 92, 567), st, fill=TEXT, font=fnt(13, True), anchor="mm")
        if i < 5:
            draw_arrow(d, sx + 186, 567, sx + 198, 567, fill=GOLD, width=2, head=6)
        sx += 200
    d.text((640, 658), "★ 카드 카운팅 핵심: 총 35장 중 공개 카드가 많아 남은 '-1'(7장)과 고숫자(6·7)의 잔여 확률을 실시간 계산하라!",
           fill=GOLD, font=fnt(14, True), anchor="mm")
    img.save(os.path.join(OUT_DIR, "s3_11_hit_stay.png"))

# ==========================================================
# S3-12: 그라데이션 (Gradation)
# ==========================================================
def make_s3_12():
    img, d = new_canvas("6일차 감옥 매치", "그라데이션", "Gradation",
                        "인원: 2명 (1:1 결승 진출전)  |  대칭 명도 통 7개(1=7검정 · 2=6진회 · 3=5연회 · 4흰)  |  오름차순 & 합≤30 · 7라운드")
    draw_panel(d, [32, 118, 1248, 418], "7개 대칭 명도 통 구조 & 오름차순(합 ≤ 30) 비밀 배치 예시")
    cups = [
        ("1번 통", (24,26,34), CRIMSON, "0", "최약패 (검정)"),
        ("2번 통", (68,74,88), BLUE, "1", "진회색"),
        ("3번 통", (130,138,154), CYAN, "5", "연회색"),
        ("4번 통", (236,240,248), GOLD, "5", "중앙·단독 흰색!"),
        ("5번 통", (130,138,154), CYAN, "6", "연회색 (3번과 동색)"),
        ("6번 통", (68,74,88), BLUE, "6", "진회색 (2번과 동색)"),
        ("7번 통", (24,26,34), CRIMSON, "7", "최강패 (1번과 동색!)"),
    ]
    cx = 60
    for idx, (nm, fc, oc, val, sub) in enumerate(cups):
        d.rounded_rectangle([cx, 178, cx + 154, 344], radius=14, fill=fc, outline=oc, width=3)
        tcol = DARK_TEXT if idx == 3 else TEXT
        d.text((cx + 77, 206), nm, fill=tcol, font=fnt(15, True), anchor="mm")
        d.rounded_rectangle([cx + 42, 232, cx + 112, 294], radius=10, fill=PANEL if idx != 3 else (210,216,228), outline=GOLD, width=2)
        d.text((cx + 77, 263), val, fill=GOLD if idx != 3 else DARK_TEXT, font=fnt(28, True), anchor="mm")
        d.text((cx + 77, 322), sub, fill=DARK_TEXT if idx == 3 else MUTED, font=fnt(11, True), anchor="mm")
        cx += 168
    d.text((640, 382), "배치 제약 (5분):  ① 오름차순 (1번 ≤ 2번 ≤ … ≤ 7번 / 0~9 각 2개)   ② 7개 총합 ≤ 30!  (예시 합 = 0+1+5+5+6+6+7 = 30)",
           fill=GOLD, font=fnt(14, True), anchor="mm")

    draw_panel(d, [32, 438, 632, 706], "7라운드 진행 방식 (색상만 보고 대응!)")
    draw_wrapped(d, 56, 496, 556,
                 "1. 1라운드 선공 무작위, 이후 직전 라운드 승자가 선공 (무승부 시 선 유지).\n"
                 "2. 선공이 통 1개 제출 → 후공은 상대 통의 '겉 색상(명도)'만 보고\n"
                 "   자신의 통 1개를 골라 대응 제출!\n"
                 "3. 동시 개봉하여 더 큰 숫자를 낸 쪽이 승점 +1점 (동점 시 0점).\n"
                 "4. 7라운드 종료 시 다득점자 결승 진출! (동점 시 재대결)",
                 fnt(14), TEXT, 10)

    draw_panel(d, [656, 438, 1248, 706], "검정 통(1번·7번) 이중성 & 합계 30 역산 필승법")
    draw_wrapped(d, 680, 496, 546,
                 "• 검정 통 블러핑: 가장 약한 1번 통(0)과 가장 강한 7번 통(8~9)이 똑같은\n"
                 "  검정색! 선공일 때 1번 통을 던져 상대 최강패(7번)를 소모시키는 미끼 전술!\n"
                 "• 4번 흰 통은 단독 색상: 4번 통이 '5'로 공개되면 즉시 1~3번은 모두 ≤5,\n"
                 "  5~7번은 모두 ≥5임이 확정되고, 총합 ≤30 제약으로 남은 패가 수학적으로\n"
                 "  거의 완벽히 역산됨 → 후반 라운드 100% 카운터 가능!",
                 fnt(14), TEXT, 10)
    img.save(os.path.join(OUT_DIR, "s3_12_gradation.png"))

# ==========================================================
# S3-13 ~ S3-18: 유배지 매치 ①~⑥ (6개 개별 고화질 도식!)
# ==========================================================
def make_s3_13():
    img, d = new_canvas("유배지 매치 ①", "피스 퍼즐", "Piece Puzzle",
                        "인원: 4명 (유배지 정원 4명 충족 시 발동)  |  전용 입체 피스 8개(5종) 조합  |  선착순 3명 생존 · 4위 최종 귀가")
    draw_panel(d, [32, 118, 632, 706], "8개 유배지 전용 피스 입체 맞물림 구조")
    # Stylized interlocking geometric pieces
    for i in range(8):
        r, c = divmod(i, 4)
        bx, by = 72 + c * 134, 196 + r * 144
        col = [GOLD, BLUE, EMERALD, CRIMSON, PURPLE, CYAN, AMBER, GOLD][i]
        d.rounded_rectangle([bx, by, bx + 114, by + 114], radius=14, fill=PANEL2, outline=col, width=3)
        # Draw unique notch/tab inside
        d.polygon([(bx+28, by+40), (bx+57, by+22), (bx+86, by+40), (bx+86, by+78), (bx+57, by+94), (bx+28, by+78)], outline=col, fill=PANEL)
        d.text((bx + 57, by + 58), f"P{i+1}", fill=col, font=fnt(18, True), anchor="mm")
    d.rounded_rectangle([68, 520, 596, 676], radius=12, fill=(38, 32, 18), outline=GOLD, width=2)
    d.text((332, 558), "목표: 화면에 제시된 3D 입체 도형과 100% 동일하게 조립!", fill=GOLD, font=fnt(15, True), anchor="mm")
    d.text((332, 596), "외형만 같아 보여도 내부 홈(맞물림) 방향이 다르면 마지막 피스가 안 들어감!", fill=TEXT, font=fnt(13), anchor="mm")
    d.text((332, 632), "선착순 3명 유배지 생존 / 마지막 1명 최종 귀가(완전 탈락)", fill=CRIMSON, font=fnt(14, True), anchor="mm")

    draw_panel(d, [656, 118, 1248, 706], "유배지 시스템 & 피스 퍼즐 필승법")
    draw_wrapped(d, 680, 180, 544,
                 "■ 시즌 3 유배지(Exile Zone) 기본 규칙\n"
                 "  • 본선 탈락 시 파란 문(귀가) 대신 빨간 문 선택 → 유배지 입장!\n"
                 "  • 정원 4명이 채워질 때마다 유배지 매치 즉시 발동, 최하위 1명 최종 귀가.\n\n"
                 "■ 피스 퍼즐 핵심 공략\n"
                 "  1. 대칭성 적은 '독특한 홈 피스' 우선 고정:\n"
                 "     8개 중 5종류의 미세한 홈 차이를 먼저 분류하고, 가장 특이한 2~3개\n"
                 "     핵심 피스의 바닥면·각도부터 고정하면 시행착오가 급감!\n"
                 "  2. 안드로이드 3D 구현 팁:\n"
                 "     360° 터치 회전 + 자석 스냅(Magnetic Snap) 인터랙션으로 모바일\n"
                 "     타임어택 4인 레이스 퍼즐로 완벽 구현 가능!",
                 fnt(14), TEXT, 10)
    img.save(os.path.join(OUT_DIR, "s3_13_piece_puzzle.png"))

def make_s3_14():
    img, d = new_canvas("유배지 매치 ②", "달라진 그림 찾기", "Spot the Difference",
                        "인원: 4명  |  원본 암기(2분) → 대기(10초) → 변형 탐색·X표기(1분, 최대 5곳)  |  3라운드 합산 최하위 탈락")
    draw_panel(d, [32, 118, 1248, 434], "시간차 암기형 달라진 그림 찾기 진행 흐름 (총 3라운드)")
    d.rounded_rectangle([58, 184, 412, 398], radius=12, fill=PANEL2, outline=BLUE, width=3)
    d.text((235, 212), "STEP 1: 원본 그림 암기 (2분)", fill=BLUE, font=fnt(16, True), anchor="mm")
    # 4-quadrant split lines inside preview
    d.rectangle([94, 238, 376, 374], fill=(28, 36, 52), outline=GOLD, width=2)
    d.line([235, 238, 235, 374], fill=GOLD_DIM, width=1)
    d.line([94, 306, 376, 306], fill=GOLD_DIM, width=1)
    d.text((164, 272), "창문 3개\n시계 3:15", fill=TEXT, font=fnt(12), anchor="mm")
    d.text((305, 272), "책 4권\n빨간 컵", fill=TEXT, font=fnt(12), anchor="mm")
    d.text((164, 340), "의자 2개", fill=TEXT, font=fnt(12), anchor="mm")
    d.text((305, 340), "화분 1개", fill=TEXT, font=fnt(12), anchor="mm")

    draw_arrow(d, 422, 290, 488, 290, fill=GOLD, width=4, head=9)
    d.rounded_rectangle([498, 240, 622, 340], radius=12, fill=(48, 34, 20), outline=AMBER, width=2)
    d.text((560, 274), "대기 시간", fill=AMBER, font=fnt(15, True), anchor="mm")
    d.text((560, 306), "10초 전환", fill=TEXT, font=fnt(14, True), anchor="mm")
    draw_arrow(d, 632, 290, 698, 290, fill=GOLD, width=4, head=9)

    d.rounded_rectangle([708, 184, 1220, 398], radius=12, fill=PANEL2, outline=CRIMSON, width=3)
    d.text((964, 212), "STEP 2: 변형 그림 탐색 & 최대 5곳 X표기 (1분)", fill=CRIMSON, font=fnt(16, True), anchor="mm")
    d.rectangle([748, 238, 1180, 374], fill=(28, 36, 52), outline=CRIMSON, width=2)
    diffs = [(810, 272, "✕ 시계 3:30!"), (1070, 272, "✕ 파란 컵!"), (950, 340, "✕ 책 3권(1권 삭제)!")]
    for dx, dy, lb in diffs:
        d.rounded_rectangle([dx - 64, dy - 18, dx + 64, dy + 18], radius=6, fill=(64, 22, 30), outline=CRIMSON, width=2)
        d.text((dx, dy), lb, fill=TEXT, font=fnt(12, True), anchor="mm")

    draw_panel(d, [32, 454, 1248, 706], "채점 규칙 & 4사분면 언어화 암기 필승 전략")
    draw_wrapped(d, 56, 512, 1170,
                 "• 채점 규칙: 정확히 달라진 지점 1개당 +1점 (라운드당 최대 5개 표기 가능). 3라운드 합산 최하위 1명 최종 귀가!\n"
                 "• 일반 틀린그림찾기와 다른 점: 원본과 변형 그림을 나란히 비교할 수 없고 '기억'만으로 1분 안에 찾아야 함!\n"
                 "• 필승 전략 (구역 분할 + 수치·색상 언어화): 2분 동안 멍하니 전체를 보지 말고, 그림을 4사분면으로 쪼개\n"
                 "  '창문 3개, 책 4권, 빨간 컵, 시계 3시 15분'처럼 개수·색상·방향을 머릿속 문장으로 언어화해 외우면 적중률 2배 상승!",
                 fnt(14), TEXT, 10)
    img.save(os.path.join(OUT_DIR, "s3_14_spot_difference.png"))

def make_s3_15():
    img, d = new_canvas("유배지 매치 ③", "비밀 코드", "Secret Code",
                        "인원: 4명  |  A(1)~Z(26) 카드 26장 (숫자·색상·모양 속성)  |  논리 단서 연역으로 유일 정답 4장(순서 무관) 제출")
    draw_panel(d, [32, 118, 636, 706], "A(1)~Z(26) 카드판 & 논리 연역 예시")
    # Sample 4 answer cards highlighted
    cards = [("D (4)", CRIMSON, "● 빨강", True), ("E (5)", BLUE, "▲ 파랑", True),
             ("N (14)", EMERALD, "■ 초록", True), ("Q (17)", GOLD, "★ 노랑", True)]
    cx = 64
    for nm, col, attr, _ in cards:
        d.rounded_rectangle([cx, 184, cx + 124, 326], radius=12, fill=PANEL2, outline=col, width=3)
        d.text((cx + 62, 224), nm, fill=col, font=fnt(20, True), anchor="mm")
        d.text((cx + 62, 276), attr, fill=TEXT, font=fnt(14, True), anchor="mm")
        cx += 138
    d.rounded_rectangle([64, 356, 604, 676], radius=12, fill=PANEL2, outline=GOLD, width=2)
    draw_wrapped(d, 82, 376, 504,
                 "■ 제시된 논리 단서 예시 (정렬 위치 기준 서술)\n"
                 "  ① 4장 숫자의 총합 = 40  (4 + 5 + 14 + 17 = 40)\n"
                 "  ② 가장 작은 카드 × 두 번째 작은 카드 = 20  (4 × 5 = 20)\n"
                 "  ③ 4장 모두 서로 다른 색상 & 서로 다른 모양\n"
                 "  ④ 연속된 숫자 한 쌍 포함 (4, 5)\n"
                 "  ⑤ 홀수 2장, 짝수 2장  (짝: 4,14 / 홀: 5,17)\n\n"
                 "→ 모든 단서를 동시에 만족하는 유일 해 4장 [D, E, N, Q] 확정!",
                 fnt(13), TEXT, 9)

    draw_panel(d, [660, 118, 1248, 706], "규칙 요약 & 초고속 소거법 전략")
    draw_wrapped(d, 684, 180, 540,
                 "■ 구성물 및 진행\n"
                 "  • A(1)~Z(26) 26장 카드 각각에 고유한 숫자·색상·모양 부여.\n"
                 "    (문제마다 전체 26장 내 색상·모양 분포 개수가 다름)\n"
                 "  • 제시된 다수의 논리 단서를 해석해 단 한 조의 정답 4장을 코드 칸에 제출.\n\n"
                 "■ 필승 연역 전략\n"
                 "  1. '곱셈 / 합 / 극단값(최솟값·최댓값)' 단서 1순위 적용:\n"
                 "     예) 곱이 20인 정수 쌍은 (1,20), (2,10), (4,5) 단 3쌍뿐!\n"
                 "  2. 여기에 '연속 숫자 포함' 단서를 결합하면 즉시 (4,5) 확정!\n"
                 "  3. 남은 두 카드의 합 = 31(40-9)에서 색상·모양·홀짝 소거표를 작성하면\n"
                 "     시행착오 없이 수십 초 만에 100% 유일 정답 도출 가능!",
                 fnt(14), TEXT, 10)
    img.save(os.path.join(OUT_DIR, "s3_15_secret_code.png"))

def make_s3_16():
    img, d = new_canvas("유배지 매치 ④", "울타리 치기", "Loop Fence (Slitherlink)",
                        "장르: 정통 슬리더링크 논리 퍼즐  |  숫자(0~3) = 주변 4변 중 선 개수  |  교차·분기 없는 단 하나의 닫힌 고리 완성")
    draw_panel(d, [32, 118, 600, 706], "슬리더링크 4×4 예시 & '0-3 인접 정석' 패턴")
    gx0, gy0, cs = 112, 196, 98
    nums = [[3, 0, None, 2], [None, 2, 3, None], [2, None, 3, 2], [None, 3, 2, None]]
    # Draw dots
    for r in range(5):
        for c in range(5):
            px, py = gx0 + c * cs, gy0 + r * cs
            d.ellipse([px - 5, py - 5, px + 5, py + 5], fill=GOLD)
    for r in range(4):
        for c in range(4):
            if nums[r][c] is not None:
                d.text((gx0 + c * cs + cs // 2, gy0 + r * cs + cs // 2), str(nums[r][c]), fill=TEXT, font=fnt(28, True), anchor="mm")
    # Draw sample loop edges (thick emerald)
    segs = [((0,0),(0,1)),((0,0),(1,0)),((1,0),(1,1)),((1,1),(2,1)),((2,1),(2,2)),((2,2),(1,2)),((1,2),(1,3)),
            ((1,3),(2,3)),((2,3),(2,4)),((2,4),(3,4)),((3,4),(3,3)),((3,3),(4,3)),((4,3),(4,2)),((4,2),(3,2)),
            ((3,2),(3,1)),((3,1),(4,1)),((4,1),(4,0)),((4,0),(2,0)),((2,0),(1,0))]
    # Clean closed single loop around example cells
    loop_pts = [(0,0),(0,1),(1,1),(1,2),(1,3),(0,3),(0,4),(1,4),(2,4),(2,3),(3,3),(3,4),(4,4),(4,2),(3,2),(3,1),(4,1),(4,0),(2,0),(1,0),(0,0)]
    for i in range(len(loop_pts)-1):
        r1, c1 = loop_pts[i]
        r2, c2 = loop_pts[i+1]
        d.line([gx0+c1*cs, gy0+r1*cs, gx0+c2*cs, gy0+r2*cs], fill=EMERALD, width=5)
    # Mark X around 0 cell (0,1)
    d.text((gx0 + 1.5*cs, gy0), "×", fill=CRIMSON, font=fnt(18, True), anchor="mm")
    d.text((gx0 + 2*cs, gy0 + 0.5*cs), "×", fill=CRIMSON, font=fnt(18, True), anchor="mm")
    d.text((316, 650), "빨강 '×': 숫자 0 주변 4변은 절대 선 불가 → 인접한 3의 나머지 3변 100% 확정!", fill=GOLD, font=fnt(13, True), anchor="mm")

    draw_panel(d, [624, 118, 1248, 706], "핵심 3대 규칙 & 슬리더링크 4대 정석 패턴")
    draw_wrapped(d, 648, 178, 578,
                 "■ 절대 규칙 3가지\n"
                 "  1. 칸 안의 숫자(0, 1, 2, 3)는 그 칸의 상하좌우 4개 변 중 울타리 선이\n"
                 "     지나가는 변의 정확한 개수! (빈칸은 0~3개 자유)\n"
                 "  2. 선은 서로 교차하거나 세 갈래로 갈라질(분기) 수 없음.\n"
                 "  3. 모든 선은 끊김 없이 '단 하나의 단일 닫힌 고리(Single Loop)'를 이뤄야 함!\n"
                 "     (작은 고리가 2개 이상 생기면 오답!)\n\n"
                 "■ 초보자 필수 4대 정석\n"
                 "  • [0 주변 확정]: 0의 4변에 즉시 ×표기 → 0 옆의 3은 자동으로 ㄷ자 3변 확정!\n"
                 "  • [인접 3-3]: 나란히 붙은 3-3은 가운데 공유변 포함 평행선 3줄 100% 확정!\n"
                 "  • [대각선 3-3]: 대각선으로 맞닿은 3-3은 양 바깥쪽 모서리 2변씩 확정!\n"
                 "  • [모서리 3]: 판 네 귀퉁이의 3은 바깥 2변이 무조건 확정!",
                 fnt(13), TEXT, 9)
    img.save(os.path.join(OUT_DIR, "s3_16_loop_fence.png"))

def make_s3_17():
    img, d = new_canvas("유배지 매치 ⑤", "대칭 퍼즐", "Symmetrical Puzzle",
                        "장르: 색별 평면 조각 조합 대칭 도형 완성  |  같은 색 조각 전량 사용  |  고난도: 조각 뒤집기(반전) 활용 필수")
    draw_panel(d, [32, 118, 636, 706], "색별 선대칭(거울 대칭) 도형 완성 원리")
    # Draw symmetry axis & mirrored blue polygon pieces
    ax = 334
    d.line([ax, 184, ax, 586], fill=CRIMSON, width=3)
    d.text((ax, 170), "대칭축 (수직 / 수평 / 45° 대각선)", fill=CRIMSON, font=fnt(13, True), anchor="mm")
    # Left pieces
    d.polygon([(ax, 230), (ax-110, 290), (ax-110, 410), (ax, 410)], fill=(38, 96, 178), outline=TEXT, width=2)
    d.polygon([(ax, 410), (ax-160, 410), (ax-70, 520), (ax, 520)], fill=(28, 72, 140), outline=TEXT, width=2)
    # Right mirrored pieces (flipped!)
    d.polygon([(ax, 230), (ax+110, 290), (ax+110, 410), (ax, 410)], fill=(38, 96, 178), outline=GOLD, width=2)
    d.polygon([(ax, 410), (ax+160, 410), (ax+70, 520), (ax, 520)], fill=(28, 72, 140), outline=GOLD, width=2)
    d.text((ax - 62, 340), "조각 A", fill=TEXT, font=fnt(14, True), anchor="mm")
    d.text((ax + 62, 340), "조각 A'\n(뒤집기!)", fill=GOLD, font=fnt(13, True), anchor="mm")
    d.text((ax - 66, 466), "조각 B", fill=TEXT, font=fnt(14, True), anchor="mm")
    d.text((ax + 66, 466), "조각 B'", fill=GOLD, font=fnt(14, True), anchor="mm")
    d.text((334, 628), "같은 색의 조각들을 남김없이 전부 합쳐 완벽한 대칭 도형을 완성!", fill=GOLD, font=fnt(14, True), anchor="mm")
    d.text((334, 660), "고난도 단계: 회전만으론 불가능! 반드시 조각을 앞뒤 '뒤집기(반전)'해야 성립!", fill=AMBER, font=fnt(13), anchor="mm")

    draw_panel(d, [660, 118, 1248, 706], "규칙 요약 & 각도·면적 기반 공략법")
    draw_wrapped(d, 684, 180, 540,
                 "■ 게임 규칙\n"
                 "  • 여러 색상의 비정형 평면 퍼즐 조각 세트가 주어짐.\n"
                 "  • 같은 색깔 조각끼리만 조합해 색별로 각각 1개의 완벽한 선대칭(또는\n"
                 "    점대칭) 도형을 완성해야 함 (조각 겹침·미사용 불가).\n\n"
                 "■ 초보자 공략법\n"
                 "  1. 가장 긴 변과 특수 각도(직각·45°·60°) 파악:\n"
                 "     대칭축이 놓일 기준선(수직/수평/45° 사선)을 먼저 추정.\n"
                 "  2. 쌍둥이(거울상) 조각 짝짓기:\n"
                 "     비대칭 돌기를 가진 조각이 있다면, 이를 대칭축 반대편에서 상쇄해줄\n"
                 "     짝꿍 조각을 뒤집어(반전) 붙이면 순식간에 윤곽이 드러남!",
                 fnt(14), TEXT, 10)
    img.save(os.path.join(OUT_DIR, "s3_17_symmetrical_puzzle.png"))

def make_s3_18():
    img, d = new_canvas("유배지 매치 ⑥", "만국기", "World Flags",
                        "인원: 4명  |  10국기 × 1초 × 3회(총 30초) 초고속 암기 → 25보기 중 5개 선택  |  3라운드 합산 최하위 탈락")
    draw_panel(d, [32, 118, 1248, 412], "★ 완벽 파훼법: 10개를 다 외우지 말고 '독보적 5~6개만 선별 집중 암기'!")
    flags = [
        ("#1 네팔", EMERALD, "유일 삼각형!\n★확정 암기"),
        ("#2 삼색기A", MUTED, "유사 함정 다수\n✕과감히 버림"),
        ("#3 세이셸", GOLD, "무지개 사선!\n★확정 암기"),
        ("#4 부탄", AMBER, "용 문양!\n★확정 암기"),
        ("#5 삼색기B", MUTED, "유사 함정 다수\n✕과감히 버림"),
        ("#6 캐나다", CRIMSON, "단풍잎!\n★확정 암기"),
        ("#7 키프로스", CYAN, "섬 지도!\n★확정 암기"),
    ]
    fx = 54
    for nm, col, tag in flags:
        keep = (col != MUTED)
        d.rounded_rectangle([fx, 182, fx + 156, 366], radius=12, fill=PANEL2 if keep else PANEL, outline=col, width=3 if keep else 1)
        d.text((fx + 78, 214), nm, fill=col, font=fnt(15, True), anchor="mm")
        # Stylized mini flag icon
        d.rectangle([fx + 30, 240, fx + 126, 298], fill=col if keep else (54, 58, 70), outline=TEXT if keep else BORDER, width=2)
        d.text((fx + 78, 334), tag, fill=TEXT if keep else MUTED, font=fnt(12, True), anchor="mm")
        fx += 168
    d.text((640, 392), "10개 중 5개만 맞혀도 만점(5/5)! → 1회차에 특징 뚜렷한 6개 선별, 2·3회차에 디테일 검산!", fill=GOLD, font=fnt(14, True), anchor="mm")

    draw_panel(d, [32, 434, 1248, 706], "진행 순서 (총 3라운드 · 오답 감점 없음)")
    steps = ["1. 제시 단계 (30초)\n10국기 × 1초 × 3회 반복", "2. 선택 단계\n25개 보기(정답10+함정15) 중\n5개만 체크 제출!", "3. 채점 (+1점/개)\n오답 감점 없음\n3라운드 합산 최하위 탈락"]
    sx = 62
    for i, st in enumerate(steps):
        d.rounded_rectangle([sx, 496, sx + 356, 622], radius=12, fill=PANEL2, outline=[BLUE, GOLD, EMERALD][i], width=2)
        d.text((sx + 178, 559), st, fill=TEXT, font=fnt(15, True), anchor="mm")
        if i < 2:
            draw_arrow(d, sx + 360, 559, sx + 402, 559, fill=GOLD, width=4, head=9)
        sx += 406
    d.text((640, 666), "※ 함정 주의: 보기 25개에는 색 순서만 뒤집힌 유사 삼색기(예: 아일랜드↔코트디부아르, 루마니아↔차드)가 대거 포함됨!",
           fill=CRIMSON, font=fnt(13, True), anchor="mm")
    img.save(os.path.join(OUT_DIR, "s3_18_world_flags.png"))

# ==========================================================
# S3-19: 포인트 오목 (Point Gomoku)
# ==========================================================
def make_s3_19():
    img, d = new_canvas("유배지 최종전 ⑦", "포인트 오목", "Point Gomoku",
                        "인원: 2명 (1:1 부활 결정전)  |  15×15 오목판 · 연속 3점 선택 + 10pt 비밀 배팅(이월 절반)  |  동점=비선택자 승! · 정확히 5목")
    draw_panel(d, [32, 118, 600, 706], "15×15 오목판 확대: 연속 3점 선택 & 비밀 배팅 쟁탈전")
    gx0, gy0, step = 96, 186, 52
    for i in range(9):
        d.line([gx0 + i * step, gy0, gx0 + i * step, gy0 + 8 * step], fill=(115, 98, 72), width=1)
        d.line([gx0, gy0 + i * step, gx0 + 8 * step, gy0 + i * step], fill=(115, 98, 72), width=1)
    # Existing stones (A has 3 in a row at row 4 cols 1,2,3)
    for r, c, col in [(4,1,BLUE),(4,2,BLUE),(4,3,BLUE),(3,3,CRIMSON),(5,4,CRIMSON),(2,2,CRIMSON)]:
        sx, sy = gx0 + c * step, gy0 + r * step
        d.ellipse([sx - 18, sy - 18, sx + 18, sy + 18], fill=col, outline=TEXT, width=2)
    # Selected consecutive 3 points: (4,4) P1, (4,5) P2, (4,6) P3
    sel = [(4,4,"P1\nA:6 vs B:6\n→B승(동점!)",CRIMSON), (4,5,"P2\nA:2 vs B:3\n→B승!",CRIMSON), (4,6,"P3\nA:2 vs B:1\n→A승",BLUE)]
    d.rounded_rectangle([gx0 + 4 * step - 26, gy0 + 4 * step - 26, gx0 + 6 * step + 26, gy0 + 4 * step + 26], radius=12, outline=GOLD, width=4)
    for r, c, _, col in sel:
        sx, sy = gx0 + c * step, gy0 + r * step
        d.ellipse([sx - 18, sy - 18, sx + 18, sy + 18], fill=col, outline=GOLD, width=3)
    d.text((gx0 + 4 * step, gy0 + 4 * step), "P1", fill=TEXT, font=fnt(14, True), anchor="mm")
    d.text((gx0 + 5 * step, gy0 + 4 * step), "P2", fill=TEXT, font=fnt(14, True), anchor="mm")
    d.text((gx0 + 6 * step, gy0 + 4 * step), "P3", fill=TEXT, font=fnt(14, True), anchor="mm")
    d.text((316, 636), "선택자 A(6-2-2) vs 비선택자 B(6-3-1) → 동점 P1은 비선택자 B 차지!", fill=GOLD, font=fnt(13, True), anchor="mm")
    d.text((316, 666), "승리 조건: 정확히 5목 완성 시 승리 (6목 이상 장목은 승리 불인정!)", fill=EMERALD, font=fnt(13, True), anchor="mm")

    draw_panel(d, [624, 118, 1248, 706], "라운드 규칙 · 이월 절반 공식 · 핵심 심리전")
    draw_wrapped(d, 648, 178, 578,
                 "■ 매 라운드 4단계 진행\n"
                 "  1. 연속 3점 선택: 선공(매R 교대)이 빈 교차점 중 가로·세로·대각선 한 방향으로\n"
                 "     바로 이웃한 연속 3점을 지정 (떨어지거나 꺾인 3점 불가).\n"
                 "  2. 비밀 배팅: 양측 보유 포인트(기본 10pt + 이월분) 내에서 각 점당 최소 1pt 이상\n"
                 "     정수 포인트를 비밀 분배.\n"
                 "  3. 착수 판정:\n"
                 "     • 각 점마다 더 높은 포인트를 건 쪽의 돌 착수.\n"
                 "     • ★ 동점 시: '3점을 선택하지 않은(비선택자)' 상대의 돌 착수! (선택자 견제!)\n"
                 "  4. 포인트 이월 정산: 미사용 잔여 포인트 R 중 ⌊R / 2⌋만 다음 라운드 이월!\n"
                 "     (예: 5pt 남기면 2pt 이월 → 다음 라운드 10 + 2 = 12pt 보유!)\n\n"
                 "■ 필승 전략\n"
                 "  • 동점=비선택자 승이므로, 선택자는 급소 1곳을 따려면 상대보다 +1pt 더 써야 함.\n"
                 "  • 해결책: ① 한 줄에 2개 급소가 동시에 걸리는 3점을 선택하거나,\n"
                 "    ② 한 라운드를 아껴 이월 포인트 총량 우위(14pt vs 10pt)를 만든 뒤 결정타!",
                 fnt(13), TEXT, 9)
    img.save(os.path.join(OUT_DIR, "s3_19_point_gomoku.png"))

# ==========================================================
# S3-20: 신의 시험 (7×7 마방진)
# ==========================================================
def make_s3_20():
    img, d = new_canvas("유배지 히든 관문", "신의 시험 (7×7 마방진)", "Test of God (7×7 Magic Square)",
                        "인원: 단독 도전  |  1~49 중복 없이 배치해 16줄(가로7+세로7+대각선2) 합 모두 '175' 완성  |  시암법 정석 풀이")
    draw_panel(d, [32, 118, 608, 706], "실제 완성 7×7 마방진 (모든 가로·세로·대각선 합 = 175)")
    # Generate actual 7x7 Siamese magic square!
    ms = [[0]*7 for _ in range(7)]
    r, c = 0, 3
    for num in range(1, 50):
        ms[r][c] = num
        nr, nc = (r - 1) % 7, (c + 1) % 7
        if ms[nr][nc] != 0:
            r = (r + 1) % 7
        else:
            r, c = nr, nc
    gx0, gy0, cs = 78, 176, 68
    for r in range(7):
        for c in range(7):
            v = ms[r][c]
            x, y = gx0 + c * cs, gy0 + r * cs
            fc = (46, 38, 18) if v == 1 else ((22, 52, 42) if v == 25 else ((26, 44, 72) if v <= 8 else PANEL2))
            oc = GOLD if v in (1, 25) else (CYAN if v <= 8 else BORDER)
            d.rectangle([x, y, x + cs - 2, y + cs - 2], fill=fc, outline=oc, width=2 if v in (1, 25) or v <= 8 else 1)
            d.text((x + cs // 2 - 1, y + cs // 2 - 1), str(v), fill=GOLD if v in (1, 25) else TEXT, font=fnt(20, True), anchor="mm")
    d.text((320, 674), "1(1행4열 출발) → 2~7 우상단 대각선 래핑 → 막히면 아래(8) → 정중앙은 항상 25!", fill=GOLD, font=fnt(13, True), anchor="mm")

    draw_panel(d, [632, 118, 1248, 706], "홀수 마방진 정석 알고리즘: 시암법 (Siamese Method)")
    draw_wrapped(d, 656, 178, 570,
                 "■ 수학적 기본 원리\n"
                 "  • 1~49 총합 = 49 × 50 ÷ 2 = 1,225\n"
                 "  • 1줄 목표 합(마법 상수) = 1,225 ÷ 7 = 정확히 175!\n"
                 "  • 정중앙(4행 4열) = 25 / 점대칭 마주 보는 두 수의 합 = 항상 50!\n\n"
                 "■ 시암법 4단계 공식 (제한시간 내 100% 완주 해법)\n"
                 "  1. 숫자 '1'을 맨 윗줄 정중앙(1행 4열)에 기입.\n"
                 "  2. 다음 숫자는 항상 '오른쪽 위 대각선(행-1, 열+1)'으로 이동!\n"
                 "  3. 보드 경계 이탈 시 반대편으로 래핑(Wrapping):\n"
                 "     • 위로 벗어나면 같은 열의 맨 아래(7행)로!\n"
                 "     • 오른쪽으로 벗어나면 같은 행의 맨 왼쪽(1열)으로!\n"
                 "  4. 이동할 칸이 이미 채워져 있거나(7의 배수 직후) 우상단 모서리 막힘 시:\n"
                 "     → 현재 칸의 '바로 아래 칸(행+1, 같은 열)'에 기입 후 다시 대각선 진행!",
                 fnt(14), TEXT, 9)
    img.save(os.path.join(OUT_DIR, "s3_20_test_of_god.png"))

# ==========================================================
# S3-21: 카드 장기 (Card Janggi)
# ==========================================================
def make_s3_21():
    img, d = new_canvas("7일차 결승 1회전", "카드 장기", "Card Janggi",
                        "인원: 2명 (1:1)  |  5×6 장기판 · 큰 말(王)1 + 작은 말3  |  5종 동물 행마 카드 비공개 순서 배치  |  王 포획 OR 입성 승리!")
    draw_panel(d, [32, 118, 520, 706], "5×6 보드 초기 배치 & 입성 승리 목표")
    gx0, gy0, cs = 96, 178, 76
    for r in range(6):
        for c in range(5):
            x, y = gx0 + c * cs, gy0 + r * cs
            fc = (46, 26, 32) if (r,c) == (0,2) else ((22, 42, 68) if (r,c) == (5,2) else PANEL2)
            d.rectangle([x, y, x + cs - 2, y + cs - 2], fill=fc, outline=GOLD if (r,c) in ((0,2),(5,2)) else BORDER, width=2 if (r,c) in ((0,2),(5,2)) else 1)
    # Opponent pieces (top)
    for (r,c), big in [((0,2),True),((0,1),False),((0,3),False),((1,2),False)]:
        px, py = gx0 + c*cs + cs//2, gy0 + r*cs + cs//2
        rad = 26 if big else 18
        d.ellipse([px-rad, py-rad, px+rad, py+rad], fill=CRIMSON, outline=GOLD if big else TEXT, width=3 if big else 2)
        d.text((px, py), "王" if big else "졸", fill=TEXT, font=fnt(18 if big else 13, True), anchor="mm")
    # My pieces (bottom)
    for (r,c), big in [((5,2),True),((5,1),False),((5,3),False),((4,2),False)]:
        px, py = gx0 + c*cs + cs//2, gy0 + r*cs + cs//2
        rad = 26 if big else 18
        d.ellipse([px-rad, py-rad, px+rad, py+rad], fill=BLUE, outline=GOLD if big else TEXT, width=3 if big else 2)
        d.text((px, py), "王" if big else "졸", fill=TEXT, font=fnt(18 if big else 13, True), anchor="mm")
    d.text((276, 666), "승리 조건: ① 상대 큰 말(王) 포획  OR  ② 내 王이 상대 王 시작칸(c6) 도달!", fill=GOLD, font=fnt(12, True), anchor="mm")

    draw_panel(d, [544, 118, 1248, 456], "5종 동물 행마 카드 (양측 동일 세트 · 비공개 순서 배치!)")
    animals = [
        ("쥐", BLUE, "상하좌우 1칸", "근접 미세 조정"),
        ("말 (나이트)", GOLD, "날 일(日)자 이동", "★중간 말 점프 가능!"),
        ("개코원숭이", EMERALD, "8방향(상하좌우+대각) 1칸", "만능 공수 밸런스"),
        ("코끼리", PURPLE, "대각선 1~2칸", "점프 불가(상대 포획 정지)"),
        ("기린", CRIMSON, "상하좌우 정확히 2칸", "★중간 말 점프 가능!"),
    ]
    ax = 564
    for nm, col, mv, note in animals:
        d.rounded_rectangle([ax, 178, ax + 128, 396], radius=12, fill=PANEL2, outline=col, width=2)
        d.text((ax + 64, 210), nm, fill=col, font=fnt(15, True), anchor="mm")
        d.rounded_rectangle([ax + 12, 236, ax + 116, 316], radius=8, fill=PANEL, outline=BORDER, width=1)
        draw_wrapped(d, ax + 18, 250, 92, mv, fnt(12, True), TEXT, 4)
        draw_wrapped(d, ax + 14, 332, 100, note, fnt(11), col, 4)
        ax += 134
    d.text((896, 428), "※ 선공 첫 묶음 = 5장 전체 배치 / 후공 첫 묶음 = 5장 중 4장만 선택 배치 (리필 타이밍 비대칭!)", fill=AMBER, font=fnt(13, True), anchor="mm")

    draw_panel(d, [544, 476, 1248, 706], "진행 구조 & 비대칭 리필 심리전")
    draw_wrapped(d, 568, 532, 656,
                 "1. 양측 동시 비공개로 동물 카드 순서 배치 → 자신의 '1번째 카드'만 동시 공개!\n"
                 "2. 자기 차례에 공개된 카드 행마대로 내 말 1개 이동 후, 즉시 '다음 1장' 공개.\n"
                 "3. 묶음의 마지막 카드를 쓰면 즉시 새 5장의 순서를 비공개 재설계(리필)!\n"
                 "★ 핵심 전략: 상대의 바로 다음 수(1장)는 보이지만 2~3수 뒤는 비밀! 후공은 첫 묶음이\n"
                 "   4장이라 1턴 먼저 리필하므로, 상대 마지막 카드(정체 확정!)에 맞춘 카운터 시퀀스 설계!",
                 fnt(13), TEXT, 9)
    img.save(os.path.join(OUT_DIR, "s3_21_card_janggi.png"))

# ==========================================================
# S3-22: 컬러 링크 (Color Link)
# ==========================================================
def make_s3_22():
    img, d = new_canvas("7일차 결승 2회전", "컬러 링크", "Color Link",
                        "인원: 2명 (1:1)  |  A~N 14색×2 = 28말  |  매 턴 다른 색 2개 착수  |  교차 불가 유지 + '불가능 선언'(2분 입증)!")
    draw_panel(d, [32, 118, 600, 706], "위상 모순(불가능 상태) 함정 설치 예시")
    gx0, gy0, cs = 104, 184, 84
    for r in range(5):
        for c in range(5):
            x, y = gx0 + c * cs, gy0 + r * cs
            is_obs = (r == 2 and c == 2)
            d.rectangle([x, y, x + cs - 2, y + cs - 2], fill=(48, 52, 66) if is_obs else PANEL2, outline=BORDER, width=1)
            if is_obs:
                d.text((x + cs // 2, y + cs // 2), "장애물", fill=MUTED, font=fnt(12, True), anchor="mm")
    # Draw A(crimson) pair and B(blue) pair with crossing impossibility
    pairs = [((0,1),"A",CRIMSON), ((4,3),"A",CRIMSON), ((1,4),"B",BLUE), ((3,0),"B",BLUE), ((0,2),"C",AMBER)]
    # Show blocked path vs crossing
    d.line([gx0+1.5*cs, gy0+0.5*cs, gx0+1.5*cs, gy0+4.5*cs, gx0+3.5*cs, gy0+4.5*cs], fill=CRIMSON, width=5)
    d.line([gx0+0.5*cs, gy0+3.5*cs, gx0+4.5*cs, gy0+3.5*cs, gx0+4.5*cs, gy0+1.5*cs], fill=BLUE, width=5)
    # Crossing X marker at (3,1)
    cx, cy = gx0 + 1.5 * cs, gy0 + 3.5 * cs
    d.ellipse([cx - 18, cy - 18, cx + 18, cy + 18], fill=GOLD, outline=CRIMSON, width=3)
    d.text((cx, cy), "✕", fill=CRIMSON, font=fnt(20, True), anchor="mm")
    for (r,c), lb, col in pairs:
        px, py = gx0 + c * cs + cs // 2, gy0 + r * cs + cs // 2
        d.ellipse([px - 22, py - 22, px + 22, py + 22], fill=col, outline=TEXT, width=2)
        d.text((px, py), lb, fill=DARK_TEXT if col == AMBER else TEXT, font=fnt(18, True), anchor="mm")
    d.text((316, 636), "A-A와 B-B를 교차 없이 연결할 우회로가 'C'와 장애물에 막혀 위상 모순 발생!", fill=CRIMSON, font=fnt(13, True), anchor="mm")
    d.text((316, 666), "→ 즉시 '불가능 선언!' → 상대가 2분 내 해법(반례) 못 그리면 즉시 승리!", fill=EMERALD, font=fnt(13, True), anchor="mm")

    draw_panel(d, [624, 118, 1248, 706], "교대 착수 규칙 & 불가능 선언 공방")
    draw_wrapped(d, 648, 178, 578,
                 "■ 기본 착수 규칙 (말 총 28개: A~N 14색 각 2개)\n"
                 "  1. 첫 차례(선공): 빈칸에 말 1개만 배치.\n"
                 "  2. 이후 매 턴: 빈칸에 '서로 다른 색' 말 2개 배치 (같은 색 2개 동시 불가!).\n"
                 "  3. 연결성 조건: 현재 판 위 모든 같은 색 쌍이 상하좌우 인접 칸으로\n"
                 "     서로 겹치거나 교차하지 않고 연결 가능해야 함.\n\n"
                 "■ 승패 결정: '불가능 선언' & 2분 입증전!\n"
                 "  • 자기 차례에 방금 상대의 착수로 판이 불가능해졌다고 판단하면 '불가능 선언'!\n"
                 "  • 상대가 2분 안에 모든 쌍을 교차 없이 잇는 해법(반례)을 그려내면 → 선언자 패배!\n"
                 "  • 상대가 해법을 제시하지 못하면 → 선언자 즉시 승리!\n\n"
                 "■ 핵심 전략: 좁은 병목(Cut Vertex) 통로 폭보다 통과해야 할 색 쌍을 많게 만드는\n"
                 "   평면 그래프 위상 함정을 설치하되, 미세한 외곽 우회로가 없는지 끝까지 검산!",
                 fnt(13), TEXT, 9)
    img.save(os.path.join(OUT_DIR, "s3_22_color_link.png"))

# ==========================================================
# S3-23: 수식 신호등 (Equation Traffic Light)
# ==========================================================
def make_s3_23():
    img, d = new_canvas("7일차 결승 3회전", "수식 신호등", "Equation Traffic Light",
                        "인원: 2명 (최종 우승 결정전!)  |  9칸 등식 (0~9, ＋－×÷＝^)  |  초록·노랑·빨강 피드백  |  추측 시 문법 자유!")
    draw_panel(d, [32, 118, 1248, 434], "9칸 수식 워들 피드백 예시 (정답: 2 ^ 5 - 1 6 = 1 6)")
    rows = [
        ("1턴 탐색 (문법 자유!)", [("1",AMBER),("2",AMBER),("3",CRIMSON),("+",CRIMSON),("4",CRIMSON),("5",AMBER),("=",EMERALD),("6",AMBER),("7",CRIMSON)]),
        ("2턴 기호 스캔", [("8",CRIMSON),("9",CRIMSON),("0",CRIMSON),("-",EMERALD),("^",AMBER),("×",CRIMSON),("÷",CRIMSON),("=",CRIMSON),("1",AMBER)]),
        ("3턴 최종 정답! ★승리", [("2",EMERALD),("^",EMERALD),("5",EMERALD),("-",EMERALD),("1",EMERALD),("6",EMERALD),("=",EMERALD),("1",EMERALD),("6",EMERALD)]),
    ]
    ry = 182
    for lbl, cells in rows:
        d.text((58, ry + 34), lbl, fill=GOLD if "3턴" in lbl else TEXT, font=fnt(15, True), anchor="lm")
        cx = 278
        for ch, col in cells:
            fc = (22, 86, 52) if col == EMERALD else ((122, 88, 18) if col == AMBER else (96, 26, 34))
            d.rounded_rectangle([cx, ry, cx + 88, ry + 68], radius=10, fill=fc, outline=col, width=3)
            d.text((cx + 44, ry + 34), ch, fill=TEXT, font=fnt(28, True), anchor="mm")
            cx += 102
        ry += 84

    draw_panel(d, [32, 454, 632, 706], "정답 수식 작성 규칙 (16종 문자 · 9칸)")
    draw_wrapped(d, 56, 510, 558,
                 "• 사용 문자(16종, 중복 허용): 숫자 0~9 + 기호 ＋, －, ×, ÷, ＝, ^(거듭제곱)\n"
                 "• 필수 성립: 수학적으로 참인 9칸 등식 ('=' 최소 1개 이상 포함, 2개도 허용!).\n"
                 "• 연산 우선순위: 거듭제곱(^) → 곱셈·나눗셈(×, ÷) → 덧셈·뺄셈(+, -).\n"
                 "• 금지 사항: 기호 연속(+- / ==), 0으로 시작하는 다자리 수(05), 곱셈 생략 불가.\n"
                 "• 신호등: [초록](문자+위치 일치) / [노랑](포함·위치틀림) / [빨강](없음·개수초과)",
                 fnt(13), TEXT, 8)

    draw_panel(d, [656, 454, 1248, 706], "★ 프로급 필승 전략: '추측 문법 자유' 정보 스캔!")
    draw_wrapped(d, 680, 510, 544,
                 "• 공격 전략 (2턴 100% 문자 스캔):\n"
                 "  정답은 참인 등식이어야 하지만, '추측 제출'은 틀린 수식·연속 기호도 허용!\n"
                 "  → 초반 1~2턴에 16종 문자 전체를 중복 없이 9칸씩 밀어 넣어('123456789',\n"
                 "    '0+-×÷=^..') 단 2턴 만에 정답에 쓰인 문자 집합을 100% 해독!\n"
                 "• 수비 전략 (중복·거듭제곱 방어):\n"
                 "  같은 숫자·기호 중복(예: 2^5-16=16)이나 '=' 2개 등 변칙 등식으로 방어!",
                 fnt(13), TEXT, 8)
    img.save(os.path.join(OUT_DIR, "s3_23_equation_traffic_light.png"))

if __name__ == "__main__":
    funcs = [make_s3_01, make_s3_01_1, make_s3_01_2, make_s3_01_3, make_s3_01_4,
             make_s3_02, make_s3_03, make_s3_04, make_s3_05, make_s3_06, make_s3_07,
             make_s3_08, make_s3_09, make_s3_10, make_s3_11, make_s3_12,
             make_s3_13, make_s3_14, make_s3_15, make_s3_16, make_s3_17, make_s3_18,
             make_s3_19, make_s3_20, make_s3_21, make_s3_22, make_s3_23]
    for fn in funcs:
        fn()
    print(f"Generated {len(funcs)} Season 3 diagrams in {OUT_DIR}")
