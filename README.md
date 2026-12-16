# 《데블스 플랜》 시즌 1·2·3 전체 게임 완전 백과 & 안드로이드 멀티게임 기획 자료집

![Devil's Plan Visual Encyclopedia Cover](docs/images/cover_banner.png)

> **목적**: 넷플릭스 두뇌 서바이벌 시리즈 《데블스 플랜》 **시즌 1 (2023)**, **시즌 2: 데스룸 (2025)**, **시즌 3: 데드 어게인 (2026)**에서 진행된 **총 60개 게임/스테이지**의 정확한 규칙·구성물·진행 예시·전략을 **처음 접하는 유저도 즉시 이해하고 플레이할 수 있도록 시각 도식 이미지(총 61장)**와 함께 총정리한 마스터 자료집입니다.  
> **교차 검증 출처**: 나무위키(시즌 1·2·3 본문 및 일자별/유배지 문서), 위키피디아(EN/KO), 퍼즐씽크(puzzlthink.com), 쿼리도게임(quoridorgame.com), 보드라이프(boardlife.co.kr), 서바라이프(survalife.com), 유튜브 공식 클립/룰 해설, 해외 보드게임 분석 커뮤니티(Reddit r/TheDevilsPlan, Mindverse Games, Onix Games 등).

---

## 📂 문서 구성 바로가기

| 문서 | 내용 | 수록 게임 수 | 포함 이미지 |
|---|---|---|---|
| **[시즌 1 완전 가이드](docs/season1_guide.md)** | 《데블스 플랜》 (2023) — 메인 6 + 상금 6 + 히든 1 + 결승 3 | **16종** | 16장 |
| **[시즌 2 완전 가이드](docs/season2_guide.md)** | 《데블스 플랜: 데스룸》 (2025) — 메인 6 + 감옥 6 + 히든 2 + 결승 3 | **17종** | 17장 |
| **[시즌 3 완전 가이드](docs/season3_guide.md)** | 《데블스 플랜: 데드 어게인》 (2026) — 메인 6(+미니 4) + 감옥 6 + 유배지 7 + 히든 1 + 결승 3 | **27종** | 27장 |
| **[안드로이드 출시 설계서](docs/android_dev_blueprint.md)** | 멀티플레이어 아키텍처, 5대 공통 엔진 모듈, MVP 출시 로드맵, IP/저작권 클린 가이드 | **60종 분류** | - |

---

## 🔄 시즌 1 · 시즌 2 · 시즌 3 핵심 포맷 진화 비교

| 구분 | 시즌 1 (2023) | 시즌 2: 데스룸 (2025) | 시즌 3: 데드 어게인 (2026) |
|---|---|---|---|
| **참가자 수 / 회차** | 12명 / 12화 (6박 7일) | 14명 / 12화 (6박 7일) | **16명** / 14화 (역대 최다) |
| **우승자 / 최종 상금** | 하석진 / 2억 5,000만 원 | 정현규 / 3억 8,000만 원 | 현경렬 / 2억 원 |
| **피스(Piece) 0개 규칙** | **즉시 탈락** | **즉시 탈락** (거주동에서만 양도) | **탈락 폐지** (화폐·경매·힌트·칩 환전 자원) |
| **저녁 매치 구조** | **상금 매치** (생활동 협동) | **감옥 매치** (데스룸 1인 탈락) | **감옥 매치** (하위권 탈락) + **유배지 매치** |
| **상금 적립 방식** | 저녁 상금 매치 성공 시 적립 | 메인 매치 내 **상금 미션** 달성 | 공공 미션 달성 시 **상금의 징표** (+1억/개) |
| **히든 / 부활 시스템** | 감옥 금고(`2024`) → 블라인드 오목 | 생활동(기사의 여행) & 감옥동(우물 열쇠 찾기) | **유배지(빨간 문)** 7연전 + 히든 **신의 시험**(7×7 마방진) |

---

## 🗂️ 전체 60개 게임 마스터 리스트 (Android 멀티 출시 분류 포함)

> **모바일 구현 추천 단계**:  
> - **Phase 1 (MVP 추천)**: 1:1 ~ 4인 위주, 규칙이 명확하고 모바일 터치 UI/비동기·실시간 매칭에 최적인 핵심 킬러 게임  
> - **Phase 2 (확장팩)**: 4~8인 경매·심리전·특수 보드 게임  
> - **Phase 3 (대규모 파티/캠페인)**: 9~16인 음성/채팅 기반 소셜 추론 및 옴니버스 시즌 모드

### 1️⃣ 시즌 1 — 《데블스 플랜》 (2023, 총 16종)

| No | 일차 / 유형 | 한글 게임명 | 영문명 | 인원 | 핵심 장르 | Android 추천 | 상세 가이드 |
|---|---|---|---|---|---|---|---|
| S1-01 | 1일차 메인 | 바이러스 게임 | The Virus Game | 12명 | 사회적 추론·감염 전파 마피아 | Phase 3 | [바로가기](docs/season1_guide.md#1-1일차-메인-매치-바이러스-게임-the-virus-game) |
| S1-02 | 1일차 상금 | 협동 퍼즐 | Cooperative Puzzle | 10명 | 실시간 회전판 릴레이 퍼즐 | Phase 2 | [바로가기](docs/season1_guide.md#2-1일차-상금-매치-협동-퍼즐-cooperative-puzzle) |
| S1-03 | 2일차 메인 | 규칙 레이스 | Rules Race | 12명 | 커스텀 규칙 설계 주사위 레이스 | Phase 3 | [바로가기](docs/season1_guide.md#3-2일차-메인-매치-규칙-레이스-rules-race) |
| S1-04 | 2일차 상금 | 기억의 조각 | Fragments of Memory | 9명 | 대형 그림 분할 암기 릴레이 | Phase 2 | [바로가기](docs/season1_guide.md#4-2일차-상금-매치-기억의-조각-fragments-of-memory) |
| S1-05 | 3일차 메인 | 시크릿 넘버 | Secret Number | 11명 | 1~100 비공개 연산 추리 | Phase 3 | [바로가기](docs/season1_guide.md#5-3일차-메인-매치-시크릿-넘버-secret-number) |
| S1-06 | 3일차 상금 | 워드 타워 | Word Tower | 7명 | 알파벳 큐브 단어 조합 협동 | Phase 2 | [바로가기](docs/season1_guide.md#6-3일차-상금-매치-워드-타워-word-tower) |
| S1-07 | 4일차 메인 | 동물원 | Zoo | 9명 | 5×5 중력 보드 + 비공개 역경매 | Phase 2 | [바로가기](docs/season1_guide.md#7-4일차-메인-매치-동물원-zoo) |
| S1-08 | 4일차 상금 | 양팔 저울 | Scale Game | 7명 | 소통 차단 연립 무게 추론 | Phase 2 | [바로가기](docs/season1_guide.md#8-4일차-상금-매치-양팔-저울-scale-game) |
| S1-09 | 5일차 메인 | 땅따먹기 | Laying Grass | 9명 | 30×30 폴리오미노 최대 정사각형 | Phase 2 | [바로가기](docs/season1_guide.md#9-5일차-메인-매치-땅따먹기-laying-grass) |
| S1-10 | 5일차 상금 | 몽타주 | Montage | 6명 | 3초 간격 인물 중복 기억 | Phase 2 | [바로가기](docs/season1_guide.md#10-5일차-상금-매치-몽타주-montage) |
| S1-11 | 5일차 히든 | **블라인드 오목** | Blind Gomoku | 1v1(AI) | 15×15 7색 겉면 기억 오목 | **Phase 1 (MVP)** | [바로가기](docs/season1_guide.md#11-감옥-히든-스테이지-블라인드-오목-blind-gomoku) |
| S1-12 | 6일차 메인 | **수식 하이로우** | Equation High-Low | 7명 | 52장 카드 수식 포커(20/1/스윙) | **Phase 1 (MVP)** | [바로가기](docs/season1_guide.md#12-6일차-메인-매치-수식-하이로우-equation-high-low) |
| S1-13 | 6일차 상금 | **4인 3목** | Four-Player 3-in-a-Row | 4명 | 4×4 3층 적층 3차원 오목 | **Phase 1 (MVP)** | [바로가기](docs/season1_guide.md#13-6일차-상금-매치-4인-3목-four-player-three-in-a-row) |
| S1-14 | 결승 1R | **나인 멘스 모리스** | Nine Men's Morris | 2명 | 24교차점 전통 추상 전략 | **Phase 1 (MVP)** | [바로가기](docs/season1_guide.md#14-7일차-결승-1라운드-나인-멘스-모리스-nine-mens-morris) |
| S1-15 | 결승 2R | **헥사곤** | Hexagon | 2명 | 19칸 정육각 암기+암산 | **Phase 1 (MVP)** | [바로가기](docs/season1_guide.md#15-7일차-결승-2라운드-헥사곤-hexagon) |
| S1-16 | 결승 3R(미진행) | 주사위 포커 | Dice Poker | 2명 | 5주사위 리롤 포커 베팅 | Phase 2 | [바로가기](docs/season1_guide.md#16-7일차-결승-3라운드--미진행-주사위-포커-dice-poker) |

### 2️⃣ 시즌 2 — 《데블스 플랜: 데스룸》 (2025, 총 17종)

| No | 일차 / 유형 | 한글 게임명 | 영문명 | 인원 | 핵심 장르 | Android 추천 | 상세 가이드 |
|---|---|---|---|---|---|---|---|
| S2-H1 | 생활동 히든 | **기사의 여행** | The Knight's Tour | 1인 | 6×6→7×7→8×8 체스 나이트 경로 | **Phase 1 (싱글/타임어택)** | [바로가기](docs/season2_guide.md#h-1-생활동-히든-스테이지-기사의-여행-the-knights-tour) |
| S2-H2 | 감옥동 히든 | 열쇠 찾기 (우물) | Find the Key | 1인 | 수위 상승 우물 영단어 약어 퍼즐 | Phase 3 | [바로가기](docs/season2_guide.md#h-2-감옥동-히든-스테이지-열쇠-찾기--우물-find-the-key) |
| S2-01 | 1일차 메인 | 부패 경찰 | Crooked Cops | 14명 | 지하철 숨겨진 이동 추적+배신자 | Phase 3 | [바로가기](docs/season2_guide.md#d1-m-1일차-메인-매치-부패-경찰-crooked-cops) |
| S2-02 | 1일차 감옥 | **하나 빼기** | Remove One | 7명 | 중복 제외 최소 숫자 선택 심리 | **Phase 1 (MVP)** | [바로가기](docs/season2_guide.md#d1-p-1일차-감옥-매치-하나-빼기-remove-one) |
| S2-03 | 2일차 메인 | 언노운 | Unknown | 12명 | 히든 룰 추론 주사위 굴리기 | Phase 3 | [바로가기](docs/season2_guide.md#d2-m-2일차-메인-매치-언노운-unknown) |
| S2-04 | 2일차 감옥 | **시간 경매** | Time Auction | 6명 | 10분 시간 올페이 버튼 경매 | **Phase 1 (MVP)** | [바로가기](docs/season2_guide.md#d2-p-2일차-감옥-매치-시간-경매-time-auction) |
| S2-05 | 3일차 메인 | 핼러윈 몬스터 | Halloween Monster | 11명 | 3전장 막타 사냥+히든 PvP | Phase 3 | [바로가기](docs/season2_guide.md#d3-m-3일차-메인-매치-핼러윈-몬스터-halloween-monster) |
| S2-06 | 3일차 감옥 | **저격 홀덤** | Sniper Hold'em | 5명 | 40장 홀덤 + 족보 저격 무효화 | **Phase 1 (MVP)** | [바로가기](docs/season2_guide.md#d3-p-3일차-감옥-매치-저격-홀덤-sniper-holdem) |
| S2-07 | 4일차 메인 | 보물섬 | Treasure Island | 8명 | 9×9 화살표 경매·경로 탐색 | Phase 2 | [바로가기](docs/season2_guide.md#d4-m-4일차-메인-매치-보물섬-treasure-island) |
| S2-08 | 4일차 감옥 | 트리플 다이스 | Triple Dice | 4명 | 오픈9+히든2 주사위+예측 ×2배 | Phase 2 | [바로가기](docs/season2_guide.md#d4-p-4일차-감옥-매치-트리플-다이스-triple-dice) |
| S2-09 | 5일차 메인 | 균형의 만칼라 | Balance Mancala | 7명 | 3색 균형 만칼라+천사/악마칸 | Phase 2 | [바로가기](docs/season2_guide.md#d5-m-5일차-메인-매치-균형의-만칼라-balance-mancala) |
| S2-10 | 5일차 감옥 | **벽바둑** | Wall Go | 3명 | 7×7 이동+벽 설치 영토 싸움 | **Phase 1 (MVP)** | [바로가기](docs/season2_guide.md#d5-p-5일차-감옥-매치-벽바둑-wall-go) |
| S2-11 | 6일차 메인 | 의심 베팅 | Doubt and Bet | 4명 | 6색 카드 개수 선언+포커 베팅 | Phase 2 | [바로가기](docs/season2_guide.md#d6-m-6일차-메인-매치-준결승-의심-베팅-doubt-and-bet) |
| S2-12 | 6일차 감옥 | **수식 피라미드** | Equation Pyramid | 2명 | 10칸 중 3칸 타깃 수식 버저전 | **Phase 1 (MVP)** | [바로가기](docs/season2_guide.md#d6-p-6일차-감옥-매치-준결승-데스매치-수식-피라미드-equation-pyramid) |
| S2-13 | 결승 1경기 | 빅 스몰 | Big or Small | 2명 | 딜러카드 대소 예측 18R 베팅 | Phase 2 | [바로가기](docs/season2_guide.md#f-1-결승-1경기-빅-스몰-big-or-small--big-small) |
| S2-14 | 결승 2경기 | **바그찰** | Bagh-Chal | 2명 | 5×5 호랑이4 vs 염소20 더블보드 | **Phase 1 (MVP)** | [바로가기](docs/season2_guide.md#f-2-결승-2경기-바그찰-bagh-chal--더블-보드-동시-진행) |
| S2-15 | 결승 3경기 | 질문과 진실 | Question and Truth | 2명 | 토큰 입찰+8장 카드 배열 추리 | Phase 2 | [바로가기](docs/season2_guide.md#f-3-결승-3경기-질문과-진실-question-and-truth) |

### 3️⃣ 시즌 3 — 《데블스 플랜: 데드 어게인》 (2026, 총 27종)

| No | 일차 / 유형 | 한글 게임명 | 영문명 | 인원 | 핵심 장르 | Android 추천 | 상세 가이드 |
|---|---|---|---|---|---|---|---|
| S3-01 | 1일차 메인 | 양자택일 | Either Or | 16명 | 10선택+4미니게임 옴니버스 | Phase 3 | [바로가기](docs/season3_guide.md#1일차-메인-매치-양자택일-either-or) |
| S3-01-1 | 1일차 미니 1 | 큐브 세기 | Count the Cubes | 16명 | 3D 적층 큐브 개수(오답 20초) | Phase 2 | [바로가기](docs/season3_guide.md#1일차-미니게임-1-1-큐브-세기-count-the-cubes) |
| S3-01-2 | 1일차 미니 2 | 네모 세기 | Count the Rectangles | 16명 | 합=타깃 직사각형 카운팅 | Phase 2 | [바로가기](docs/season3_guide.md#1일차-미니게임-1-2-네모-세기-count-the-rectangles--sum-box) |
| S3-01-3 | 1일차 미니 3 | 잔디 깔기 | Lay the Grass | 16명 | 114칸 7종 타일 역순 배치 | Phase 2 | [바로가기](docs/season3_guide.md#1일차-미니게임-1-3-잔디-깔기-lay-the-grass) |
| S3-01-4 | 1일차 미니 4 | **기억 포커** | Memory Poker | 1v1 | 4×4 16장 20초 암기 포커 | **Phase 1 (MVP)** | [바로가기](docs/season3_guide.md#1일차-미니게임-1-4-기억-포커-memory-poker) |
| S3-02 | 1일차 감옥 | **무거운 13** | Heavy 13 | 7명 | 3받침대 합≥13 버스트 벌점 | **Phase 1 (MVP)** | [바로가기](docs/season3_guide.md#1일차-감옥-매치-무거운-13-heavy-13) |
| S3-03 | 2일차 메인 | 미스터리 거래소 | Mystery Exchange | 12명 | 7종목 24R 숨겨진 주식 규칙 | Phase 3 | [바로가기](docs/season3_guide.md#2일차-메인-매치-미스터리-거래소-mystery-exchange) |
| S3-04 | 2일차 감옥 | 러시안 룰렛 | Russian Roulette | 6명 | 6약실 16크레딧 조사·회전·조작 | Phase 2 | [바로가기](docs/season3_guide.md#2일차-감옥-매치-러시안-룰렛-russian-roulette) |
| S3-05 | 3일차 메인 | 보석 암시장 | Gem Black Market | 9명 | 13장 교환 + 마니또 곱셈 점수 | Phase 3 | [바로가기](docs/season3_guide.md#3일차-메인-매치-보석-암시장-gem-black-market) |
| S3-06 | 3일차 감옥 | 돼지 저금통 | Piggy Bank | 4명 | 5저금통 흑/백 암기·의심·리셋 | Phase 2 | [바로가기](docs/season3_guide.md#3일차-감옥-매치-돼지-저금통-piggy-bank) |
| S3-07 | 4일차 메인 | 경매 빙고 | Auction Bingo | 7명 | 3×3 빙고 7R 올페이 비밀 경매 | Phase 2 | [바로가기](docs/season3_guide.md#4일차-메인-매치-경매-빙고-auction-bingo) |
| S3-08 | 4일차 감옥 | **벽바둑 2** | Wall Go 2 | 3→2명 | 사각/원형 비대칭 + 벽 부수기 | **Phase 1 (MVP)** | [바로가기](docs/season3_guide.md#4일차-감옥-매치-벽바둑-2-벽바둑--wall-go-2) |
| S3-09 | 5일차 메인 | 히든 워드 | Hidden Word | 생존자 | AI 의미 유사도(%) 언어 추리 | Phase 2 | [바로가기](docs/season3_guide.md#5일차-메인-매치-히든-워드-hidden-word) |
| S3-10 | 5일차 감옥 | 수식의 탑 | Tower of Equations | 감옥동 | 16블록 묶음 뒤집기 최소 이동 입찰 | Phase 2 | [바로가기](docs/season3_guide.md#5일차-감옥-매치-수식의-탑-tower-of-equations) |
| S3-11 | 6일차 메인 | **HIT, STAY** | HIT, STAY | 5명 | 8면체 한계 주사위+'-1' 7장 베팅 | **Phase 1 (MVP)** | [바로가기](docs/season3_guide.md#6일차-메인-매치--준결승-hit-stay-힛-스테이) |
| S3-12 | 6일차 감옥 | **그라데이션** | Gradation | 2명 | 대칭 명도 7통 오름차순 합≤30 | **Phase 1 (MVP)** | [바로가기](docs/season3_guide.md#6일차-감옥-매치--결승-진출전-그라데이션-gradation) |
| S3-13 | 유배지 ① | 피스 퍼즐 | Piece Puzzle | 4명 | 8피스 3D 입체 조합 레이스 | Phase 2 | [바로가기](docs/season3_guide.md#유배지-매치--피스-퍼즐-piece-puzzle) |
| S3-14 | 유배지 ② | 달라진 그림 찾기 | Spot the Difference | 4명 | 2분 암기→10초→1분 5곳 X표기 | Phase 2 | [바로가기](docs/season3_guide.md#유배지-매치--달라진-그림-찾기-spot-the-difference) |
| S3-15 | 유배지 ③ | 비밀 코드 | Secret Code | 4명 | A~Z 26장 논리 단서 4장 연역 | Phase 2 | [바로가기](docs/season3_guide.md#유배지-매치--비밀-코드-secret-code) |
| S3-16 | 유배지 ④ | 울타리 치기 | Loop Fence (Slitherlink) | 4명 | 슬리더링크 단일 폐곡선 퍼즐 | Phase 1 (퍼즐) | [바로가기](docs/season3_guide.md#유배지-매치--울타리-치기-loop-fence-puzzle--slitherlink) |
| S3-17 | 유배지 ⑤ | 대칭 퍼즐 | Symmetrical Puzzle | 4명 | 색별 조각 선대칭/뒤집기 조합 | Phase 2 | [바로가기](docs/season3_guide.md#유배지-매치--대칭-퍼즐-symmetrical-puzzle) |
| S3-18 | 유배지 ⑥ | 만국기 | World Flags | 4명 | 10국기×3회(30초)→25중 5선택 | Phase 2 | [바로가기](docs/season3_guide.md#유배지-매치--만국기-world-flags) |
| S3-19 | 유배지 최종 | **포인트 오목** | Point Gomoku | 2명 | 15×15 연속 3점 10pt 비밀배팅 | **Phase 1 (MVP)** | [바로가기](docs/season3_guide.md#유배지-최종전--포인트-오목-point-gomoku) |
| S3-20 | 유배지 히든 | 신의 시험 | Test of God (7×7 Magic Square) | 1인 | 1~49 7×7 마방진 (줄 합 175) | Phase 1 (퍼즐) | [바로가기](docs/season3_guide.md#유배지-히든-관문-신의-시험-test-of-god--77-마방진) |
| S3-21 | 결승 1회전 | **카드 장기** | Card Janggi | 2명 | 5×6판 5종 동물 행마 순서 심리 | **Phase 1 (MVP)** | [바로가기](docs/season3_guide.md#결승-1회전-카드-장기-card-janggi) |
| S3-22 | 결승 2회전 | **컬러 링크** | Color Link | 2명 | A~N 28말 교차불가+'불가능 선언' | **Phase 1 (MVP)** | [바로가기](docs/season3_guide.md#결승-2회전-컬러-링크-color-link) |
| S3-23 | 결승 3회전 | **수식 신호등** | Equation Traffic Light | 2명 | 9칸 수식 워들(추측 문법 자유) | **Phase 1 (MVP)** | [바로가기](docs/season3_guide.md#결승-3회전-수식-신호등-equation-traffic-light) |

---

## 🔗 외부 공식·커뮤니티 참고 자료 (영상·웹 룰 가이드)

안드로이드 UI/UX 연출과 실제 방송 플레이 감각을 참고할 수 있는 주요 웹/유튜브/커뮤니티 레퍼런스입니다:

- **유튜브 (방송 룰 설명 & 플레이 리뷰)**:
  - 시즌 1 룰 해설 검색: https://www.youtube.com/results?search_query=데블스+플랜+시즌1+게임+규칙+설명
  - 시즌 2 데스룸 룰 해설 검색: https://www.youtube.com/results?search_query=데블스+플랜+데스룸+규칙+설명
  - 시즌 3 데드 어게인 룰 해설 검색: https://www.youtube.com/results?search_query=데블스+플랜+시즌3+데드+어게인+게임+규칙
- **국내 위키 & 보드게임·퍼즐 전문 사이트**:
  - 나무위키 (`namu.wiki`): 《데블스 플랜(시즌 1)》, 《데블스 플랜: 데스룸》, 《데블스 플랜: 데드 어게인》 각 일자별 규칙 문서
  - 퍼즐씽크 (`puzzlthink.com`): 시즌 1~3 보드·수식·추리 게임 룰 정리 및 일부 웹 체험판
  - 쿼리도게임 (`quoridorgame.com`): 시즌 2·3 추상 전략·퍼즐 게임 공략 및 플레이 분석
  - 보드라이프 (`boardlife.co.kr`): 원작 보드게임(화이트홀 미스터리, 페루도, 바그찰, 나인 멘스 모리스 등) 계보 분석
  - 디시인사이드 데블스 플랜 갤러리: 시청자 전략 분석·수리적 필승법·메타 토론
- **해외 참고**: 영문 위키피디아(*The Devil's Plan*), Reddit `r/TheDevilsPlan`

> [!WARNING]
> **상업적 안드로이드 출시 시 저작권·IP 주의사항**  
> 게임의 **추상적 규칙(메커니즘)** 자체는 저작권 보호 대상이 아니지만, **넷플릭스/TEO 방송 화면 캡처 이미지, 디시인사이드/블로그의 타인 제작 이미지, 공식 로고·프로그램명(《데블스 플랜》)**을 그대로 사용하면 저작권·상표권·부정경쟁방지법 위반 소지가 큽니다.  
> 본 자료집에 포함된 **61장의 시각 도식 이미지(`docs/images/*.png`)**는 모두 오리지널로 제작된 기획·설계용 레퍼런스이며, 실제 앱 출시 시에도 자체 브랜드명·오리지널 아트 리소스·독자적 UI 디자인으로 리브랜딩하여 출시하는 것을 강력히 권장합니다. 자세한 내용은 [안드로이드 출시 설계서](docs/android_dev_blueprint.md)를 참고하세요.
