# -*- coding: utf-8 -*-
"""
Builds polished, image-embedded, beginner-and-developer guides for Seasons 1, 2, and 3
from the cross-verified raw research files, injecting each game's exact diagram image
and Android multiplayer implementation specification.
"""
import os
import re

ROOT = r"h:\Workspace\DevilsPlan"
RESEARCH = os.path.join(ROOT, "research")
DOCS = os.path.join(ROOT, "docs")
IMAGES = os.path.join(DOCS, "images")

# Mapping: heading substring -> (image filename, alt text, android spec tuple)
# Spec tuple: (Phase, Engine Module, Mobile Player Count, Hidden Info / Sync, Core Mobile UI)
S1_META = [
    ("바이러스 게임", "s1_01_virus_game.png",
     ("Phase 3 (파티)", "⑤ 대규모 사회적 추론 엔진", "8~12인 (음성/채팅+AI 보충)", "개인 직업·감염상태·항체(본인도 비공개) 서버 격리", "1~12 원형 상태판 + 1:1 귓속말 + 비공개 능력 팝업")),
    ("협동 퍼즐", "s1_02_cooperative_puzzle.png",
     ("Phase 2 (확장)", "④ 스피드 퍼즐/릴레이 엔진", "4~10인 협동", "실시간 보드 동기화(30Hz 드래그 상태) + 라운드 타이머", "회전 턴 인디케이터 + 드래그/회전 폴리오미노 캔버스")),
    ("규칙 레이스", "s1_03_rules_race.png",
     ("Phase 3 (파티)", "⑤ 소셜 추론 + ① 보드 엔진", "6~12인", "개인 규칙(조건부+수행부) 서버 비공개 평가 엔진(DSL)", "20칸 스네이크 트랙 + 블록 조립형 규칙 빌더 UI")),
    ("기억의 조각", "s1_04_fragments_of_memory.png",
     ("Phase 2 (확장)", "④ 스피드 암기 버저 엔진", "4~9인 협동", "출전 주자에게만 문제 전송(대기자 화면 블라인드)", "핀치 줌 고해상도 일러스트 뷰어 + 릴레이 패스 버튼")),
    ("시크릿 넘버", "s1_05_secret_number.png",
     ("Phase 3 (파티)", "⑤ 소셜 추론 엔진", "6~11인", "1~100 본인 번호 포함 전원 비공개, 콘택트 결과 2인만 수신", "1:1 콘택트 신청 + 4종 티켓 선택 + 자동 연립 메모장")),
    ("워드 타워", "s1_06_word_tower.png",
     ("Phase 2 (확장)", "④ 스피드 퍼즐/언어 엔진", "3~7인 협동", "공유 큐브 풀 실시간 락(Lock) + 사전 유효성 서버 검증", "드래그 큐브 풀 + 개인별 수직 타워 슬롯 + 잔여 모음 카운터")),
    ("동물원", "s1_07_zoo.png",
     ("Phase 2 (확장)", "③ 비밀 경매 + ① 보드 엔진", "5~9인", "동물 3마리 조합(1장만 공개)·개인 조건·크레딧 잔액 비공개", "5×5 중력 낙하 보드 + A/B그룹 비공개 역경매 슬라이더")),
    ("양팔 저울", "s1_08_scale_game.png",
     ("Phase 2 (확장)", "⑤ 소셜/분리 협동 엔진", "3~7인 (3방 분리)", "방 간 채팅 차단 + 누적 저울 측정 로그만 전체 동기화", "가상 양팔 저울 드래그 + 5색 자연수 후보 소거표")),
    ("땅따먹기", "s1_09_laying_grass.png",
     ("Phase 2 (확장)", "① 격자 턴제 보드 엔진", "4~9인", "전체 공개 보드 + 타일 대기열(앞 6개 공개)", "30×30 핀치줌 미니맵 + 최대 정사각형 실시간 프리뷰 하이라이트")),
    ("몽타주", "s1_10_montage.png",
     ("Phase 2 (확장)", "④ 스피드 암기 버저 엔진", "4~6인 협동", "서버 동기화 3초 슬라이드쇼 + 밀리초 선착순 부저 락", "대형 초상 카드 + 대형 원터치 부저 + 공유 벌점(0/10) 게이지")),
    ("블라인드 오목", "s1_11_blind_gomoku.png",
     ("Phase 1 (MVP)", "① 격자 턴제 보드 엔진", "1:1 (PvP / AI)", "겉색 7색 랜덤 표시, 실제 흑/백 진영은 서버에만 보관", "15×15 확대 착수 보드 + 종료 시 돌 뒤집기 3D 플립 연출")),
    ("수식 하이로우", "s1_12_equation_high_low.png",
     ("Phase 1 (MVP)", "② 카드·포커 베팅 엔진", "4~7인", "히든 카드 1장 + 하이/로우/스윙 마커 비공개 커밋", "수식 드래그 조립기(실시간 결과 미리보기) + 포커 칩 베팅 바")),
    ("4인 3목", "s1_13_four_player_3inarow.png",
     ("Phase 1 (MVP)", "① 격자 턴제 보드 엔진", "3인 협동 vs AI / 4인 개인전", "3인 채팅 차단 + 각 칸 1~3층 스택 히스토리 서버 관리", "4×4 2.5D 아이소메트릭 스택 보드 + 층수 배지 UI")),
    ("나인 멘스 모리스", "s1_14_nine_mens_morris.png",
     ("Phase 1 (MVP)", "① 격자 턴제 보드 엔진", "1:1 (PvP / AI)", "완전 정보 게임(치팅 불가), 서버 합법수·밀·비행 검증", "24교차점 미니멀 골드 보드 + 3단계(배치/이동/비행) 상태 배너")),
    ("헥사곤", "s1_15_hexagon.png",
     ("Phase 1 (MVP)", "④ 스피드 암기 버저 엔진", "1:1 (PvP / AI)", "30초 숫자 공개 후 서버 마스킹(A~S), 90초 리셋 타이머", "19칸 정육각 보드 + 3칸 스와이프 빠른 선언 + 역산 메모 보조")),
    ("주사위 포커", "s1_16_dice_poker.png",
     ("Phase 2 (확장)", "② 카드·주사위 베팅 엔진", "1:1 ~ 4인", "가림막 뒤 5주사위 눈 서버 난수 생성 및 본인만 공개", "3D 물리 주사위 굴리기 + 터치 고정(Hold) 토글 + 포커 베팅 UI")),
]

