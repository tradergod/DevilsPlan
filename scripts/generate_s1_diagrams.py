# -*- coding: utf-8 -*-
"""
Devil's Plan Season 1 (16 Games) Visual Rulebook Diagram Generator
Generates crisp 1280x760 dark-luxury Korean rule diagrams for every Season 1 game.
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

# Palette - Devil's Plan Dark Obsidian & Gold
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

def new_canvas(season_tag, match_tag, title_kr, title_en, meta_line):
    img = Image.new("RGB", (W, H), BG)
    d = ImageDraw.Draw(img)
    # Subtle top gradient bar
    d.rectangle([0, 0, W, 98], fill=(19, 23, 36))
    d.line([0, 98, W, 98], fill=GOLD_DIM, width=2)
    # Badges
    d.rounded_rectangle([32, 22, 168, 52], radius=8, fill=GOLD)
    d.text((100, 37), season_tag, fill=DARK_TEXT, font=fnt(15, True), anchor="mm")
    badge_col = CRIMSON if ("히든" in match_tag or "결승" in match_tag) else (EMERALD if "상금" in match_tag else BLUE)
    d.rounded_rectangle([180, 22, 365, 52], radius=8, fill=badge_col)
    d.text((272, 37), match_tag, fill=TEXT if badge_col != GOLD else DARK_TEXT, font=fnt(15, True), anchor="mm")
    # Title
    d.text((385, 36), f"{title_kr}  ", fill=TEXT, font=fnt(28, True), anchor="lm")
    tw = d.textlength(f"{title_kr}  ", font=fnt(28, True))
    d.text((385 + tw, 40), title_en, fill=GOLD, font=fnt(18, False), anchor="lm")
    # Meta line
    d.text((34, 76), meta_line, fill=MUTED, font=fnt(15, False), anchor="lm")
    # Footer
    d.line([32, H - 36, W - 32, H - 36], fill=BORDER, width=1)
    d.text((34, H - 18), "DEVIL'S PLAN VISUAL RULEBOOK  |  안드로이드 멀티플레이어 게임 기획·설계용 도식", fill=MUTED, font=fnt(13), anchor="lm")
    d.text((W - 34, H - 18), "SEASON 1 (2023)", fill=GOLD_DIM, font=fnt(13, True), anchor="rm")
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

def draw_arrow(d, x1, y1, x2, y2, fill=GOLD, width=3, head=10):
    d.line([x1, y1, x2, y2], fill=fill, width=width)
    ang = math.atan2(y2 - y1, x2 - x1)
    p1 = (x2 - head * math.cos(ang - 0.45), y2 - head * math.sin(ang - 0.45))
    p2 = (x2 - head * math.cos(ang + 0.45), y2 - head * math.sin(ang + 0.45))
    d.polygon([(x2, y2), p1, p2], fill=fill)

# ==========================================================
# S1-01: 바이러스 게임
# ==========================================================
def make_s1_01():
    img, d = new_canvas("SEASON 1", "1일차 메인 매치", "바이러스 게임", "The Virus Game",
                        "인원: 12명  |  장르: 사회적 추론·감염 전파 마피아  |  라운드당 30분  |  1회 한정 확진 검사소")
    # Left: 1~12 Circular Infection Ring
    draw_panel(d, [32, 118, 660, 706], "고유번호 원형 배치 (1~12번) 및 감염 전파 구조")
    cx, cy, R = 346, 422, 185
    d.ellipse([cx - R, cy - R, cx + R, cy + R], outline=BORDER, width=3)
    # Nodes
    roles_sample = {
        1: ("시민", BLUE), 2: ("연구원", EMERALD), 3: ("기자", CYAN), 4: ("시민", BLUE),
        5: ("전파위험", AMBER), 6: ("감염원!", CRIMSON), 7: ("전파위험", AMBER),
        8: ("항체", EMERALD), 9: ("광신도", PURPLE), 10: ("수사관", GOLD),
        11: ("테러", CRIMSON), 12: ("연구원", EMERALD)
    }
    coords = {}
    for i in range(1, 13):
        ang = -math.pi / 2 + (i - 1) * (2 * math.pi / 12)
        nx, ny = cx + R * math.cos(ang), cy + R * math.sin(ang)
        coords[i] = (nx, ny)
    # Infection arrows 6->5 and 6->7
    for tgt in (5, 7):
        x1, y1 = coords[6]
        x2, y2 = coords[tgt]
        mx1, my1 = x1 + (x2 - x1) * 0.28, y1 + (y2 - y1) * 0.28
        mx2, my2 = x1 + (x2 - x1) * 0.72, y1 + (y2 - y1) * 0.72
        draw_arrow(d, mx1, my1, mx2, my2, fill=CRIMSON, width=4, head=11)
    # Draw nodes
    for i in range(1, 13):
        nx, ny = coords[i]
        lbl, col = roles_sample[i]
        r = 35 if i == 6 else 30
        fill_c = (75, 22, 32) if i == 6 else PANEL2
        d.ellipse([nx - r, ny - r, nx + r, ny + r], fill=fill_c, outline=col, width=3)
        d.text((nx, ny - 7), f"{i}번", fill=TEXT, font=fnt(15, True), anchor="mm")
        d.text((nx, ny + 12), lbl, fill=col, font=fnt(10, True), anchor="mm")
    # Center callout
    d.rounded_rectangle([cx - 108, cy - 58, cx + 108, cy + 58], radius=12, fill=(38, 22, 30), outline=CRIMSON, width=2)
    d.text((cx, cy - 32), "연쇄 감염 핵심 규칙", fill=CRIMSON, font=fnt(15, True), anchor="mm")
    d.text((cx, cy - 6), "감염자 → 라운드 종료 시", fill=TEXT, font=fnt(13), anchor="mm")
    d.text((cx, cy + 14), "양옆 번호(n-1, n+1) 전파!", fill=AMBER, font=fnt(13, True), anchor="mm")
    d.text((cx, cy + 36), "감염 2라운드 후 사망 (1↔12 연결)", fill=MUTED, font=fnt(11), anchor="mm")

    # Right: 7 Roles & Win Conditions
    draw_panel(d, [684, 118, 1248, 488], "7개 정체 (총 12명) 및 특수 능력")
    roles = [
        ("테러리스트 (2)", CRIMSON, "매R 감염 1명+총알 2발+해독제 1 | 승리: 시민 전멸(+4)"),
        ("일반 시민 (4)", BLUE, "특수능력 없음 | 확진검사(1회) 추리 | 승리: 테러 제거(+1)"),
        ("항체 보유자 (1)", EMERALD, "본인 비공개! 감염 시 사망 않고 1턴 뒤 회복(치료제 재료)"),
        ("연구원 (2)", EMERALD, "서로 인지 | 항체와 접촉(30초 손잡기) → 치료제 2회 승"),
        ("기자 (1)", CYAN, "매 라운드 타인 1명 직업 확인 가능 (항체 여부는 불가)"),
        ("수사관 (1·중립)", GOLD, "매 라운드 1명 총으로 즉사 | 승리: 테러 2명 직접 사살"),
        ("광신도 (1·중립)", PURPLE, "공격 능력 없음 | 승리: 수사관의 총격으로 사망 유도!"),
    ]
    ry = 168
    for name, col, desc in roles:
        d.rounded_rectangle([700, ry, 1232, ry + 41], radius=8, fill=PANEL2, outline=col, width=1)
        d.text((712, ry + 20), name, fill=col, font=fnt(13, True), anchor="lm")
        d.text((846, ry + 20), desc, fill=TEXT, font=fnt(12), anchor="lm")
        ry += 45

    draw_panel(d, [684, 506, 1248, 706], "라운드 흐름 & 승리 조건 요약")
    steps = [("1. 사망·치료 판정", CRIMSON), ("2. 자유 대화·접촉", BLUE), ("3. 확진검사(1회)", CYAN), ("4. 비밀 능력 행사", PURPLE), ("5. 양옆 감염 전파", AMBER)]
    sx = 702
    for idx, (st, col) in enumerate(steps):
        d.rounded_rectangle([sx, 562, sx + 96, 616], radius=8, fill=PANEL2, outline=col, width=2)
        parts = st.split(" ")
        d.text((sx + 48, 578), parts[0], fill=col, font=fnt(12, True), anchor="mm")
        d.text((sx + 48, 598), " ".join(parts[1:]), fill=TEXT, font=fnt(11), anchor="mm")
        if idx < 4:
            draw_arrow(d, sx + 97, 589, sx + 108, 589, fill=GOLD, width=2, head=6)
        sx += 108
    draw_wrapped(d, 704, 632, 524,
                 "• 시민 승리: 테러리스트 2명 전원 사망 OR 치료제 2회 제조 완료\n"
                 "• 테러리스트 승리: 항체 보유자 외 시민/중립 전원 사망 & 테러 1명+ 생존\n"
                 "• 중립 단독 승리: 수사관(테러 2명 사살) / 광신도(수사관 총격 사망)",
                 fnt(13), MUTED, 4)
    img.save(os.path.join(OUT_DIR, "s1_01_virus_game.png"))

# ==========================================================
# S1-02: 협동 퍼즐
# ==========================================================
def make_s1_02():
    img, d = new_canvas("SEASON 1", "1일차 상금 매치", "협동 퍼즐", "Cooperative Puzzle",
                        "인원: 10명 (감옥 2명 제외)  |  장르: 실시간 릴레이 공간 퍼즐  |  총 10라운드 × 3분  |  목표 상금: 5,000만 원")
    draw_panel(d, [32, 118, 660, 706], "대형 회전판 & 고정 퍼즐 테이블 구조")
    cx, cy, R = 320, 428, 175
    d.ellipse([cx - R, cy - R, cx + R, cy + R], fill=(28, 36, 54), outline=GOLD, width=3)
    d.ellipse([cx - 75, cy - 75, cx + 75, cy + 75], fill=PANEL, outline=BORDER, width=2)
    d.text((cx, cy - 10), "시계 방향", fill=GOLD, font=fnt(16, True), anchor="mm")
    d.text((cx, cy + 14), "지속 회전 ↻", fill=TEXT, font=fnt(15, True), anchor="mm")
    for i in range(10):
        ang = -math.pi / 2 + i * (2 * math.pi / 10)
        px, py = cx + (R - 36) * math.cos(ang), cy + (R - 36) * math.sin(ang)
        active = (i == 2)
        d.ellipse([px - 22, py - 22, px + 22, py + 22], fill=EMERALD if active else PANEL2, outline=GOLD if active else BLUE, width=2)
        d.text((px, py), f"P{i+1}", fill=DARK_TEXT if active else TEXT, font=fnt(13, True), anchor="mm")
    # Fixed Puzzle Table at right side of wheel
    d.rounded_rectangle([512, 336, 642, 518], radius=12, fill=(42, 34, 22), outline=GOLD, width=3)
    d.text((577, 360), "고정 퍼즐 테이블", fill=GOLD, font=fnt(14, True), anchor="mm")
    # Mini polyomino pieces inside table
    d.rectangle([534, 384, 574, 424], fill=BLUE, outline=TEXT, width=1)
    d.rectangle([574, 384, 614, 404], fill=BLUE, outline=TEXT, width=1)
    d.rectangle([574, 404, 614, 444], fill=EMERALD, outline=TEXT, width=1)
    d.rectangle([534, 424, 574, 464], fill=AMBER, outline=TEXT, width=1)
    d.rectangle([574, 444, 614, 464], fill=CRIMSON, outline=TEXT, width=1)
    d.text((577, 492), "3분 타이머!", fill=CRIMSON, font=fnt(15, True), anchor="mm")
    draw_arrow(d, 470, 390, 510, 412, fill=EMERALD, width=3, head=9)

    draw_panel(d, [684, 118, 1248, 430], "진행 방식 & 10라운드 구조")
    txt = (
        "1. 제비뽑기로 회전판 10개 구역에 탑승 후 시계 방향 지속 회전.\n"
        "2. 테이블 앞에 도달한 플레이어만 팔이 닿는 짧은 시간 동안 퍼즐 조립.\n"
        "3. 회전으로 멀어지기 전 다음 순번에게 구두 브리핑으로 인수인계!\n"
        "   (예: \"오른쪽 아래에 L자 조각 넣어야 해요!\")\n"
        "4. 제한 시간 3분 내 도형 퍼즐 완성 시 회전판 정지 → 다음 라운드.\n"
        "5. 총 10라운드 연속 성공 시 상금 +5,000만 원 / 1회라도 초과 시 즉시 실패."
    )
    draw_wrapped(d, 704, 172, 524, txt, fnt(15), TEXT, 10)

    draw_panel(d, [684, 452, 1248, 706], "핵심 딜레마: 협동 상금 vs 개인 피스 욕심")
    d.rounded_rectangle([704, 508, 956, 610], radius=10, fill=(22, 48, 38), outline=EMERALD, width=2)
    d.text((830, 532), "팀 협동 보상", fill=EMERALD, font=fnt(16, True), anchor="mm")
    d.text((830, 560), "10라운드 전원 클리어 시", fill=TEXT, font=fnt(13), anchor="mm")
    d.text((830, 584), "공동 상금 +5,000만 원", fill=GOLD, font=fnt(16, True), anchor="mm")

    d.rounded_rectangle([976, 508, 1228, 610], radius=10, fill=(52, 26, 30), outline=CRIMSON, width=2)
    d.text((1102, 532), "개인 피스 보상 (함정!)", fill=CRIMSON, font=fnt(16, True), anchor="mm")
    d.text((1102, 560), "마지막 조각 완성자 기록", fill=TEXT, font=fnt(13), anchor="mm")
    d.text((1102, 584), "누적 2회 완성부터 +1피스!", fill=AMBER, font=fnt(15, True), anchor="mm")

    draw_wrapped(d, 704, 628, 524,
                 "※ 전략 포인트: 피스를 노리고 자기 차례에 마지막 조각을 맞추려 지연하면\n"
                 "   3분 초과로 팀 전체가 실패! 빠른 외곽 확정 + 실시간 음성 브리핑이 필수.",
                 fnt(13), MUTED, 6)
    img.save(os.path.join(OUT_DIR, "s1_02_cooperative_puzzle.png"))

# ==========================================================
# S1-03: 규칙 레이스
# ==========================================================
def make_s1_03():
    img, d = new_canvas("SEASON 1", "2일차 메인 매치", "규칙 레이스", "Rules Race",
                        "인원: 12명  |  장르: 커스텀 규칙 설계 주사위 레이스  |  20칸 트랙·사무소 4칸  |  1위 +3피스 / 12위 -5피스")
    draw_panel(d, [32, 118, 760, 468], "20칸 레이스 트랙 (사무소 4칸 & 감옥)")
    # Snake track 20 cells (2 rows of 10)
    offices = {4, 9, 14, 18}
    cw, ch = 64, 72
    for idx in range(20):
        n = idx + 1
        row = 0 if idx < 10 else 1
        col = idx if row == 0 else (19 - idx)
        x = 58 + col * (cw + 4)
        y = 180 + row * (ch + 44)
        is_off = n in offices
        is_start = (n == 1)
        is_goal = (n == 20)
        fc = (46, 38, 18) if is_off else ((22, 48, 34) if is_start else ((54, 24, 30) if is_goal else PANEL2))
        oc = GOLD if is_off else (EMERALD if is_start else (CRIMSON if is_goal else BORDER))
        d.rounded_rectangle([x, y, x + cw, y + ch], radius=8, fill=fc, outline=oc, width=2)
        d.text((x + cw / 2, y + 18), f"{n}칸", fill=TEXT, font=fnt(14, True), anchor="mm")
        if is_start:
            d.text((x + cw / 2, y + 46), "START", fill=EMERALD, font=fnt(12, True), anchor="mm")
        elif is_goal:
            d.text((x + cw / 2, y + 46), "GOAL", fill=CRIMSON, font=fnt(12, True), anchor="mm")
        elif is_off:
            d.text((x + cw / 2, y + 46), "사무소", fill=GOLD, font=fnt(12, True), anchor="mm")
    # Turn arrow from 10 to 11
    draw_arrow(d, 704, 254, 704, 294, fill=GOLD, width=3, head=8)
    # Prison box
    d.rounded_rectangle([58, 388, 360, 450], radius=10, fill=(48, 20, 26), outline=CRIMSON, width=2)
    d.text((209, 408), "감옥 구역 (원래 칸에 마커 유지)", fill=CRIMSON, font=fnt(14, True), anchor="mm")
    d.text((209, 432), "탈출 조건: 주사위 [탈출] 면 OR 탈출 티켓 1장", fill=TEXT, font=fnt(12), anchor="mm")
    # Office box
    d.rounded_rectangle([380, 388, 740, 450], radius=10, fill=(40, 34, 20), outline=GOLD, width=2)
    d.text((560, 408), "사무소 도착 혜택 (3중 택1)", fill=GOLD, font=fnt(14, True), anchor="mm")
    d.text((560, 432), "① 탈출권 +1  ② 추가 굴림  ③ 단체규칙 등록/수정", fill=TEXT, font=fnt(12), anchor="mm")

    # Right: Two Dice
    draw_panel(d, [784, 118, 1248, 468], "2종류 6면체 주사위 구성")
    # Normal Die
    d.text((806, 174), "일반 주사위 (기본 사용)", fill=BLUE, font=fnt(15, True))
    faces1 = [("1", BLUE), ("2", BLUE), ("2", BLUE), ("3", BLUE), ("감옥", CRIMSON), ("탈출", EMERALD)]
    for i, (fv, col) in enumerate(faces1):
        bx = 806 + i * 70
        d.rounded_rectangle([bx, 204, bx + 62, 266], radius=10, fill=PANEL2, outline=col, width=2)
        d.text((bx + 31, 235), fv, fill=col, font=fnt(18 if len(fv) == 1 else 15, True), anchor="mm")
    # Special Die
    d.text((806, 296), "특수 주사위 (규칙 발동 시 — 감옥 없음!)", fill=GOLD, font=fnt(15, True))
    faces2 = [("1", GOLD), ("2", GOLD), ("2", GOLD), ("3", AMBER), ("3", AMBER), ("3", AMBER)]
    for i, (fv, col) in enumerate(faces2):
        bx = 806 + i * 70
        d.rounded_rectangle([bx, 326, bx + 62, 388], radius=10, fill=(44, 36, 18), outline=col, width=2)
        d.text((bx + 31, 357), fv, fill=col, font=fnt(20, True), anchor="mm")
    d.text((806, 412), "기대 이동값: 일반 1.33칸(감옥 위험) vs 특수 2.33칸", fill=MUTED, font=fnt(13))

    # Bottom: Personal Rule & Piece Table
    draw_panel(d, [32, 488, 760, 706], "개인 규칙 설계 규칙 (120분 작성 · 비공개 · 글자 수 적은 순 선공)")
    d.rounded_rectangle([54, 544, 344, 612], radius=10, fill=(24, 42, 66), outline=BLUE, width=2)
    d.text((199, 566), "[조건부] 블록", fill=BLUE, font=fnt(15, True), anchor="mm")
    d.text((199, 592), "예: 누군가 감옥에 가면", fill=TEXT, font=fnt(13), anchor="mm")
    d.text((374, 578), "+", fill=GOLD, font=fnt(28, True), anchor="mm")
    d.rounded_rectangle([404, 544, 738, 612], radius=10, fill=(24, 52, 38), outline=EMERALD, width=2)
    d.text((571, 566), "[수행부] 블록 (조건부와 주어 달라야 함!)", fill=EMERALD, font=fnt(15, True), anchor="mm")
    d.text((571, 592), "예: 나는 2칸 전진한다 / 특수 주사위를 굴린다", fill=TEXT, font=fnt(13), anchor="mm")
    draw_wrapped(d, 54, 628, 686,
                 "• 핵심 시너지: 내 행동을 조건으로 삼을 수 없으므로, 연합원끼리 서로의 행동을 트리거로 엮어 연쇄 전진!\n"
                 "• 짧은 문장일수록 선공을 잡아 사무소 칸에 먼저 도착해 단체 규칙을 선점할 수 있음.",
                 fnt(13), MUTED, 5)

    draw_panel(d, [784, 488, 1248, 706], "완주 순위별 피스 정산표")
    ranks = [
        ("1위", "+3 피스", EMERALD), ("2위", "+2 피스", EMERALD), ("3위", "+1 피스", BLUE),
        ("4~9위", "변동 없음 (0)", MUTED), ("10위", "-1 피스", AMBER), ("11위", "-2 피스", CRIMSON), ("12위 (최하위)", "-5 피스 (탈락 위험!)", CRIMSON)
    ]
    ry = 538
    for r, v, col in ranks:
        d.text((808, ry), r, fill=TEXT, font=fnt(14, True))
        d.text((1000, ry), v, fill=col, font=fnt(14, True))
        ry += 22
    img.save(os.path.join(OUT_DIR, "s1_03_rules_race.png"))

# ==========================================================
# S1-04: 기억의 조각
# ==========================================================
def make_s1_04():
    img, d = new_canvas("SEASON 1", "2일차 상금 매치", "기억의 조각", "Fragments of Memory",
                        "인원: 9명  |  장르: 초대형 이미지 분할 암기 릴레이  |  암기 20분 + 작전 5분 + 10문항  |  목표 상금: 5,000만 원")
    draw_panel(d, [32, 118, 660, 706], "대형 LED 그림 3×3 분할 암기 전략 도식 (필기 전면 금지)")
    # Draw 3x3 grid over art canvas
    gx0, gy0, gw, gh = 64, 180, 564, 390
    d.rectangle([gx0, gy0, gx0 + gw, gy0 + gh], fill=(28, 34, 48), outline=GOLD, width=3)
    labels = ["P1: 좌상(간판·문자)", "P2: 중상(시계·숫자)", "P3: 우상(창문·배경)",
              "P4: 좌중(인물 복장)", "P5: 중앙(핵심 사물)", "P6: 우중(동물·소품)",
              "P7: 좌하(바닥 물건)", "P8: 중하(색상·개수)", "P9: 우하(세부 패턴)"]
    cols = [BLUE, CYAN, PURPLE, EMERALD, GOLD, AMBER, CRIMSON, BLUE, EMERALD]
    for r in range(3):
        for c in range(3):
            idx = r * 3 + c
            x = gx0 + c * (gw // 3)
            y = gy0 + r * (gh // 3)
            d.rectangle([x, y, x + gw // 3, y + gh // 3], outline=cols[idx], width=2)
            d.rounded_rectangle([x + 12, y + 46, x + gw // 3 - 12, y + 86], radius=8, fill=PANEL2, outline=cols[idx], width=1)
            d.text((x + gw // 6, y + 66), labels[idx], fill=TEXT, font=fnt(13, True), anchor="mm")
    d.text((346, 606), "20분 암기 (메모 금지) → 5분 주방 작전 타임(순서 결정)", fill=GOLD, font=fnt(15, True), anchor="mm")
    d.text((346, 636), "초반 1분 안에 인원수대로 9구역/카테고리 분담이 클리어의 핵심!", fill=MUTED, font=fnt(13), anchor="mm")

    draw_panel(d, [684, 118, 1248, 706], "10문항 단독 릴레이 & 패스(Pass) 규칙")
    flow = [
        ("STEP 1. 단독 입장", BLUE, "정해진 순서대로 1명만 중앙홀 입장 (대기자들은 문제 비공개)"),
        ("STEP 2. 문제 풀이 (Q1→Q10)", GOLD, "번호가 오를수록 극도로 지엽적·미세한 디테일 질문 출제"),
        ("정답 시: 계속 진행", EMERALD, "맞힌 플레이어가 바로 다음 문제도 이어서 풀이 가능"),
        ("모르면: 패스(Pass) 선언", CRIMSON, "오답 방지! 단, 패스한 플레이어는 즉시 제외(재도전 불가)"),
        ("다음 주자 바통 터치", CYAN, "다음 순서 플레이어가 입장해 방금 패스된 문제부터 이어서 풀이"),
        ("최종 승리 조건", GOLD, "10번 문제까지 모두 정답 시 공동 상금 +5,000만 원 적립!"),
    ]
    fy = 178
    for title, col, desc in flow:
        d.rounded_rectangle([708, fy, 1224, fy + 68], radius=10, fill=PANEL2, outline=col, width=2)
        d.text((726, fy + 22), title, fill=col, font=fnt(15, True), anchor="lm")
        d.text((726, fy + 48), desc, fill=TEXT, font=fnt(13), anchor="lm")
        fy += 82
    img.save(os.path.join(OUT_DIR, "s1_04_fragments_of_memory.png"))

# ==========================================================
# S1-05: 시크릿 넘버
# ==========================================================
def make_s1_05():
    img, d = new_canvas("SEASON 1", "3일차 메인 매치", "시크릿 넘버", "Secret Number",
                        "인원: 11명  |  장르: 비공개 숫자(1~100) 연산 추리  |  120분  |  본인 +5 / 타인 +1 / 들킴 -1")
    draw_panel(d, [32, 118, 660, 448], "연산 티켓 4종 (기본 1세트 지급 / 피스 1개로 1세트 추가 구매)")
    tickets = [
        ("+", "더하기 티켓", BLUE, "두 수의 합 공개 (단, 20 이하→'3~20', 180 이상→'180~199' 구간 보정)"),
        ("×", "곱하기 티켓", AMBER, "두 수를 곱한 값의 '일의 자리 숫자(끝자리)'만 공개"),
        ("÷", "나누기 티켓", EMERALD, "큰 수를 작은 수로 나눈 '정수 몫'만 공개 (나머지 버림)"),
        ("0", "숫자 0 티켓", PURPLE, "두 번호 사이 숫자들(본인 제외) 중 숫자 '0'이 들어간 수의 개수 공개"),
    ]
    ty = 172
    for sym, name, col, desc in tickets:
        d.rounded_rectangle([52, ty, 112, ty + 56], radius=10, fill=col)
        d.text((82, ty + 28), sym, fill=DARK_TEXT, font=fnt(28, True), anchor="mm")
        d.rounded_rectangle([122, ty, 640, ty + 56], radius=10, fill=PANEL2, outline=col, width=1)
        d.text((136, ty + 18), name, fill=col, font=fnt(14, True), anchor="lm")
        d.text((136, ty + 40), desc, fill=TEXT, font=fnt(12), anchor="lm")
        ty += 66

    draw_panel(d, [32, 466, 660, 706], "점수 산정 & 피스 증감표")
    d.rounded_rectangle([52, 520, 240, 600], radius=10, fill=(22, 50, 36), outline=EMERALD, width=2)
    d.text((146, 544), "본인 번호 정답", fill=EMERALD, font=fnt(14, True), anchor="mm")
    d.text((146, 574), "+5 점", fill=TEXT, font=fnt(22, True), anchor="mm")

    d.rounded_rectangle([252, 520, 440, 600], radius=10, fill=(24, 42, 64), outline=BLUE, width=2)
    d.text((346, 544), "타인 번호 정답", fill=BLUE, font=fnt(14, True), anchor="mm")
    d.text((346, 574), "+1 점 / 명", fill=TEXT, font=fnt(20, True), anchor="mm")

    d.rounded_rectangle([452, 520, 640, 600], radius=10, fill=(52, 22, 28), outline=CRIMSON, width=2)
    d.text((546, 544), "타인이 내 번호 적중", fill=CRIMSON, font=fnt(14, True), anchor="mm")
    d.text((546, 574), "-1 점 / 명", fill=TEXT, font=fnt(20, True), anchor="mm")

    d.text((346, 636), "최종 총점 정산:  6점 이상 (+1피스)  |  5점 (0)  |  4점 이하 (-1피스)  |  최하위 (-3피스)",
           fill=GOLD, font=fnt(14, True), anchor="mm")
    d.text((346, 668), "※ 콘택트룸 입장 시 두 사람이 반드시 같은 종류 티켓 각 1장씩 제출!", fill=MUTED, font=fnt(13), anchor="mm")

    # Right: 3-player triangular system of equations example
    draw_panel(d, [684, 118, 1248, 706], "초보자 핵심 필승법: 3인 삼각 연립방정식")
    pA, pB, pC = (966, 232), (806, 444), (1126, 444)
    d.line([pA, pB], fill=BLUE, width=4)
    d.line([pB, pC], fill=EMERALD, width=4)
    d.line([pC, pA], fill=AMBER, width=4)
    for (px, py), name, val, col in [(pA, "A (?)", "= 30", BLUE), (pB, "B (?)", "= 45", EMERALD), (pC, "C (?)", "= 65", AMBER)]:
        d.ellipse([px - 44, py - 44, px + 44, py + 44], fill=PANEL2, outline=col, width=3)
        d.text((px, py - 10), name, fill=TEXT, font=fnt(16, True), anchor="mm")
        d.text((px, py + 16), val, fill=GOLD, font=fnt(15, True), anchor="mm")
    d.rounded_rectangle([778, 314, 898, 348], radius=8, fill=PANEL, outline=BLUE, width=2)
    d.text((838, 331), "A + B = 75", fill=BLUE, font=fnt(14, True), anchor="mm")
    d.rounded_rectangle([1034, 314, 1154, 348], radius=8, fill=PANEL, outline=AMBER, width=2)
    d.text((1094, 331), "A + C = 95", fill=AMBER, font=fnt(14, True), anchor="mm")
    d.rounded_rectangle([900, 428, 1032, 462], radius=8, fill=PANEL, outline=EMERALD, width=2)
    d.text((966, 445), "B + C = 110", fill=EMERALD, font=fnt(14, True), anchor="mm")

    d.rounded_rectangle([710, 514, 1222, 682], radius=12, fill=PANEL2, outline=GOLD, width=2)
    draw_wrapped(d, 728, 530, 476,
                 "① 세 식을 모두 더하면: 2(A + B + C) = 75 + 110 + 95 = 280\n"
                 "② 따라서 A + B + C = 140 → 단번에 A=30, B=45, C=65 확정!\n"
                 "③ 주의(배신 리스크): 신뢰 없는 상대에게 내 번호가 새어나가면\n"
                 "   다수 연합에게 '-1점 × 다수' 집중 포화를 맞아 탈락 위험!\n"
                 "   ×·÷ 티켓으로 상대 거짓말 여부를 교차 검증하라!",
                 fnt(13), TEXT, 8)
    img.save(os.path.join(OUT_DIR, "s1_05_secret_number.png"))

# ==========================================================
# S1-06: 워드 타워
# ==========================================================
def make_s1_06():
    img, d = new_canvas("SEASON 1", "3일차 상금 매치", "워드 타워", "Word Tower",
                        "인원: 7명  |  장르: 알파벳 큐브 단어 조합 협동  |  3라운드 × 10분  |  목표 상금: 1억 원")
    draw_panel(d, [32, 118, 700, 706], "워드 타워 수직 적층 예시 (주제: 과일 / 큐브 100% 소진 필수!)")
    words = [("K I W I", EMERALD, "희귀문자 K·W 선소거!"), ("A P P L E", BLUE, "모음·자음 균형 배치"), ("P E A R", AMBER, "잔여 큐브 0개 완성")]
    wx = 104
    for w_str, col, note in words:
        letters = w_str.split()
        base_y = 560
        d.rounded_rectangle([wx - 24, base_y + 10, wx + 84, base_y + 36], radius=6, fill=PANEL2, outline=GOLD, width=2)
        d.text((wx + 30, base_y + 23), "개인 매트", fill=GOLD, font=fnt(12, True), anchor="mm")
        for idx, ch in enumerate(reversed(letters)):
            cy = base_y - (idx + 1) * 58
            d.rounded_rectangle([wx, cy, wx + 60, cy + 52], radius=8, fill=PANEL2, outline=col, width=3)
            d.text((wx + 30, cy + 26), ch, fill=TEXT, font=fnt(24, True), anchor="mm")
        d.text((wx + 30, 624), note, fill=col, font=fnt(13, True), anchor="mm")
        wx += 200
    d.rounded_rectangle([62, 650, 670, 688], radius=8, fill=(46, 24, 30), outline=CRIMSON, width=1)
    d.text((366, 669), "핵심 제약: 주어진 알파벳 큐브 단 1개도 남기지 말고 인원수만큼 단어 완성!", fill=CRIMSON, font=fnt(14, True), anchor="mm")

    draw_panel(d, [724, 118, 1248, 706], "진행 절차 & 필승 전략")
    items = [
        ("라운드 구성", GOLD, "총 3라운드 연속 도전, 라운드당 제한 시간 10분.\n3라운드 모두 성공 시 공동 상금 +1억 원 적립!"),
        ("필수 완료 조건", EMERALD, "① 제시된 주제(동물·국가·음식 등)에 정확히 부합하는 단어\n② 참가자 수(7명) = 완성된 워드 타워 개수(7개)\n③ 지급된 알파벳 큐브 100% 전량 사용 (잔여 0개)"),
        ("핵심 파훼법 1: 희귀 철자 선소거", BLUE, "Q, Z, X, J, K, W, V 등 희귀 알파벳이 들어가는 단어부터\n먼저 확정해 덜어내면 남은 조합의 경우의 수가 급감함."),
        ("핵심 파훼법 2: 모음/자음 재고 관리", AMBER, "1명이 중앙 인벤토리 관리자가 되어 남은 모음(A,E,I,O,U)\n비율을 실시간 점검해야 후반부 '자음만 남는 막힘' 방지."),
    ]
    iy = 178
    for title, col, body in items:
        d.rounded_rectangle([744, iy, 1228, iy + 114], radius=10, fill=PANEL2, outline=col, width=2)
        d.text((760, iy + 22), title, fill=col, font=fnt(15, True), anchor="lm")
        draw_wrapped(d, 760, iy + 44, 452, body, fnt(13), TEXT, 6)
        iy += 126
    img.save(os.path.join(OUT_DIR, "s1_06_word_tower.png"))

# ==========================================================
# S1-07: 동물원
# ==========================================================
def make_s1_07():
    img, d = new_canvas("SEASON 1", "4일차 메인 매치", "동물원", "Zoo",
                        "인원: 9명  |  장르: 5×5 중력 보드 + 비공개 역경매  |  5종 동물·30크레딧·5라운드")
    draw_panel(d, [32, 118, 560, 706], "5×5 중력 보드판 (위→아래 낙하 · 3마리 연속 조합)")
    animals = {"사": ("사자", AMBER), "코": ("코끼리", BLUE), "앵": ("앵무", EMERALD), "뱀": ("뱀", PURPLE), "원": ("원숭이", CRIMSON)}
    grid = [
        [None, None, None, None, None],
        [None, "뱀", None, None, None],
        ["원", "사", "코", None, None],
        ["뱀", "코", "앵", "사", None],
        ["사", "앵", "원", "코", "뱀"],
    ]
    gx0, gy0, cs = 72, 196, 86
    for c in range(5):
        draw_arrow(d, gx0 + c * cs + cs // 2, 166, gx0 + c * cs + cs // 2, 190, fill=GOLD_DIM, width=2, head=6)
    for r in range(5):
        for c in range(5):
            x, y = gx0 + c * cs, gy0 + r * cs
            val = grid[r][c]
            hl = (r == 4 and c in (1, 2, 3)) or (r == 3 and c == 1) or (r == 2 and c == 2)
            # Highlight (3,1)코 - (4,1)앵? Let's highlight diagonal (2,2)코-(3,2)앵-(4,2)원!
            hl = (c == 2 and r in (2, 3, 4))
            d.rectangle([x, y, x + cs - 4, y + cs - 4], fill=(46, 38, 18) if hl else PANEL2, outline=GOLD if hl else BORDER, width=3 if hl else 1)
            if val:
                nm, col = animals[val]
                d.ellipse([x + 14, y + 10, x + cs - 18, y + cs - 26], fill=col)
                d.text((x + cs // 2 - 2, y + 35), val, fill=DARK_TEXT, font=fnt(18, True), anchor="mm")
                d.text((x + cs // 2 - 2, y + 68), nm, fill=TEXT, font=fnt(11, True), anchor="mm")
    d.text((296, 650), "예시: 내 조합 [코끼리-앵무새-원숭이] 3연속 달성 (+1점)", fill=GOLD, font=fnt(14, True), anchor="mm")
    d.text((296, 676), "가로·세로·대각선·역방향 모두 인정  |  개인 조건 달성 시 ×2배!", fill=MUTED, font=fnt(12), anchor="mm")

    draw_panel(d, [584, 118, 1248, 444], "핵심 메커니즘: 비공개 역경매 (총 5라운드 · 30크레딧)")
    # Group A vs Group B
    d.rounded_rectangle([608, 174, 904, 306], radius=10, fill=(50, 24, 30), outline=CRIMSON, width=2)
    d.text((756, 198), "A그룹 타일 4개 (과열!)", fill=CRIMSON, font=fnt(15, True), anchor="mm")
    d.text((756, 228), "[사자, 사자, 뱀, 원숭이]", fill=TEXT, font=fnt(13), anchor="mm")
    d.text((756, 256), "총 입찰액: 24 크레딧", fill=CRIMSON, font=fnt(16, True), anchor="mm")
    d.text((756, 284), "→ 패배! 타일 소멸 + 크레딧 몰수", fill=MUTED, font=fnt(12), anchor="mm")

    d.rounded_rectangle([928, 174, 1224, 306], radius=10, fill=(22, 50, 38), outline=EMERALD, width=2)
    d.text((1076, 198), "B그룹 타일 4개 (낙찰!)", fill=EMERALD, font=fnt(15, True), anchor="mm")
    d.text((1076, 228), "[코끼리, 앵무새, 원숭이, 뱀]", fill=TEXT, font=fnt(13), anchor="mm")
    d.text((1076, 256), "총 입찰액: 8 크레딧 (더 적음!)", fill=EMERALD, font=fnt(16, True), anchor="mm")
    d.text((1076, 284), "→ 그룹 내 최고 입찰자(5크레딧)가 배치!", fill=GOLD, font=fnt(12, True), anchor="mm")

    draw_wrapped(d, 608, 326, 616,
                 "• 역경매 공식: ① 두 그룹 중 총 입찰액이 '더 적은' 그룹이 승리!\n"
                 "               ② 승리한 그룹 안에서 '가장 많이' 입찰한 1명이 타일 4개를 보드에 배치!\n"
                 "• 올페이(All-Pay): 낙찰 실패해도 입찰한 크레딧은 즉시 차감 (양도 불가).\n"
                 "• 유찰: 양 그룹 총액 동률 OR 승리 그룹 내 최고 입찰자 동률 시 전액 환불 후 재경매.",
                 fnt(13), TEXT, 7)

    draw_panel(d, [584, 464, 1248, 706], "초기 세팅 & 승리 전략")
    draw_wrapped(d, 608, 518, 616,
                 "• 5종 동물 (뱀·앵무새·코끼리·사자·원숭이) 중 3마리 순서 조합을 비밀 제출\n"
                 "  (단, 3장 중 1장만 타인에게 공개 / 나머지 2장·순서·개인 조건은 비공개).\n"
                 "• 개인 조건 카드: 예) '보드 위 사자가 원숭이보다 많으면 최종 점수 2배'.\n"
                 "• 핵심 심리전: 인기 그룹에 소문을 퍼뜨려 과열(총액 폭증)을 유도하고,\n"
                 "  비인기 그룹에 단독 소액 입찰해 타일 4개 배치권을 독식하는 것이 필승 공식!",
                 fnt(14), TEXT, 9)
    img.save(os.path.join(OUT_DIR, "s1_07_zoo.png"))

# ==========================================================
# S1-08: 양팔 저울
# ==========================================================
def make_s1_08():
    img, d = new_canvas("SEASON 1", "4일차 상금 매치", "양팔 저울", "Scale Game",
                        "인원: 7명 (3개 방 소통 차단 분리)  |  장르: 비언어 연립방정식 무게 추론  |  목표 상금: 1억 원")
    draw_panel(d, [32, 118, 640, 440], "5색 광물 10개 (각 1~20g 서로 다른 자연수)")
    gems = [("빨강 (초기 공개)", CRIMSON, "7g × 2"), ("노랑", AMBER, "?g × 2"), ("초록", EMERALD, "?g × 2"), ("파랑", BLUE, "?g × 2"), ("보라", PURPLE, "?g × 2")]
    gx = 58
    for nm, col, wt in gems:
        d.rounded_rectangle([gx, 178, gx + 106, 300], radius=12, fill=PANEL2, outline=col, width=2)
        d.polygon([(gx + 53, 198), (gx + 83, 224), (gx + 53, 256), (gx + 23, 224)], fill=col)
        d.text((gx + 53, 272), nm.split()[0], fill=TEXT, font=fnt(13, True), anchor="mm")
        d.text((gx + 53, 289), wt, fill=GOLD if "7g" in wt else MUTED, font=fnt(12, True), anchor="mm")
        gx += 114
    # Balance scale illustration
    d.line([180, 396, 492, 396], fill=GOLD, width=4)
    d.polygon([(336, 396), (316, 424), (356, 424)], fill=GOLD_DIM)
    d.rounded_rectangle([140, 336, 260, 386], radius=8, fill=PANEL2, outline=CRIMSON, width=2)
    d.text((200, 361), "빨(7) + 빨(7)", fill=TEXT, font=fnt(13, True), anchor="mm")
    d.rounded_rectangle([412, 336, 532, 386], radius=8, fill=PANEL2, outline=BLUE, width=2)
    d.text((472, 361), "파(?) + 노(?)", fill=TEXT, font=fnt(13, True), anchor="mm")
    d.text((336, 358), "= 수평!", fill=EMERALD, font=fnt(15, True), anchor="mm")

    draw_panel(d, [32, 460, 640, 706], "3개 독립 공간 분리 (대화·메모 전달 전면 차단)")
    rooms = [("주방 (3명)", BLUE), ("정비실 (2명)", EMERALD), ("딜러룸 (2명)", AMBER)]
    rx = 58
    for rnm, col in rooms:
        d.rounded_rectangle([rx, 520, rx + 174, 622], radius=12, fill=PANEL2, outline=col, width=2)
        d.text((rx + 87, 554), rnm, fill=col, font=fnt(16, True), anchor="mm")
        d.text((rx + 87, 588), "음성·대면 소통 불가", fill=CRIMSON, font=fnt(12), anchor="mm")
        rx += 192
    d.text((336, 660), "오직 '양팔 저울 누적 측정 기록'만으로 타 팀의 의도를 해석해 무게 확정!", fill=GOLD, font=fnt(14, True), anchor="mm")

    draw_panel(d, [664, 118, 1248, 706], "추론 예시 & 공략 프로토콜")
    draw_wrapped(d, 686, 178, 540,
                 "■ 추론 시뮬레이션 (초기 힌트: 빨강 = 7g)\n"
                 "  • 1차 계량 (주방): [빨+빨] = [파+노] (수평!) → 파 + 노 = 14\n"
                 "  • 2차 계량 (정비실): [파] > [빨+초] → 파 > 7 + 초 (초 ≥ 1 → 파 ≥ 9)\n"
                 "  • 3차 계량 (딜러룸): [보] = [빨+노] → 보 = 7 + 노\n"
                 "  → 자연수 1~20g 중복 불가 조건과 연립해 5색 전체 무게를 유일 해로 확정!\n\n"
                 "■ 핵심 성공 전략\n"
                 "  1. 분리 직전 '사전 측정 프로토콜' 합의:\n"
                 "     어느 방이 크기 서열을 먼저 잡을지, 어떤 순서로 수평(=)을 맞출지 약속.\n"
                 "  2. 부등호(>, <)보다 수평(=) 방정식 우선 확보:\n"
                 "     수평 식 1개가 해의 후보군을 수십 배 빠르게 압축함.\n"
                 "  3. 최종 미션: 추리한 무게로 메인 저울 균형을 완벽히 맞추면 +1억 원!",
                 fnt(14), TEXT, 10)
    img.save(os.path.join(OUT_DIR, "s1_08_scale_game.png"))

# ==========================================================
# S1-09: 땅따먹기
# ==========================================================
def make_s1_09():
    img, d = new_canvas("SEASON 1", "5일차 메인 매치", "땅따먹기", "Laying Grass",
                        "인원: 9명  |  장르: 30×30 대형 보드 폴리오미노 최대 정사각형  |  9라운드 + 1×1 피스 구매")
    draw_panel(d, [32, 118, 632, 706], "30×30 격자판 확대 예시: 최대 정사각형 & 면 접촉 규칙")
    gx0, gy0, cs = 66, 176, 46
    # 11x10 zoomed grid
    p1_cells = {(1,1),(1,2),(1,3),(1,4),(1,5), (2,1),(2,2),(2,3),(2,4),(2,5),
                (3,1),(3,2),(3,3),(3,4),(3,5), (4,1),(4,2),(4,3),(4,4),(4,5),
                (5,1),(5,2),(5,3),(5,4),(5,5), (2,6),(3,6)}
    p2_cells = {(6,6),(6,7),(6,8),(7,6),(7,7),(7,8),(8,7),(8,8)}
    specials = {(3,7): ("피스", GOLD), (7,3): ("돌", CRIMSON), (1,8): ("쿠폰", BLUE), (8,2): ("강탈", PURPLE)}
    for r in range(10):
        for c in range(11):
            x, y = gx0 + c * cs, gy0 + r * cs
            fc = PANEL2
            oc = BORDER
            if (r, c) in p1_cells:
                fc = (32, 115, 72)
                oc = EMERALD
            elif (r, c) in p2_cells:
                fc = (34, 68, 128)
                oc = BLUE
            d.rectangle([x, y, x + cs - 2, y + cs - 2], fill=fc, outline=oc, width=1)
            if (r, c) in specials:
                lbl, col = specials[(r, c)]
                d.rounded_rectangle([x + 3, y + 3, x + cs - 5, y + cs - 5], radius=6, fill=(44, 34, 24), outline=col, width=2)
                d.text((x + cs // 2 - 1, y + cs // 2 - 1), lbl, fill=col, font=fnt(12, True), anchor="mm")
    # Highlight 5x5 max square
    d.rectangle([gx0 + 1 * cs - 2, gy0 + 1 * cs - 2, gx0 + 6 * cs, gy0 + 6 * cs], outline=GOLD, width=4)
    d.rounded_rectangle([gx0 + 1 * cs + 26, gy0 + 3 * cs, gx0 + 6 * cs - 26, gy0 + 4 * cs], radius=8, fill=(20, 24, 36), outline=GOLD, width=2)
    d.text((gx0 + 3.5 * cs, gy0 + 3.5 * cs), "최대 정사각형 5×5!", fill=GOLD, font=fnt(14, True), anchor="mm")
    # Vertex contact note
    d.text((332, 656), "배치 규칙: 내 타일과는 '면 접촉' 필수 / 상대 타일과는 '면 접촉 금지' (꼭짓점만 허용)", fill=TEXT, font=fnt(13, True), anchor="mm")
    d.text((332, 680), "특수칸: 상하좌우 4면을 내 영역으로 감싸면 능력 발동!", fill=AMBER, font=fnt(13), anchor="mm")

    draw_panel(d, [656, 118, 1248, 396], "특수칸 4종 & 타일 바꾸기 쿠폰")
    sp_list = [
        ("타일 바꾸기 쿠폰 칸", BLUE, "쿠폰 +1장 (쿠폰 사용 시 대기열 뒤 5개 중 원하는 타일 1개 선택)"),
        ("피스 칸", GOLD, "피스 +1개 즉시 획득"),
        ("돌멩이 칸", CRIMSON, "원하는 빈칸에 돌 배치 (인접 칸 배치 불가! 피스 1개로 제거 가능)"),
        ("강탈 칸", PURPLE, "상대 영역의 잔디 타일 1개를 빼앗아 내 영역으로 전환"),
    ]
    sy = 172
    for nm, col, desc in sp_list:
        d.rounded_rectangle([676, sy, 1228, sy + 46], radius=8, fill=PANEL2, outline=col, width=1)
        d.text((690, sy + 14), nm, fill=col, font=fnt(14, True), anchor="lm")
        d.text((690, sy + 34), desc, fill=TEXT, font=fnt(12), anchor="lm")
        sy += 53

    draw_panel(d, [656, 416, 1248, 706], "최대 정사각형 크기별 피스 정산표 + 9R 후 추가 구매")
    sq_rows = [("2×2", "-3 피스", CRIMSON), ("3×3", "-2 피스", CRIMSON), ("4×4", "-1 피스", AMBER),
               ("5×5", "0 (변동없음)", MUTED), ("6×6", "+1 피스", BLUE), ("7×7", "+2 피스", EMERALD), ("8×8 이상", "+3 피스", GOLD)]
    qx = 678
    for sz, rew, col in sq_rows:
        d.rounded_rectangle([qx, 474, qx + 74, 566], radius=8, fill=PANEL2, outline=col, width=2)
        d.text((qx + 37, 498), sz, fill=TEXT, font=fnt(13, True), anchor="mm")
        d.text((qx + 37, 536), rew.split()[0], fill=col, font=fnt(15, True), anchor="mm")
        qx += 79
    draw_wrapped(d, 678, 588, 550,
                 "• 단독 우승 보상: 가장 큰 정사각형 완성자 1명에게 +3 피스 추가 지급!\n"
                 "• 9라운드 종료 후: 피스 1개당 1×1 잔디 타일 1개를 무제한 구매 가능\n"
                 "  → 정사각형 내부의 빈 구멍 1~2칸을 메워 6×6(+1) · 단독우승(+3) 역전 노리기!",
                 fnt(13), TEXT, 8)
    img.save(os.path.join(OUT_DIR, "s1_09_laying_grass.png"))

# ==========================================================
# S1-10: 몽타주
# ==========================================================
def make_s1_10():
    img, d = new_canvas("SEASON 1", "5일차 상금 매치", "몽타주", "Montage",
                        "인원: 6명  |  장르: 3초 간격 인물 중복 기억 협동  |  5라운드 · 공유 벌점 10점  |  목표 상금: 1억 원")
    draw_panel(d, [32, 118, 1248, 412], "3초 간격 연속 인물 송출 & 중복 탐지 흐름")
    cards = [("#14", "안경·금발 여성", BLUE, "최초 등장"), ("#15", "수염·중년 남성", MUTED, "신규"), ("...", "16장의 사진 통과", BORDER, "기억 유지"), ("#32", "안경·금발 여성", EMERALD, "중복! 3초 내 부저!")]
    cx = 64
    for idx, (num, desc, col, tag) in enumerate(cards):
        d.rounded_rectangle([cx, 178, cx + 250, 382], radius=12, fill=PANEL2, outline=col, width=3 if idx in (0, 3) else 1)
        d.text((cx + 125, 206), num, fill=col, font=fnt(20, True), anchor="mm")
        # Minimalist portrait icon
        d.ellipse([cx + 93, 228, cx + 157, 292], fill=(48, 56, 78), outline=col, width=2)
        d.arc([cx + 75, 286, cx + 175, 344], 180, 360, fill=col, width=3)
        d.text((cx + 125, 326), desc, fill=TEXT, font=fnt(14, True), anchor="mm")
        d.rounded_rectangle([cx + 30, 346, cx + 220, 372], radius=6, fill=col if idx == 3 else PANEL)
        d.text((cx + 125, 359), tag, fill=DARK_TEXT if idx == 3 else col, font=fnt(12, True), anchor="mm")
        if idx < 3:
            draw_arrow(d, cx + 254, 280, cx + 296, 280, fill=GOLD, width=3, head=9)
        cx += 302

    draw_panel(d, [32, 434, 632, 706], "판정 규칙 & 실패 조건")
    draw_wrapped(d, 54, 492, 558,
                 "• 정답 (중복 사진 3초 내 부저): 가장 먼저 누른 1명 피스 +1개!\n"
                 "• 오답 (신규 사진에 실수로 부저): 팀 공유 벌점 +1점\n"
                 "  → 전 라운드 누적 벌점 10점 도달 시 즉시 실패!\n"
                 "• 미응답 (중복 사진을 3초 내 못 누름): 단 1번이라도 즉시 실패!\n"
                 "• 5라운드 전원 통과 시: 공동 상금 +1억 원 적립!",
                 fnt(14), TEXT, 10)

    draw_panel(d, [656, 434, 1248, 706], "6인 분산 기억 전략 (카테고리 분할)")
    cats = [("P1: 청년 남성", BLUE), ("P2: 중·노년 남성", CYAN), ("P3: 안경·모자 착용", GOLD),
            ("P4: 청년 여성", EMERALD), ("P5: 중·노년 여성", PURPLE), ("P6: 특수 헤어·배경", AMBER)]
    for i, (cn, col) in enumerate(cats):
        r, c = divmod(i, 2)
        bx, by = 680 + c * 276, 492 + r * 54
        d.rounded_rectangle([bx, by, bx + 260, by + 42], radius=8, fill=PANEL2, outline=col, width=2)
        d.text((bx + 130, by + 21), cn, fill=col, font=fnt(14, True), anchor="mm")
    d.text((952, 668), "※ 미응답=즉사 / 오답=10회 허용 → 70% 이상 확신 시 과감히 누르기!", fill=AMBER, font=fnt(13, True), anchor="mm")
    img.save(os.path.join(OUT_DIR, "s1_10_montage.png"))

# ==========================================================
# S1-11: 블라인드 오목
# ==========================================================
def make_s1_11():
    img, d = new_canvas("SEASON 1", "5일차 히든 스테이지", "블라인드 오목", "Blind Gomoku",
                        "인원: 1인 vs AI  |  입장: 감옥 금고(비번 2024 / NEXT YEAR)  |  올인 도전: 승 +10피스 / 패 즉시 탈락")
    draw_panel(d, [32, 118, 636, 706], "15×15 오목판 (겉면 7색 무작위 — 흑백 구분 불가!)")
    gx0, gy0, step = 80, 174, 34
    board_w = step * 14
    d.rectangle([gx0 - 16, gy0 - 16, gx0 + board_w + 16, gy0 + board_w + 16], fill=(42, 34, 24), outline=GOLD, width=2)
    for i in range(15):
        d.line([gx0 + i * step, gy0, gx0 + i * step, gy0 + board_w], fill=(120, 102, 74), width=1)
        d.line([gx0, gy0 + i * step, gx0 + board_w, gy0 + i * step], fill=(120, 102, 74), width=1)
    seven = [(230,68,86), (245,140,40), (245,215,66), (46,204,113), (74,158,255), (165,105,255), (240,120,190)]
    stones = [(7,7,0,True),(7,8,4,False),(8,8,3,True),(6,6,2,False),(9,9,5,True),(6,8,1,False),(10,10,6,True),(5,7,0,False),(11,11,2,True)]
    for r, c, ci, is_blk in stones:
        sx, sy = gx0 + c * step, gy0 + r * step
        d.ellipse([sx - 13, sy - 13, sx + 13, sy + 13], fill=seven[ci], outline=TEXT, width=2)
        d.text((sx, sy), "●" if is_blk else "○", fill=(20,20,20) if is_blk else (250,250,250), font=fnt(11, True), anchor="mm")
    d.text((334, 682), "실전에서는 위 기호(●/○)가 전혀 안 보임! 오직 7가지 겉색만 노출됨", fill=CRIMSON, font=fnt(13, True), anchor="mm")

    draw_panel(d, [660, 118, 1248, 390], "블라인드 바둑돌 단면 구조 (겉면 vs 밑면)")
    # Stone 1
    d.ellipse([720, 186, 840, 306], fill=CRIMSON, outline=GOLD, width=3)
    d.text((780, 246), "겉면\n(7색 랜덤)", fill=TEXT, font=fnt(15, True), anchor="mm")
    draw_arrow(d, 854, 246, 926, 246, fill=GOLD, width=3, head=9)
    d.text((890, 224), "종료 시\n뒤집기", fill=GOLD, font=fnt(12, True), anchor="mm")
    d.ellipse([940, 186, 1060, 306], fill=(22, 22, 26), outline=TEXT, width=3)
    d.text((1000, 246), "밑면\n흑(플레이어)", fill=TEXT, font=fnt(14, True), anchor="mm")
    d.ellipse([1088, 186, 1208, 306], fill=(240, 240, 245), outline=GOLD, width=3)
    d.text((1148, 246), "밑면\n백(AI)", fill=DARK_TEXT, font=fnt(14, True), anchor="mm")
    d.text((954, 344), "※ 3·3, 4·4 등 금수 제한 없음! 가로·세로·대각선 먼저 5목 시 승리", fill=AMBER, font=fnt(14, True), anchor="mm")

    draw_panel(d, [660, 412, 1248, 706], "감옥 금고 해금 & 필승 전략")
    draw_wrapped(d, 682, 468, 544,
                 "• 해금 과정: 피스 홈 조합 키워드 'NEXT YEAR' → 감옥 콘센트 금고 비번 '2024'\n"
                 "• 도전 리스크: 하루 1명 단독 도전, 보유 피스 전부 올인!\n"
                 "  - 승리: 걸었던 피스 반환 + 보상 피스 +10개 추가 획득\n"
                 "  - 패배: 피스 전액 몰수 & 즉시 탈락\n\n"
                 "• 핵심 공략 (AI 격파법):\n"
                 "  1. 속전속결! 수가 25수를 넘어가면 완벽한 기억력의 AI가 압도적으로 유리.\n"
                 "  2. 금수가 없으므로 초반 15~20수 안에 공격적인 4·3 / 열린 3-3으로 승부!\n"
                 "  3. 개별 좌표가 아닌 내 돌 군집의 '도형(삼각형·십자)' 덩어리로 기억(청킹).",
                 fnt(13), TEXT, 8)
    img.save(os.path.join(OUT_DIR, "s1_11_blind_gomoku.png"))

# ==========================================================
# S1-12: 수식 하이로우
# ==========================================================
def make_s1_12():
    img, d = new_canvas("SEASON 1", "6일차 메인 매치", "수식 하이로우", "Equation High-Low",
                        "인원: 7명 (TOP 3 남을 때까지)  |  1피스 = 5칩  |  52장 덱 + 공통기호(+,-,÷)  |  하이(20) · 로우(1) · 스윙")
    draw_panel(d, [32, 118, 660, 418], "52장 메인 덱 & 상시 보유 공통 기호")
    # Common ops
    d.text((54, 174), "전원 상시 보유 공통 기호:", fill=MUTED, font=fnt(14, True))
    for i, op in enumerate(["+", "-", "÷"]):
        bx = 246 + i * 64
        d.rounded_rectangle([bx, 160, bx + 50, 206], radius=8, fill=PANEL2, outline=GOLD, width=2)
        d.text((bx + 25, 183), op, fill=GOLD, font=fnt(24, True), anchor="mm")
    # Deck breakdown
    d.rounded_rectangle([54, 224, 380, 396], radius=10, fill=PANEL2, outline=BLUE, width=2)
    d.text((217, 246), "숫자 카드 44장 (0~10 × 4등급)", fill=BLUE, font=fnt(14, True), anchor="mm")
    tiers = [("금 (Gold)", GOLD), ("은 (Silver)", (200,208,220)), ("동 (Bronze)", (205,127,50)), ("흑 (Black)", (100,110,130))]
    ty = 272
    for tnm, col in tiers:
        d.rounded_rectangle([76, ty, 358, ty + 24], radius=5, fill=PANEL, outline=col, width=1)
        d.text((217, ty + 12), f"{tnm}  (0~10 각 1장)", fill=col, font=fnt(12, True), anchor="mm")
        ty += 29
    d.rounded_rectangle([398, 224, 640, 396], radius=10, fill=PANEL2, outline=PURPLE, width=2)
    d.text((519, 248), "특수 기호 카드 8장", fill=PURPLE, font=fnt(14, True), anchor="mm")
    d.rounded_rectangle([418, 274, 620, 326], radius=8, fill=PANEL, outline=EMERALD, width=2)
    d.text((519, 290), "√ (루트) × 4장", fill=EMERALD, font=fnt(15, True), anchor="mm")
    d.text((519, 312), "숫자 1개 적용 + 추가 드로우", fill=TEXT, font=fnt(11), anchor="mm")
    d.rounded_rectangle([418, 336, 620, 388], radius=8, fill=PANEL, outline=CRIMSON, width=2)
    d.text((519, 352), "× (곱하기) × 4장", fill=CRIMSON, font=fnt(15, True), anchor="mm")
    d.text((519, 374), "공통기호 1장 버림 + 추가 드로우", fill=TEXT, font=fnt(11), anchor="mm")

    draw_panel(d, [32, 438, 660, 706], "라운드 진행 (히든 1장 + 오픈 3장 = 숫자 4장)")
    steps = ["기본 칩 1개\n(앤티)", "히든 1장 +\n오픈 2장 지급", "1차 베팅\n(콜/레이즈/폴드)", "오픈 1장 추가\n& 최종 베팅", "마커 동시 공개\n(하이/로우/스윙)"]
    sx = 48
    for i, st in enumerate(steps):
        d.rounded_rectangle([sx, 500, sx + 106, 586], radius=10, fill=PANEL2, outline=GOLD if i == 4 else BLUE, width=2)
        d.text((sx + 53, 543), st, fill=TEXT, font=fnt(12, True), anchor="mm")
        if i < 4:
            draw_arrow(d, sx + 108, 543, sx + 120, 543, fill=GOLD, width=2, head=6)
        sx += 120
    d.text((346, 630), "동률(타이브레이커): 사용 카드의 숫자 크기 및 등급 서열 [금 > 은 > 동 > 흑] 판정!", fill=GOLD, font=fnt(14, True), anchor="mm")
    d.text((346, 662), "칩 0개 즉시 탈락 → 최후의 3인이 남을 때까지 진행!", fill=CRIMSON, font=fnt(14, True), anchor="mm")

    draw_panel(d, [684, 118, 1248, 706], "승부 선언 3종 (하이 · 로우 · 스윙) 및 수식 예시")
    modes = [
        ("하이 (HIGH)", CRIMSON, "목표: 20에 가장 가까운 수식 → 팟 절반 획득\n예: × 카드 획득 시  [8 × 2 + 4 - 0 = 20] 정타!"),
        ("로우 (LOW)", BLUE, "목표: 1에 가장 가까운 수식 → 팟 절반 획득\n예: 기본 기호(+,-,÷)  [8 ÷ 4 + 5 - 6 = 1] 정타!"),
        ("스윙 (SWING)", GOLD, "하이 & 로우 양쪽 마커 동시 제출 → 팟 전액 독식!\n단, 양쪽 모두 단독 1위 해야 성공 (하나라도 지면 실패!)"),
    ]
    my = 180
    for title, col, desc in modes:
        d.rounded_rectangle([706, my, 1226, my + 116], radius=12, fill=PANEL2, outline=col, width=2)
        d.text((726, my + 24), title, fill=col, font=fnt(17, True), anchor="lm")
        draw_wrapped(d, 726, my + 48, 480, desc, fnt(13), TEXT, 8)
        my += 130
    d.rounded_rectangle([706, 574, 1226, 686], radius=10, fill=(36, 30, 18), outline=AMBER, width=1)
    draw_wrapped(d, 722, 590, 486,
                 "★ 핵심 전략: 기본 기호가 +, -, ÷라서 자연스럽게 '로우(1)'에 인원이 과밀!\n"
                 "  '×' 카드를 뽑아 '하이(20)'를 단독 선점하면 안전하게 팟 절반을 독식.\n"
                 "  동률 시 금>은>동>흑 등급 판정을 항상 계산하라!",
                 fnt(13), AMBER, 7)
    img.save(os.path.join(OUT_DIR, "s1_12_equation_high_low.png"))

# ==========================================================
# S1-13: 4인 3목
# ==========================================================
def make_s1_13():
    img, d = new_canvas("SEASON 1", "6일차 상금 매치", "4인 3목", "Four-Player Three-in-a-Row",
                        "인원: 생존 3인(소통 차단) vs AI(★)  |  4×4 보드 · 최대 3층 적층 · 8방향 이동  |  목표 상금: 1억 원")
    draw_panel(d, [32, 118, 560, 706], "4×4 보드판 (위에서 내려다본 최상단 색깔 = 3목 판정)")
    gx0, gy0, cs = 78, 184, 108
    # (color_top, stack_height, label)
    cells = {
        (0,0): (BLUE, 1, "P1"), (1,1): (CRIMSON, 2, "★AI"), (1,2): (CRIMSON, 1, "★AI"),
        (1,3): (EMERALD, 3, "P2 덮음!"), (2,1): (AMBER, 2, "P3"), (2,2): (BLUE, 1, "P1"), (3,3): (CRIMSON, 1, "★AI")
    }
    for r in range(4):
        for c in range(4):
            x, y = gx0 + c * cs, gy0 + r * cs
            d.rectangle([x, y, x + cs - 6, y + cs - 6], fill=PANEL2, outline=BORDER, width=2)
            if (r, c) in cells:
                col, ht, lbl = cells[(r, c)]
                # Draw stacked layers
                for lv in range(ht):
                    off = lv * 7
                    d.ellipse([x + 18, y + 26 - off, x + cs - 24, y + cs - 20 - off],
                              fill=col if lv == ht - 1 else (70, 76, 94), outline=TEXT, width=2)
                d.text((x + cs // 2 - 3, y + 54 - (ht - 1) * 7), lbl, fill=DARK_TEXT if col != CRIMSON else TEXT, font=fnt(12, True), anchor="mm")
                d.text((x + cs - 16, y + 14), f"{ht}층", fill=GOLD, font=fnt(11, True), anchor="rm")
    d.text((296, 650), "AI(★)가 (2,2)-(2,3)-(2,4) 가로 3목을 노릴 때 → P2가 위에 덮어 차단!", fill=EMERALD, font=fnt(13, True), anchor="mm")
    d.text((296, 676), "※ 덮었던 말을 나중에 옮기면 밑에 숨겨진 AI 말이 다시 드러남!", fill=CRIMSON, font=fnt(13, True), anchor="mm")

    draw_panel(d, [584, 118, 1248, 412], "턴 액션 (2중 택1) & 3층 스택 규칙")
    d.rounded_rectangle([608, 174, 906, 312], radius=10, fill=PANEL2, outline=BLUE, width=2)
    d.text((757, 198), "액션 ①: 새 말 놓기", fill=BLUE, font=fnt(15, True), anchor="mm")
    draw_wrapped(d, 624, 224, 266, "손에 남은 내 말(총 5개) 중 1개를 빈칸 또는 기존 말 위(최대 3층까지)에 배치.", fnt(13), TEXT, 6)

    d.rounded_rectangle([926, 174, 1224, 312], radius=10, fill=PANEL2, outline=EMERALD, width=2)
    d.text((1075, 198), "액션 ②: 말 옮기기", fill=EMERALD, font=fnt(15, True), anchor="mm")
    draw_wrapped(d, 942, 224, 266, "맨 위층에 노출된 내 말 1개를 인접 8방향(상하좌우+대각선)의 빈칸/2층 이하 칸으로 이동.", fnt(13), TEXT, 6)

    d.rounded_rectangle([608, 330, 1224, 392], radius=10, fill=(48, 22, 28), outline=CRIMSON, width=2)
    d.text((916, 361), "즉시 실패 조건: AI(★)가 가로·세로·대각선 3목을 단 1번이라도 완성!", fill=CRIMSON, font=fnt(15, True), anchor="mm")

    draw_panel(d, [584, 434, 1248, 706], "무언의 3인 협동 & 스택 기억 전략")
    draw_wrapped(d, 608, 492, 616,
                 "• 분리 진행: 3명(빨강/노랑/초록/파랑 중 3색)은 각자 독립 공간에서 보드 현황만 보고\n"
                 "  대화 없이 협력해 AI(★)의 3목을 저지해야 함.\n"
                 "• 3층 스택 히스토리 기억: 1층·2층에 누구의 말이 깔려 있는지 기억하지 못하면,\n"
                 "  내가 말을 옮긴 순간 아래의 AI 말이 부활해 자살골을 넣게 됨!\n"
                 "• 양수겸장 선제 차단: AI의 2목이 생기기 전에 AI 말 위를 3층으로 봉인(덮어쓰기)하는\n"
                 "  것이 가장 안전한 수비 전술.",
                 fnt(14), TEXT, 9)
    img.save(os.path.join(OUT_DIR, "s1_13_four_player_3inarow.png"))

# ==========================================================
# S1-14: 나인 멘스 모리스
# ==========================================================
def make_s1_14():
    img, d = new_canvas("SEASON 1", "7일차 결승 1라운드", "나인 멘스 모리스", "Nine Men's Morris",
                        "인원: 2명 (1:1)  |  24교차점 · 각 9개 말  |  배치 → 이동 → 비행(3말)  |  밀(3목) 완성 시 상대 말 제거")
    draw_panel(d, [32, 118, 620, 706], "24교차점 3중 정사각형 보드 & 밀(Mill) 예시")
    cx, cy = 326, 424
    radii = [210, 140, 70]
    for R in radii:
        d.rectangle([cx - R, cy - R, cx + R, cy + R], outline=GOLD_DIM, width=3)
    # 4 connecting spokes
    d.line([cx, cy - 210, cx, cy - 70], fill=GOLD_DIM, width=3)
    d.line([cx, cy + 70, cx, cy + 210], fill=GOLD_DIM, width=3)
    d.line([cx - 210, cy, cx - 70, cy], fill=GOLD_DIM, width=3)
    d.line([cx + 70, cy, cx + 210, cy], fill=GOLD_DIM, width=3)
    # 24 nodes
    pts = []
    for R in radii:
        for dx, dy in [(-R,-R),(0,-R),(R,-R),(R,0),(R,R),(0,R),(-R,R),(-R,0)]:
            pts.append((cx + dx, cy + dy))
    # Highlight a Mill on top outer line
    d.line([cx - 210, cy - 210, cx + 210, cy - 210], fill=EMERALD, width=6)
    for px, py in pts:
        d.ellipse([px - 9, py - 9, px + 9, py + 9], fill=PANEL2, outline=GOLD, width=2)
    # Sample stones
    p1_stones = [(cx-210,cy-210),(cx,cy-210),(cx+210,cy-210),(cx,cy-140),(cx-140,cy)]
    p2_stones = [(cx+140,cy),(cx,cy+140),(cx-70,cy-70),(cx+70,cy+70)]
    for px, py in p1_stones:
        d.ellipse([px - 16, py - 16, px + 16, py + 16], fill=BLUE, outline=TEXT, width=2)
    for px, py in p2_stones:
        d.ellipse([px - 16, py - 16, px + 16, py + 16], fill=CRIMSON, outline=TEXT, width=2)
    d.text((cx, cy), "중앙 빈 공간", fill=MUTED, font=fnt(13), anchor="mm")
    d.rounded_rectangle([cx - 110, cy - 246, cx + 110, cy - 220], radius=6, fill=(22, 50, 38), outline=EMERALD, width=1)
    d.text((cx, cy - 233), "밀(Mill) 3목 완성! 상대 말 1개 제거", fill=EMERALD, font=fnt(12, True), anchor="mm")

    draw_panel(d, [644, 118, 1248, 494], "3단계 게임 진행 구조")
    phases = [
        ("1단계: 돌 놓기 (Placement)", BLUE, "번갈아 가며 각자 9개의 말을 빈 교차점에 배치.\n배치 중에도 직선 3목('밀') 완성 시 즉시 상대 말 1개 제거!\n(단, 이미 상대의 '밀'에 속한 말은 예외 외 제거 불가)"),
        ("2단계: 이동 (Movement)", GOLD, "18개 말 배치 완료 후, 선으로 연결된 인접 빈 점으로 1칸 이동.\n기존 밀을 열었다가 다음 턴 닫는 '풍차(Running Mill)' 전술 허용!"),
        ("3단계: 비행 (Flying — 남은 말 3개)", EMERALD, "내 말이 정확히 3개만 남으면 선을 무시하고 판 위 어느 빈 점으로나\n자유롭게 점프(비행) 가능! 마지막 대역전 기회."),
    ]
    py = 176
    for t, col, desc in phases:
        d.rounded_rectangle([666, py, 1226, py + 94], radius=10, fill=PANEL2, outline=col, width=2)
        d.text((684, py + 20), t, fill=col, font=fnt(15, True), anchor="lm")
        draw_wrapped(d, 684, py + 40, 524, desc, fnt(13), TEXT, 5)
        py += 104

    draw_panel(d, [644, 514, 1248, 706], "승리 조건 & 핵심 필승 전략")
    draw_wrapped(d, 666, 568, 560,
                 "• 승리 조건: ① 상대 말을 2개 이하로 줄이거나, ② 상대가 이동 불가(봉쇄) 시 즉시 승!\n"
                 "• 요충지 장악: 중간 사각형의 4개 십자 교차점(4방향 연결)이 최고 기동성 요충지.\n"
                 "• 더블 밀(시소 구조): 말 1개를 좌우로 옮길 때마다 매 턴 밀이 완성되는 구조 구축!",
                 fnt(14), TEXT, 9)
    img.save(os.path.join(OUT_DIR, "s1_14_nine_mens_morris.png"))

# ==========================================================
# S1-15: 헥사곤
# ==========================================================
def make_s1_15():
    img, d = new_canvas("SEASON 1", "7일차 결승 2라운드", "헥사곤", "Hexagon",
                        "인원: 2명 (1:1)  |  정육각형 19칸 (3·4·5·4·3)  |  30초 암기 + 90초 리셋 선언  |  정답 +1 / 오답·중복 -1")
    draw_panel(d, [32, 118, 636, 706], "앞면: 숫자 1~9 (30초 암기) → 뒷면: 알파벳 A~S")
    rows_num = [[4,7,5], [3,8,2,9], [9,1,6,4,2], [5,7,3,8], [2,6,1]]
    rows_abc = [["A","B","C"], ["D","E","F","G"], ["H","I","J","K","L"], ["M","N","O","P"], ["Q","R","S"]]
    R = 38
    dx = R * math.sqrt(3)
    dy = R * 1.54
    cy0 = 248
    cx_mid = 334
    hl_abc = {"A", "B", "C"}
    hl_diag = {"A", "D", "H"}
    for r_idx, row in enumerate(rows_num):
        n = len(row)
        start_x = cx_mid - (n - 1) * dx / 2
        y = cy0 + r_idx * dy
        for c_idx, val in enumerate(row):
            x = start_x + c_idx * dx
            ch = rows_abc[r_idx][c_idx]
            pts = [(x + (R - 2) * math.cos(math.radians(60 * k - 30)),
                    y + (R - 2) * math.sin(math.radians(60 * k - 30))) for k in range(6)]
            is_h1 = ch in hl_abc
            is_h2 = ch in hl_diag
            fc = (46, 38, 18) if is_h1 else ((22, 46, 62) if is_h2 else PANEL2)
            oc = GOLD if is_h1 else (CYAN if is_h2 else BORDER)
            d.polygon(pts, fill=fc, outline=oc)
            d.text((x, y - 10), ch, fill=GOLD if is_h1 else MUTED, font=fnt(12, True), anchor="mm")
            d.text((x, y + 10), str(val), fill=TEXT, font=fnt(20, True), anchor="mm")
    d.rounded_rectangle([62, 578, 606, 686], radius=10, fill=PANEL2, outline=GOLD, width=2)
    d.text((334, 602), "타깃 넘버 = 16 예시 (일직선 3칸 합 = 16)", fill=GOLD, font=fnt(15, True), anchor="mm")
    d.text((334, 632), "가로 정답: A(4) + B(7) + C(5) = 16  →  \"A-B-C!\" (+1점)", fill=EMERALD, font=fnt(14, True), anchor="mm")
    d.text((334, 660), "대각선 정답: A(4) + D(3) + H(9) = 16  →  \"A-D-H!\" (+1점)", fill=CYAN, font=fnt(14, True), anchor="mm")

    draw_panel(d, [660, 118, 1248, 706], "진행 절차 & 천재적 암기·역산 전략")
    blocks = [
        ("1. 30초 숫자 암기", BLUE, "19칸의 숫자 앞면이 단 30초 공개 → 행 단위 전화번호 청킹 암기!\n예: [475 / 3829 / 91642 / 5738 / 261]"),
        ("2. 보드 뒤집기 & 타깃 공개", GOLD, "30초 종료 후 모든 칸이 알파벳(A~S)으로 뒤집히고 목표 합 공개.\n정육각형의 3가지 직선 축(가로 / 좌하향 / 우하향) 연속 3칸 탐색!"),
        ("3. 90초 리셋 선언전", EMERALD, "정답 선언 시 +1점 & 90초 타이머 리셋!\n오답 또는 이미 나온 조합 중복 선언 시 -1점.\n90초간 추가 선언 없으면 라운드 종료."),
        ("4. 핵심 역산 테크닉", PURPLE, "상대가 'A-D-H'로 정답을 맞히면, 내가 H를 까먹었더라도\nH = 타깃(16) - A(4) - D(3) = 9 로 잊어버린 숫자를 즉시 복원 가능!"),
    ]
    by = 178
    for title, col, desc in blocks:
        d.rounded_rectangle([682, by, 1226, by + 114], radius=10, fill=PANEL2, outline=col, width=2)
        d.text((700, by + 22), title, fill=col, font=fnt(15, True), anchor="lm")
        draw_wrapped(d, 700, by + 44, 510, desc, fnt(13), TEXT, 6)
        by += 126
    img.save(os.path.join(OUT_DIR, "s1_15_hexagon.png"))

# ==========================================================
# S1-16: 주사위 포커 (결승 3라운드 미진행 예정 종목)
# ==========================================================
def make_s1_16():
    img, d = new_canvas("SEASON 1", "결승 3라운드 (미진행)", "주사위 포커", "Dice Poker",
                        "인원: 2명 (예정)  |  2:0 조기 종료로 본방송 미진행  |  주사위 5개 리롤 + 포커 베팅·블러핑 기본 프레임")
    draw_panel(d, [32, 118, 660, 706], "주사위 포커 기본 흐름 (가림막 리롤 + 베팅)")
    # 5 Dice visual
    dice_vals = [(5, True), (5, True), (5, True), (2, False), (6, False)]
    dx0 = 72
    for v, keep in dice_vals:
        d.rounded_rectangle([dx0, 196, dx0 + 96, 292], radius=14, fill=(44, 36, 18) if keep else PANEL2, outline=GOLD if keep else MUTED, width=3)
        d.text((dx0 + 48, 240), str(v), fill=GOLD if keep else TEXT, font=fnt(36, True), anchor="mm")
        d.text((dx0 + 48, 314), "고정(Hold)" if keep else "다시 굴리기", fill=EMERALD if keep else CRIMSON, font=fnt(13, True), anchor="mm")
        dx0 += 112
    draw_wrapped(d, 64, 364, 560,
                 "1. 기본 칩 베팅(앤티) 후 가림막 뒤에서 주사위 5개 동시 굴림.\n"
                 "2. 1차 베팅(콜 / 레이즈 / 폴드) 진행.\n"
                 "3. 원하는 주사위만 고정하고 나머지를 리롤(다시 굴리기)하여 족보 강화.\n"
                 "4. 최종 베팅 및 쇼다운 → 높은 족보가 팟 획득!\n\n"
                 "※ 방송 기록 참고:\n"
                 "   시즌 1 결승에서 하석진이 1·2라운드(나인 멘스 모리스·헥사곤)를\n"
                 "   2:0으로 조기 우승해 본편에서는 진행되지 않은 공식 예정 종목입니다.",
                 fnt(14), TEXT, 10)

    draw_panel(d, [684, 118, 1248, 706], "표준 주사위 포커 족보 서열 (안드로이드 구현 표준안)")
    hands = [
        ("1. 파이브 카드", GOLD, "[6, 6, 6, 6, 6] — 5개 모두 동일 눈"),
        ("2. 포 카드", CRIMSON, "[5, 5, 5, 5, 2] — 4개 동일 눈"),
        ("3. 풀 하우스", PURPLE, "[4, 4, 4, 2, 2] — 트리플 + 원페어"),
        ("4. 스트레이트", EMERALD, "[2, 3, 4, 5, 6] 또는 [1, 2, 3, 4, 5]"),
        ("5. 트리플", BLUE, "[3, 3, 3, 6, 1] — 3개 동일 눈"),
        ("6. 투 페어", CYAN, "[5, 5, 2, 2, 4] — 2쌍 동일 눈"),
        ("7. 원 페어", AMBER, "[6, 6, 4, 3, 1] — 1쌍 동일 눈"),
        ("8. 하이 카드", MUTED, "노페어 — 가장 높은 눈 순 비교"),
    ]
    hy = 180
    for nm, col, ex in hands:
        d.rounded_rectangle([708, hy, 1224, hy + 54], radius=8, fill=PANEL2, outline=col, width=2)
        d.text((726, hy + 27), nm, fill=col, font=fnt(15, True), anchor="lm")
        d.text((890, hy + 27), ex, fill=TEXT, font=fnt(13), anchor="lm")
        hy += 63
    img.save(os.path.join(OUT_DIR, "s1_16_dice_poker.png"))

if __name__ == "__main__":
    funcs = [make_s1_01, make_s1_02, make_s1_03, make_s1_04, make_s1_05, make_s1_06,
             make_s1_07, make_s1_08, make_s1_09, make_s1_10, make_s1_11, make_s1_12,
             make_s1_13, make_s1_14, make_s1_15, make_s1_16]
    for fn in funcs:
        fn()
    print(f"Generated {len(funcs)} Season 1 diagrams in {OUT_DIR}")