S2_META = [
    ("기사의 여행", "s2_h1_knights_tour.png",
     ("Phase 1 (싱글/타임어택)", "① 격자 턴제 보드 엔진", "1인 (일일 챌린지/랭킹)", "완전 정보 퍼즐, 워른스도르프 힌트/리셋/타이머 지원", "6×6→7×7→8×8 체스판 + 유효 'ㄱ'자 착지점 자동 하이라이트")),
    ("열쇠 찾기", "s2_h2_find_the_key.png",
     ("Phase 3 (캠페인)", "④ 스피드 퍼즐 엔진", "1인 (타임어택)", "10분 카운트다운 + 수위 상승 연출 + 10글자 순서 서버 검증", "360° 원통 벽면 드래그 뷰 + 잠수 시야 필터 + 그림 버튼")),
    ("부패 경찰", "s2_01_crooked_cops.png",
     ("Phase 3 (파티)", "⑤ 대규모 사회적 추론 엔진", "8~14인", "도둑 위치(부패경찰만 무전 수신) + 숨겨진 28피스 + 개별 조사 결과", "지하철 노선 인터랙티브 맵 + 경찰 팀별 격리 채팅 + 무전 오버레이")),
    ("하나 빼기", "s2_02_remove_one.png",
     ("Phase 1 (MVP)", "③ 동시 제출 엔진", "4~7인", "2장 제출→공개→최종 1장 비공개 선택(Commit-Reveal) + 1R 쿨타임", "1~8 카드 손패 + 좌/우 제출 슬롯 + 상대 소모·쿨타임 트래커")),
    ("언노운", "s2_03_unknown.png",
     ("Phase 3 (파티)", "① 격자 보드 + 히든룰 엔진", "6~12인", "히든 룰 리스트 서버 비공개 판정(매 라운드 1개씩 공개)", "3D 정육면체 6면 전개도 프리뷰 + 6색 보드 + 밀어내기 애니메이션")),
    ("시간 경매", "s2_04_time_auction.png",
     ("Phase 1 (MVP)", "③ 비밀 경매 엔진", "4~6인", "0.1초 정밀 홀드 타임 서버 NTP 동기화 + 타인 잔여시간 비공개", "대형 햅틱 홀드 버튼 + 0.1초 디지털 카운터 + 낙찰 기록표")),
    ("핼러윈 몬스터", "s2_05_halloween_monster.png",
     ("Phase 3 (파티)", "⑤ 소셜 추론 + 턴제 RPG 엔진", "6~11인", "특수 무기 보유 현황 및 동맹 정보 관리 + 이중 실선 PvP 판정", "3전장 몬스터 카드 + 이중 실선 이니셔티브 리스트 + 동맹 채팅")),
    ("저격 홀덤", "s2_06_sniper_holdem.png",
     ("Phase 1 (MVP)", "② 카드·포커 베팅 엔진", "4~5인", "개인 홀카드 2장 비공개 + 쇼다운 직전 순차 '족보 저격' 선언", "40장 홀덤 테이블 + 원터치 저격 족보 선택 휠 + 75칩 탈출 게이지")),
    ("보물섬", "s2_07_treasure_island.png",
     ("Phase 2 (확장)", "③ 경매 + ① 격자 경로 엔진", "4~8인", "상자 점수·단서·보물 좌표 서버 격리 + 비공개 칩 경매", "9×9 지도 + 화살표 회전/스냅 드래그 배치 + 동맹 1개 대여 UI")),
    ("트리플 다이스", "s2_08_triple_dice.png",
     ("Phase 2 (확장)", "② 주사위 + ③ 예측 배팅 엔진", "4인", "빨강·파랑 히든 주사위 2개 본인만 공개 + 예측 카드 비공개 제출", "오픈 9주사위 트레이 + 히든 마커 드래그 조합 + 4종 예측 카드")),
    ("균형의 만칼라", "s2_09_balance_mancala.png",
     ("Phase 2 (확장)", "① 보드 + ⑤ 정치 협상 엔진", "4~7인", "완전 정보 보드 + 3색 균형 점수 실시간 계산 및 예상 최종점 표시", "원형 만칼라 파종 애니메이션 + 천사/악마칸 강조 + 3색 균형 그래프")),
    ("벽바둑 (Wall Go)", "s2_10_wall_go.png",
     ("Phase 1 (MVP)", "① 격자 턴제 보드 엔진", "2~3인 (PvP / AI)", "완전 정보 게임, 매 턴 0~2칸 이동 + 인접 변 벽 설치 서버 검증", "7×7 보드 + 이동 가능 칸/설치 가능 변 하이라이트 + 실시간 영역 카운터")),
    ("의심 베팅", "s2_11_doubt_and_bet.png",
     ("Phase 2 (확장)", "② 카드·포커 베팅 엔진", "4~6인", "60장 중 개인 슬롯(최대 5장) 비공개 배분 + 의심 후 포커 베팅", "6색(레인보우 포함) 개수 선언 피커 + 콜/레이즈/폴드 + 슬롯 칩 관리")),
    ("수식 피라미드", "s2_12_equation_pyramid.png",
     ("Phase 1 (MVP)", "④ 스피드 수식 버저 엔진", "1:1 (PvP / AI)", "선착순 버저 락 + 사칙연산 우선순위 자동 채점 + 중복 조합 체크", "10칸 A~J 피라미드 터치(3칸 순서 탭) + 대형 버저 + 기출 정답 목록")),
    ("빅 스몰", "s2_13_big_small.png",
     ("Phase 2 (확장)", "② 카드·베팅 심리 엔진", "1:1", "대결 플레이어 0~10 카드 비공개 제출 + 베팅자 BIG/SMALL 배팅", "대결/베팅 역할 교대 테이블 + 사용 완료 카드 카운팅 트래커")),
    ("바그찰", "s2_14_bagh_chal.png",
     ("Phase 1 (MVP)", "① 격자 턴제 보드 엔진", "1:1 (PvP / AI)", "완전 정보 게임, 더블 보드(호랑이/염소 교차) 동시 턴 동기화", "좌/우 스와이프(또는 분할) 더블 5×5 바그찰 보드 + 점프 포획 이펙트")),
    ("질문과 진실", "s2_15_question_and_truth.png",
     ("Phase 2 (확장)", "③ 비밀 입찰 + ④ 추리 엔진", "1:1", "8장 카드 배열·보유 토큰(5개 이하 경고등만 공개) 서버 격리", "문양별 오름차순 자동 검증 배치기 + 질문 템플릿 + 8칸 추리 메모 보드")),
]

S3_META = [
    ("양자택일", "s3_01_either_or.png",
     ("Phase 3 (캠페인)", "③ 동시 선택 + 옴니버스 엔진", "8~16인", "다음 단계 선택지 비공개 + 단말기 동시 입력 + 실시간 승점 전광판", "A/B 양자택일 투표 카드 + 실시간 16인 순위 보드 + 미니게임 전환")),
    ("큐브 세기", "s3_01_1_count_cubes.png",
     ("Phase 2 (미니/타임어택)", "④ 스피드 퍼즐 엔진", "1인~16인", "서버 정답 검증 + 오답 시 20초 입력 잠금 쿨타임", "3D 회전 가능 큐브 모델 + 숫자 키패드 + 20초 쿨타임 프로그레스바")),
    ("네모 세기", "s3_01_2_count_rectangles.png",
     ("Phase 2 (미니/타임어택)", "④ 스피드 수리 퍼즐 엔진", "1인~16인", "격자판 자동 생성(타깃 합 해 개수 사전 산출) + 선착순 제출", "격자 드래그 체크 오버레이(본인 체크용) + 숫자 입력창")),
    ("잔디 깔기", "s3_01_3_lay_the_grass.png",
     ("Phase 2 (확장)", "① 격자 보드 + ③ 선택 심리", "6~16인", "하위권부터 공개 선택 → 작은 타일 번호부터 114칸 순차 배치", "114칸 공원 그리드 + 7종 타일 회전 버튼(반전 불가 잠금) + 잔여 칸 표시")),
    ("기억 포커", "s3_01_4_memory_poker.png",
     ("Phase 1 (MVP)", "④ 암기 + ② 포커 족보 엔진", "1:1 ~ 4인", "20초 공개 후 서버 마스킹 + 2장 마커 선택 후 일괄 공개", "4×4 카드 플립 애니메이션 + 중앙 공유 3장 + 5장 포커 족보 자동 판정")),
    ("미스터리 거래소", "s3_03_mystery_exchange.png",
     ("Phase 3 (파티)", "⑤ 경제 시뮬레이션 엔진", "6~12인", "7종목 숨겨진 주가 공식 + 시크릿(2R 비공개) + 피스 힌트 개인 열람", "실시간 7종목 차트/호가 UI + 매수/매도 슬라이더 + 시크릿 발동 버튼")),
    ("보석 암시장", "s3_05_gem_black_market.png",
     ("Phase 3 (파티)", "⑤ 소셜 추론 + ② 카드 교환", "6~9인", "구매자 칸 비공개 + 순환 마니또(내가 누구의 마니또인지만 공개)", "13장 보석/폭탄 카드 UI + 피스 선공 경매 + 1:1 교환 및 마니또 메모")),
    ("경매 빙고", "s3_07_auction_bingo.png",
     ("Phase 2 (확장)", "③ 올페이 비밀 경매 엔진", "4~7인", "도형별 선택 인원수만 공개 + 낙찰자 본인도 비공개 + 최고 낙찰가 1개 비밀", "3×3 빙고판 + 비분할 코인(1/2/3/5/10원) 선택 트레이 + 자동 최적 빙고 계산")),
    ("히든 워드", "s3_09_hidden_word.png",
     ("Phase 2 (확장)", "④ AI 언어 유사도 엔진", "4~8인", "개인 히든 워드 비공개 + 한국어 임베딩 유사도(%) 실시간 산출(95% 컷오프)", "힌트 입력창 + 0~100% 유사도 게이지 바 + 1~3차 공격/방어 점수판")),
    ("HIT, STAY", "s3_11_hit_stay.png",
     ("Phase 1 (MVP)", "② 카드·포커 베팅 엔진", "3~5인", "초기 3장 중 2장 비공개('-1' 7장 포함) + 8면체 한계 주사위 + 2단계 베팅", "8면체 주사위 3D 굴림 + HIT/STAY 대형 버튼 + 공개 카드 카운팅 로그")),
    ("무거운 13", "s3_02_heavy_13.png",
     ("Phase 1 (MVP)", "③ 동시 제출 심리 엔진", "4~7인", "바위(0~6)+색깔칩(레인보우 포함) 동시 비공개 제출 → 일괄 공개 순차 배치", "3색 받침대 누적 합/개수 게이지 + 패스(Pass) 버튼 + 7R 리필 표시")),
    ("러시안 룰렛", "s3_04_russian_roulette.png",
     ("Phase 2 (확장)", "⑤ 정보전 + ③ 크레딧 엔진", "4~6인", "실탄 2발 위치·개인 16크레딧·비공개 조사·탄환 조작 서버 완전 격리", "6약실 회전 실린더 UI + 조사/회전/조작 액션 패널 + 0크레딧 카운터(3명 종료)")),
    ("돼지 저금통", "s3_06_piggy_bank.png",
     ("Phase 2 (확장)", "④ 암기 + ③ 의심/리셋 엔진", "4인", "저금통 5개 내부 흑/백 동전 수 서버 기록(UI 메모 차단) + 20초/10초 타이머", "5개 저금통 전달 드래그 + 동전 투입기 + 의심/리셋/도전 버저")),
    ("벽바둑 2", "s3_08_wall_go_2.png",
     ("Phase 1 (MVP)", "① 격자 턴제 보드 엔진", "2~3인 (PvP / AI)", "완전 정보 게임, 사각(직진)/원형(꺾기) 합법수 + 3인전 벽 부수기 1회 검증", "7×7 보드 + 사각/원형 기물 아이콘 + 벽 부수기 스킬 버튼 + 영역 계산")),
    ("수식의 탑", "s3_10_tower_of_equations.png",
     ("Phase 2 (확장)", "④ 수식 퍼즐 + ③ 언더비드", "2~6인", "5분 1차 버저 + 2분 언더비드 최저 횟수 입찰자만 조작 권한 부여", "4개 기둥 드래그 블록 + 묶음 상하 뒤집기 제스처 + 실시간 수식 계산기")),
    ("그라데이션", "s3_12_gradation.png",
     ("Phase 1 (MVP)", "③ 비밀 배치·심리 대결 엔진", "1:1 (PvP / AI)", "7개 통 내부 숫자 비공개, 제출 시 대칭 명도 색상(1=7,2=6,3=5,4)만 공개", "7색 그라데이션 컵 UI + 오름차순/합≤30 자동 검증 배치기 + 잔여 합 계산")),
    ("피스 퍼즐", "s3_13_piece_puzzle.png",
     ("Phase 2 (확장)", "④ 3D 입체 퍼즐 엔진", "1인~4인 레이스", "동일 문제 4인 동시 레이스 + 서버 완제품 좌표/회전 일치 검증", "3D 터치 회전 + 8피스 자석 스냅 조립 뷰 + 3인 선착순 현황바")),
    ("달라진 그림 찾기", "s3_14_spot_difference.png",
     ("Phase 2 (확장)", "④ 스피드 암기 관찰 엔진", "1인~4인", "원본 2분→10초 블랭크→변형 1분(최대 5개 X마커 좌표 반경 검증)", "고해상도 일러스트 뷰 + 최대 5개 X핀 터치 표기 + 3라운드 합산표")),
    ("비밀 코드", "s3_15_secret_code.png",
     ("Phase 2 (확장)", "④ 논리 연역 퍼즐 엔진", "1인~4인", "A~Z 26장 속성/단서 자동 생성기 + 유일해 4장(순서 무관) 검증", "26장 필터링·소거 체크 보드 + 단서 체크리스트 + 4슬롯 제출창")),
    ("울타리 치기", "s3_16_loop_fence.png",
     ("Phase 1 (싱글/레이스)", "① 격자 논리 퍼즐 엔진", "1인~4인 (일일 퍼즐)", "유일해 슬리더링크 생성기 + 단일 폐곡선/숫자 조건 실시간 검증", "점 격자 선 긋기 / 금지 '×' 탭 토글 + 줌/실행취소 지원")),
    ("대칭 퍼즐", "s3_17_symmetrical_puzzle.png",
     ("Phase 2 (확장)", "④ 공간 도형 퍼즐 엔진", "1인~4인", "조각 회전+뒤집기(Mirror Flip) 조합 대칭성 수학 검증", "색별 조각 트레이 + 회전/좌우반전 버튼 + 대칭축 가이드라인")),
    ("만국기", "s3_18_world_flags.png",
     ("Phase 2 (확장)", "④ 초고속 시각 암기 엔진", "1인~4인", "10국기 × 1초 × 3회 정밀 타이밍 송출 + 25보기(유사 함정 포함) 중 5택", "초고속 플래시 카드 뷰어 + 5×5 국기 체크 그리드 + 3라운드 합산")),
    ("포인트 오목", "s3_19_point_gomoku.png",
     ("Phase 1 (MVP)", "① 오목 보드 + ③ 비밀 배팅", "1:1 (PvP / AI)", "연속 3점 지정 후 양측 10pt+이월분 비밀 배팅(동점=비선택자 승!)", "15×15 오목판 + 연속 3점 스와이프 선택 + 3슬롯 포인트 배분 슬라이더")),
    ("신의 시험", "s3_20_test_of_god.png",
     ("Phase 1 (싱글/타임어택)", "① 격자 수리 퍼즐 엔진", "1인 (히든 챌린지)", "1~49 중복 체크 + 16줄(가로7·세로7·대각2) 합=175 자동 검산", "7×7 그리드 + 각 행/열 현재 합 실시간 표시(연습모드/실전모드 구분)")),
    ("카드 장기", "s3_21_card_janggi.png",
     ("Phase 1 (MVP)", "① 격자 보드 + ③ 카드 순서 심리", "1:1 (PvP / AI)", "비공개 카드 순서(1번째만 공개, 후공 첫묶음 4장) 서버 관리", "5×6 장기판 + 5종 동물 행마 미니 아이콘 + 드래그 순서 배치 패널")),
    ("컬러 링크", "s3_22_color_link.png",
     ("Phase 1 (MVP)", "① 격자 위상 퍼즐 엔진", "1:1 (PvP / AI)", "완전 정보 + '불가능 선언' 시 2분 경로 드로잉 반례 입증 모드 전환", "특수 형태 격자판 + A~N 색쌍 착수 + 불가능 선언 버튼 & 경로 드로잉 툴")),
    ("수식 신호등", "s3_23_equation_traffic_light.png",
     ("Phase 1 (MVP)", "④ 수식 워들 연역 엔진", "1:1 (PvP / AI)", "상대 9칸 등식 서버 보관 + 추측(문법 자유)에 초록/노랑/빨강 정밀 채점", "9칸 워들 타일 보드 + 16키 전용 수식 키패드(0~9,+-×÷=^) + 소거 키보드")),
]

def inject_guide(raw_path, out_path, season_title, nav_md, meta_list):
    with open(raw_path, "r", encoding="utf-8") as f:
        text = f.read()

    # Prepend clean header & nav
    header = (
        f"# {season_title}\n\n"
        f"{nav_md}\n\n"
        f"> **안내**: 본 문서는 처음 접하는 유저가 그림과 예시만으로 바로 규칙을 이해하고 플레이할 수 있으며, "
        f"안드로이드 멀티플레이어 게임 개발자가 곧바로 기획·구현에 활용할 수 있도록 **모든 게임의 전용 시각 도식 이미지**와 **Android 구현 명세**를 포함하고 있습니다.\n\n"
        f"---\n\n"
    )
    # Remove original H1 line from raw text so we don't duplicate H1
    lines = text.splitlines()
    if lines and lines[0].startswith("# "):
        lines = lines[1:]
    body = "\n".join(lines).lstrip()

    # Split into heading blocks to inject image right after heading and Android spec right before next heading
    # Find all game headings (## or ### or ####)
    heading_re = re.compile(r'^(#{2,4}\s+.+)$', re.MULTILINE)
    matches = list(heading_re.finditer(body))

    matched_keys = set()
    # We'll rebuild the document piece by piece
    parts = []
    last_pos = 0

    for idx, m in enumerate(matches):
        h_text = m.group(1)
        h_start = m.start()
        h_end = m.end()
        next_start = matches[idx + 1].start() if idx + 1 < len(matches) else len(body)

        # Check if this heading corresponds to one of our games (avoid matching subsections like "### 1.1 게임 목표")
        found = None
        for key, img_file, spec in meta_list:
            if key in matched_keys:
                continue
            # Ensure we match actual game header (contains '[' or numbered game title, not subsection like '1.1')
            if key in h_text and not re.search(r'^###\s+\d+\.\d+', h_text):
                # Special check for 벽바둑 vs 벽바둑 2, 잔디 깔기 vs 땅따먹기
                found = (key, img_file, spec)
                matched_keys.add(key)
                break

        if found:
            key, img_file, spec = found
            phase, engine, players, hidden, ui = spec
            # Append text before this heading
            parts.append(body[last_pos:h_end])
            # Inject visual diagram right below the heading!
            img_block = (
                f"\n\n![{key} 시각 규칙 도식](images/{img_file})\n"
            )
            parts.append(img_block)

            # Find where this game section ends (before the next major game heading of same or higher level, or '---')
            # Actually let's find the next heading that is ALSO a game or a major section (## )
            sec_end = next_start
            # For Season 1, each game is ## N. and has ### N.1 .. ### N.6 subsections!
            if h_text.startswith("## "):
                # Walk forward until next `## ` heading
                for j in range(idx + 1, len(matches)):
                    if matches[j].group(1).startswith("## "):
                        sec_end = matches[j].start()
                        break
                else:
                    sec_end = len(body)
            elif h_text.startswith("### "):
                # Walk forward until next `## ` or `### ` heading (or `#### ` if it's 양자택일 before minigames!)
                for j in range(idx + 1, len(matches)):
                    nxt = matches[j].group(1)
                    if nxt.startswith("## ") or nxt.startswith("### ") or nxt.startswith("#### "):
                        sec_end = matches[j].start()
                        break
                else:
                    sec_end = len(body)
            elif h_text.startswith("#### "):
                for j in range(idx + 1, len(matches)):
                    nxt = matches[j].group(1)
                    if nxt.startswith("## ") or nxt.startswith("### ") or nxt.startswith("#### "):
                        sec_end = matches[j].start()
                        break
                else:
                    sec_end = len(body)

            section_body = body[h_end:sec_end]
            # Strip trailing horizontal rule to place Android spec neatly before '---'
            trailing_hr = ""
            stripped = section_body.rstrip()
            if stripped.endswith("---"):
                stripped = stripped[:-3].rstrip()
                trailing_hr = "\n\n---\n\n"
            else:
                trailing_hr = "\n\n"

            dev_box = (
                f"\n\n> **📱 안드로이드 멀티플레이어 구현 체크포인트 ({key})**\n"
                f"> - **추천 출시 단계**: `{phase}` | **공통 엔진**: `{engine}`\n"
                f"> - **권장 모바일 인원**: {players}\n"
                f"> - **비공개 정보(Fog of War) / 동기화**: {hidden}\n"
                f"> - **핵심 터치 UI 구성**: {ui}"
            )
            parts.append(stripped + dev_box + trailing_hr)
            last_pos = sec_end

    parts.append(body[last_pos:])
    final_md = header + "".join(parts)

    with open(out_path, "w", encoding="utf-8") as f:
        f.write(final_md)

    missing = [k for k, _, _ in meta_list if k not in matched_keys]
    print(f"Built {os.path.basename(out_path)}: matched {len(matched_keys)}/{len(meta_list)} games. Missing: {missing}")

if __name__ == "__main__":
    nav1 = "[🏠 통합 목차 (README)](../README.md) | **📘 시즌 1 가이드** | [📕 시즌 2 가이드](season2_guide.md) | [📙 시즌 3 가이드](season3_guide.md) | [📱 안드로이드 출시 설계서](android_dev_blueprint.md)"
    nav2 = "[🏠 통합 목차 (README)](../README.md) | [📘 시즌 1 가이드](season1_guide.md) | **📕 시즌 2 가이드** | [📙 시즌 3 가이드](season3_guide.md) | [📱 안드로이드 출시 설계서](android_dev_blueprint.md)"
    nav3 = "[🏠 통합 목차 (README)](../README.md) | [📘 시즌 1 가이드](season1_guide.md) | [📕 시즌 2 가이드](season2_guide.md) | **📙 시즌 3 가이드** | [📱 안드로이드 출시 설계서](android_dev_blueprint.md)"

    inject_guide(os.path.join(RESEARCH, "season1_raw.md"), os.path.join(DOCS, "season1_guide.md"),
                 "《데블스 플랜》 시즌 1 (2023) — 16개 게임 초보자·개발자 완전 가이드", nav1, S1_META)
    inject_guide(os.path.join(RESEARCH, "season2_raw.md"), os.path.join(DOCS, "season2_guide.md"),
                 "《데블스 플랜: 데스룸》 시즌 2 (2025) — 17개 게임 초보자·개발자 완전 가이드", nav2, S2_META)
    inject_guide(os.path.join(RESEARCH, "season3_raw.md"), os.path.join(DOCS, "season3_guide.md"),
                 "《데블스 플랜: 데드 어게인》 시즌 3 (2026) — 27개 게임 초보자·개발자 완전 가이드", nav3, S3_META)
