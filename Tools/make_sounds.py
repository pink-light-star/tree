#!/usr/bin/env python3
# 게임 소리 만들기 (외부 라이브러리 없이 파이썬만으로 합성).
#   python3 Tools/make_sounds.py        (전부)
#   python3 Tools/make_sounds.py hit    (나무 타격음만)
#   python3 Tools/make_sounds.py step   (나무 달리는 소리만)
#   python3 Tools/make_sounds.py fade   (페이드 넣은 BGM 따로 쓸 파일만: Assets/Audio/BGM/farm_bgm_fade.wav)
# 결과:
#   Assets/Audio/BGM/Resources/BGM/farm_bgm.wav        배경음 (38.4초, 끊김 없이 반복)
#   Assets/Audio/SFX/Resources/Sfx/tree_hit_block.wav   타격: 막힘 (무기 단계가 낮음, 돌 때린 소리)
#   (나무 때릴 때·쓰러질 때 소리는 받아 온 mp3: Sfx/tree_hit.mp3, Sfx/tree_fell.mp3 → 여기서 안 만듦.
#    예전 합성 소리를 다시 쓰고 싶으면 아래 tree_hit_split / tree_hit_heavy 를 save 하면 됨)
#   Assets/Audio/SFX/Resources/Sfx/tree_step_1~3.wav    나무가 달리는 소리
#   Assets/Audio/SFX/Resources/Sfx/tree_get.wav         나무 획득음
#   Assets/Audio/SFX/Resources/Sfx/equip.wav            장비 장착
#   Assets/Audio/SFX/Resources/Sfx/ui_open.wav, ui_close.wav   팝업 열기/닫기 (테크 트리 창도 같이 씀)
#   Assets/Audio/SFX/Resources/Sfx/skill_learn.wav      기술 배우기
#   Assets/Audio/SFX/Resources/Sfx/shop_buy.wav         상점에서 사기 (동전)
#   Assets/Audio/SFX/Resources/Sfx/swing.wav            무기 휘두르기
#   Assets/Audio/SFX/Resources/Sfx/loading.wav          로딩 화면
#   python3 Tools/make_sounds.py new    (위 네 개만)
import math, os, random, struct, wave

SR = 44100
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
SFX = os.path.join(ROOT, "Assets/Audio/SFX/Resources/Sfx")
BGM = os.path.join(ROOT, "Assets/Audio/BGM/Resources/BGM")
TAU = 2 * math.pi


def save(path, buf, peak=0.89):
    m = max(1e-9, max(abs(x) for x in buf))
    g = peak / m
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with wave.open(path, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(b"".join(struct.pack("<h", int(max(-1, min(1, x * g)) * 32767)) for x in buf))
    print("saved", os.path.relpath(path, ROOT), "%.2fs" % (len(buf) / SR))


def buf(sec): return [0.0] * int(SR * sec)


def add(dst, src, at=0, vol=1.0, wrap=False):
    n = len(dst)
    for i, x in enumerate(src):
        j = at + i
        if j >= n:
            if not wrap: break
            j %= n
        dst[j] += x * vol


def env(t, a, d):  # 짧은 어택 + 지수 감쇠
    return (t / a if t < a else 1.0) * math.exp(-(max(0.0, t - a)) / d)


def lowpass(x, k):  # 1극 로우패스 (k 0~1, 작을수록 먹먹)
    y, out = 0.0, []
    for v in x:
        y += k * (v - y); out.append(y)
    return out


def highpass(x, k):
    lp = lowpass(x, k)
    return [a - b for a, b in zip(x, lp)]


# ---------------- 나무 타격음 3가지 ----------------
def wood_tok(r, pitch, n):
    """도끼가 나무에 박히는 "딱": 날카로운 타격 + 나무토막 울림 + 묵직한 쿵"""
    out = [0.0] * n
    click = highpass([r.uniform(-1, 1) for _ in range(int(SR * 0.006))], 0.6)
    add(out, [x * (1 - i / len(click)) for i, x in enumerate(click)], 0, 1.4)
    for f, a, d in [(380, 1.0, 0.055), (1040, 0.7, 0.030), (1730, 0.45, 0.018), (2620, 0.3, 0.010)]:
        f *= pitch * r.uniform(0.97, 1.03)
        ph = r.uniform(0, TAU)
        for i in range(n):
            t = i / SR
            out[i] += a * math.sin(ph + TAU * f * t) * env(t, 0.0008, d)
    for i in range(n):
        t = i / SR
        out[i] += 0.55 * math.sin(TAU * (95 + 70 * math.exp(-t / 0.012)) * pitch * t) * env(t, 0.002, 0.06)
    return out


def crackles(r, out, start, end, count, vol, decay):
    """나뭇결이 뜯어지는 작은 딱딱 소리들"""
    for k in range(count):
        at = int(SR * r.uniform(start, end))
        c = highpass([r.uniform(-1, 1) * env(i / SR, 0.0003, r.uniform(0.002, 0.006)) for i in range(int(SR * 0.02))], 0.4)
        add(out, c, at, vol * r.uniform(0.4, 1.0) * math.exp(-(at / SR - start) / decay))


# 1) 막힘: 무기 단계가 낮아서 안 베어짐 → 돌을 때린 것처럼 "탱!" 하고 튕김
def tree_hit_block():
    r = random.Random(21)
    n = int(SR * 0.45)
    out = [0.0] * n
    click = highpass([r.uniform(-1, 1) for _ in range(int(SR * 0.004))], 0.7)
    add(out, click, 0, 1.6)
    # 돌·쇠: 서로 안 어울리는 높은 배음들이 오래 울림 (나무 소리와 확실히 다르게)
    for f, a, d in [(1870, 1.0, 0.09), (2610, 0.7, 0.07), (3470, 0.55, 0.05), (4950, 0.35, 0.03), (930, 0.4, 0.04)]:
        ph = r.uniform(0, TAU)
        for i in range(n):
            t = i / SR
            out[i] += a * math.sin(ph + TAU * f * t) * env(t, 0.0005, d)
    # 단단한 데 부딪힌 짧은 "턱" (낮은 소리 거의 없이)
    thud = [math.sin(TAU * 240 * i / SR) * env(i / SR, 0.001, 0.015) for i in range(int(SR * 0.06))]
    add(out, thud, 0, 0.5)
    # 튕겨 나가며 한 번 더 작게 "팅"
    ting = [math.sin(TAU * 2950 * i / SR) * env(i / SR, 0.001, 0.04) for i in range(int(SR * 0.15))]
    add(out, ting, int(SR * 0.09), 0.25)
    return out


# 2) 데미지: 나무가 쪼개지는 소리 "딱 + 쩌억"
def tree_hit_split():
    r = random.Random(22)
    n = int(SR * 0.5)
    out = wood_tok(r, 1.0, n)
    # 쪼개지며 뜯어지는 소리 (처음엔 촘촘하게, 점점 듬성듬성)
    crackles(r, out, 0.02, 0.32, 26, 0.55, 0.12)
    # 나무가 갈라지며 "끼익" 하는 낮은 삐걱임
    ph = 0.0
    for i in range(int(SR * 0.04), int(SR * 0.3)):
        t = i / SR - 0.04
        f = 160 + 60 * math.sin(TAU * 7 * t) + 40 * t
        ph += TAU * f / SR
        saw = (ph / math.pi) % 2 - 1
        out[i] += 0.12 * saw * math.sin(math.pi * min(1, t / 0.26)) * (0.6 + 0.4 * r.random())
    return lowpass(out, 0.7)


# 3) 한 방: 멀쩡한 나무를 한 번에 쓰러뜨림 → "쾅!"
def tree_hit_heavy():
    r = random.Random(23)
    n = int(SR * 1.1)
    out = [0.0] * n
    # 깊게 떨어지는 쿵 (몸으로 느껴지는 저음)
    for i in range(n):
        t = i / SR
        f = 42 + 110 * math.exp(-t / 0.05)
        out[i] += 1.0 * math.sin(TAU * f * t) * env(t, 0.002, 0.28)
    # 폭발하듯 퍼지는 잡음 (먹먹하게)
    boom = lowpass([r.uniform(-1, 1) * env(i / SR, 0.002, 0.12) for i in range(int(SR * 0.6))], 0.08)
    add(out, boom, 0, 2.2)
    # 위에 얹는 나무 타격 (크게)
    add(out, wood_tok(r, 0.8, int(SR * 0.3)), 0, 0.9)
    # 와장창 부서지는 나뭇조각들
    crackles(r, out, 0.03, 0.55, 40, 0.5, 0.2)
    # 쓰러지며 땅을 울리는 여운
    rumble = lowpass([r.uniform(-1, 1) * env(i / SR, 0.1, 0.25) for i in range(int(SR * 0.8))], 0.02)
    add(out, rumble, int(SR * 0.15), 1.5)
    return out


# ---------------- 나무가 달리는 소리: 뿌리 두 개가 가볍게 "토독" + 흙 살짝 + 잎이 "휙" ----------------
def root_footfall(r, pitch):
    """뿌리 하나가 땅을 딛는 소리: 가볍고 짧은 "톡" (발끝으로 콕 찍듯)"""
    n = int(SR * 0.05)
    out = []
    ph1 = ph2 = 0.0
    for i in range(n):
        t = i / SR
        ph1 += TAU * (260 + 180 * math.exp(-t / 0.004)) * pitch / SR
        ph2 += TAU * 1150 * pitch / SR
        out.append(0.6 * math.sin(ph1) * env(t, 0.0008, 0.011) + 0.45 * math.sin(ph2) * env(t, 0.0004, 0.006))
    click = highpass([r.uniform(-1, 1) * env(i / SR, 0.0002, 0.002) for i in range(int(SR * 0.008))], 0.6)
    add(out, click, 0, 0.5)
    return out


def tree_step(seed, pitch):
    r = random.Random(seed)
    n = int(SR * 0.16)
    out = [0.0] * n
    # 토 - 독 (빠른 발놀림: 간격 좁게, 두 번째는 조금 작고 높이가 다름)
    gap = r.uniform(0.03, 0.042)
    add(out, root_footfall(r, pitch), 0, 1.0)
    add(out, root_footfall(r, pitch * r.uniform(1.06, 1.15)), int(SR * gap), 0.65)
    # 흙 차는 소리: 밝은 잡음이 짧게 "삭"
    for k, at in enumerate((0.004, gap + 0.004)):
        scuff = highpass(lowpass([r.uniform(-1, 1) for _ in range(int(SR * 0.03))], 0.6), 0.25)
        scuff = [x * env(i / SR, 0.001, 0.008) for i, x in enumerate(scuff)]
        add(out, scuff, int(SR * at), 0.35 if k == 0 else 0.25)
    # 잎이 바람을 가르는 "휙": 커졌다 작아지는 높은 잡음, 살짝 떨림
    m = int(SR * 0.12)
    swish = highpass([r.uniform(-1, 1) for _ in range(m)], 0.4)
    rate = r.uniform(40, 55)
    for i in range(m):
        t = i / SR
        swish[i] *= math.sin(math.pi * t / (m / SR)) ** 2 * (0.65 + 0.35 * math.sin(TAU * rate * t))
    add(out, lowpass(swish, 0.6), int(SR * 0.012), 0.3)
    return out


# ---------------- 나무 획득음: 밝게 올라가는 4음 ----------------
def tree_get():
    out = buf(0.75)
    notes = [523.25, 659.25, 783.99, 1046.5]   # 도 미 솔 도
    for k, f in enumerate(notes):
        n = int(SR * (0.35 if k == 3 else 0.18))
        tone = []
        for i in range(n):
            t = i / SR
            # 사각파 + 사인 섞어서 부드러운 8비트 느낌
            sq = 1.0 if math.sin(TAU * f * t) >= 0 else -1.0
            tone.append((0.35 * sq + 0.8 * math.sin(TAU * f * t) + 0.25 * math.sin(TAU * f * 2 * t)) * env(t, 0.004, 0.09 if k < 3 else 0.16))
        add(out, tone, int(SR * 0.075 * k), 0.8)
    # 반짝이
    r = random.Random(7)
    for k in range(5):
        f = r.choice([2093, 2637, 3136])
        sp = [math.sin(TAU * f * i / SR) * env(i / SR, 0.002, 0.05) for i in range(int(SR * 0.2))]
        add(out, sp, int(SR * (0.25 + 0.06 * k)), 0.15)
    return out


# ---------------- 장비 장착: 쇠 "챙" + 손잡이 잡는 소리 ----------------
def equip():
    r = random.Random(3)
    n = int(SR * 0.6)
    out = [0.0] * n
    # 휙 (짧은 바람소리)
    wn = highpass([r.uniform(-1, 1) for _ in range(int(SR * 0.09))], 0.25)
    add(out, [x * math.sin(math.pi * i / len(wn)) for i, x in enumerate(wn)], 0, 0.35)
    # 쇠 울림 (안 어울리는 배음 = 금속 느낌)
    at = int(SR * 0.06)
    parts = [(1320, 1.0, 0.22), (2010, 0.6, 0.16), (2950, 0.45, 0.11), (4180, 0.3, 0.07), (5320, 0.18, 0.05)]
    for i in range(n - at):
        t = i / SR
        v = sum(a * math.sin(TAU * f * t) * env(t, 0.001, d) for f, a, d in parts)
        out[at + i] += v * 0.5
    # 딸깍
    click = [r.uniform(-1, 1) * env(i / SR, 0.0003, 0.006) for i in range(int(SR * 0.03))]
    add(out, click, at, 0.6)
    thump = [math.sin(TAU * 110 * i / SR) * env(i / SR, 0.002, 0.04) for i in range(int(SR * 0.15))]
    add(out, thump, at, 0.5)
    return out


# ---------------- 팝업 열기/닫기: 짧은 "뽁" ----------------
def ui_pop(up):
    n = int(SR * 0.16)
    out, ph = [], 0.0
    for i in range(n):
        t = i / SR
        k = min(1.0, t / 0.07)
        f = (420 + 520 * k) if up else (900 - 480 * k)
        ph += TAU * f / SR
        out.append((math.sin(ph) + 0.2 * math.sin(2 * ph)) * env(t, 0.003, 0.045))
    # 두 번째 작은 음 (열 땐 위로, 닫을 땐 아래로)
    f2 = 1320 if up else 520
    tail = [math.sin(TAU * f2 * i / SR) * env(i / SR, 0.002, 0.03) for i in range(int(SR * 0.1))]
    add(out, tail, int(SR * 0.05), 0.35)
    return out


# ---------------- 기술 배우기: 위로 올라가는 반짝 화음 ----------------
def skill_learn():
    out = buf(0.9)
    notes = [392.0, 523.25, 659.25, 783.99, 1046.5]   # 솔 도 미 솔 도 (빠르게 위로)
    for k, f in enumerate(notes):
        last = k == len(notes) - 1
        n = int(SR * (0.5 if last else 0.14))
        tone = [(0.7 * math.sin(TAU * f * i / SR) + 0.3 * math.sin(TAU * f * 2 * i / SR) + 0.12 * math.sin(TAU * f * 3 * i / SR))
                * env(i / SR, 0.003, 0.22 if last else 0.07) for i in range(n)]
        add(out, tone, int(SR * 0.055 * k), 0.75)
    # 마지막에 반짝이 여러 개
    r = random.Random(11)
    for k in range(8):
        f = r.choice([2093, 2349, 2637, 3136, 3520])
        sp = [math.sin(TAU * f * i / SR) * env(i / SR, 0.002, 0.06) for i in range(int(SR * 0.25))]
        add(out, sp, int(SR * (0.28 + 0.045 * k)), 0.12)
    return out


# ---------------- 상점에서 사기: 동전 "짤랑" 두 번 ----------------
def coin_clink(r, base):
    n = int(SR * 0.35)
    parts = [(base, 1.0, 0.09), (base * 1.5, 0.55, 0.07), (base * 2.76, 0.35, 0.05), (base * 4.1, 0.2, 0.03)]
    out = []
    for i in range(n):
        t = i / SR
        out.append(sum(a * math.sin(TAU * f * t) * env(t, 0.0008, d) for f, a, d in parts))
    click = [r.uniform(-1, 1) * env(i / SR, 0.0002, 0.003) for i in range(int(SR * 0.01))]
    add(out, click, 0, 0.4)
    return out


def shop_buy():
    r = random.Random(21)
    out = buf(0.6)
    add(out, coin_clink(r, 2200), 0, 0.8)
    add(out, coin_clink(r, 2650), int(SR * 0.09), 0.7)
    add(out, coin_clink(r, 2400), int(SR * 0.16), 0.45)
    return out


# ---------------- 무기 휘두르기: 바람 가르는 "휙" ----------------
def swing():
    r = random.Random(5)
    n = int(SR * 0.22)
    noise = [r.uniform(-1, 1) for _ in range(n)]
    out, y = [], 0.0
    for i, v in enumerate(noise):
        t = i / n
        k = 0.05 + 0.5 * math.sin(math.pi * t) ** 2   # 가운데에서 가장 밝게 (휙 지나가는 느낌)
        y += k * (v - y)
        out.append(y * math.sin(math.pi * t) ** 1.5)
    return highpass(out, 0.08)


# ---------------- 로딩: 부드럽게 내려오는 종소리 ----------------
def loading():
    out = buf(1.4)
    notes = [1046.5, 880.0, 783.99, 659.25]   # 도 라 솔 미 (천천히 아래로)
    for k, f in enumerate(notes):
        n = int(SR * 0.9)
        tone = [(math.sin(TAU * f * i / SR) + 0.25 * math.sin(TAU * f * 2.01 * i / SR)) * env(i / SR, 0.01, 0.35) for i in range(n)]
        add(out, tone, int(SR * 0.13 * k), 0.5)
    return lowpass(out, 0.5)


# ---------------- BGM: 느긋한 농장 낮 (100 BPM, 16마디 반복) ----------------
def bgm():
    bpm = 100
    beat = 60 / bpm
    bars = 16
    total = int(SR * beat * 4 * bars)
    out = [0.0] * total
    r = random.Random(11)

    def hz(m): return 440 * 2 ** ((m - 69) / 12)

    def pluck(f, dur, bright=0.3, decay=0.35):  # 기타·하프 같은 뜯는 소리
        n = int(SR * dur)
        o = []
        for i in range(n):
            t = i / SR
            tri = 2 / math.pi * math.asin(math.sin(TAU * f * t))
            o.append((tri * (1 - bright) + bright * math.sin(TAU * 2 * f * t)) * env(t, 0.004, decay))
        return o

    def lead(f, dur):  # 멜로디: 부드러운 사각파 + 비브라토
        n = int(SR * dur)
        o, ph = [], 0.0
        for i in range(n):
            t = i / SR
            ph += TAU * f * (1 + 0.004 * math.sin(TAU * 5 * t) * min(1, t / 0.15)) / SR
            s = math.sin(ph)
            sq = math.tanh(3 * s)
            rel = min(1.0, (dur - t) / 0.06)
            o.append((0.55 * sq + 0.45 * s) * min(1, t / 0.015) * (0.75 + 0.25 * math.exp(-t / 0.2)) * rel)
        return lowpass(o, 0.25)

    # 코드: C  Am  F  G  /  C  Em  F  G   (2바퀴 = 16마디)
    chords = [[60, 64, 67], [57, 60, 64], [53, 57, 60], [55, 59, 62],
              [60, 64, 67], [52, 55, 59], [53, 57, 60], [55, 59, 62]] * 2
    roots = [48, 45, 41, 43, 48, 40, 41, 43] * 2
    for b in range(bars):
        t0 = int(SR * beat * 4 * b)
        ch = chords[b]
        # 아르페지오 (8분음표)
        pattern = [0, 1, 2, 1, 0, 2, 1, 2]
        for k, p in enumerate(pattern):
            note = ch[p] + (12 if k in (2, 5) else 0)
            add(out, pluck(hz(note), beat * 1.5, 0.25, 0.28), t0 + int(SR * beat / 2 * k), 0.16, wrap=True)
        # 베이스 (1, 3박 + 3박 뒤 5도)
        for k, (st, iv) in enumerate([(0, 0), (2, 0), (3.5, 7)]):
            add(out, pluck(hz(roots[b] - 12 + iv), beat * 1.2, 0.05, 0.4), t0 + int(SR * beat * st), 0.32, wrap=True)
        # 살짝 킥 (1박), 쉐이커 (8분 뒷박)
        kick = [math.sin(TAU * (55 + 60 * math.exp(-i / SR / 0.03)) * i / SR) * env(i / SR, 0.002, 0.08) for i in range(int(SR * 0.25))]
        add(out, kick, t0, 0.35, wrap=True)
        for k in range(8):
            if k % 2 == 1:
                sh = highpass([r.uniform(-1, 1) * env(i / SR, 0.004, 0.025) for i in range(int(SR * 0.08))], 0.5)
                add(out, sh, t0 + int(SR * beat / 2 * k), 0.06, wrap=True)

    # 멜로디 (5음 음계, 마디당 (음, 박 위치, 길이))
    G4, A4, C5, D5, E5, G5, A5 = 67, 69, 72, 74, 76, 79, 81
    phrase_a = [
        [(E5, 0, 1), (D5, 1, .5), (C5, 1.5, 1.5), (D5, 3, 1)],
        [(E5, 0, 1.5), (G5, 1.5, .5), (E5, 2, 2)],
        [(C5, 0, 1), (D5, 1, 1), (E5, 2, 1), (C5, 3, 1)],
        [(D5, 0, 3), (G4, 3, 1)],
        [(E5, 0, 1), (D5, 1, .5), (C5, 1.5, 1.5), (D5, 3, 1)],
        [(E5, 0, 1), (G5, 1, 1), (A5, 2, 2)],
        [(G5, 0, 1), (E5, 1, 1), (D5, 2, 1), (E5, 3, 1)],
        [(C5, 0, 3.5)],
    ]
    phrase_b = [
        [(G5, 0, 1.5), (E5, 1.5, .5), (G5, 2, 1), (A5, 3, 1)],
        [(G5, 0, 2), (E5, 2, 2)],
        [(A5, 0, 1), (G5, 1, 1), (E5, 2, 1), (D5, 3, 1)],
        [(E5, 0, 1.5), (D5, 1.5, .5), (71, 2, 2)],
        [(C5, 0, 1), (E5, 1, 1), (G5, 2, 1.5), (E5, 3.5, .5)],
        [(D5, 0, 2), (E5, 2, 1), (G4, 3, 1)],
        [(A4, 0, 1), (C5, 1, 1), (D5, 2, 1), (E5, 3, 1)],
        [(C5, 0, 4)],
    ]
    for b, bar in enumerate(phrase_a + phrase_b):
        t0 = SR * beat * 4 * b
        for note, st, ln in bar:
            add(out, lead(hz(note), beat * ln * 0.95), int(t0 + SR * beat * st), 0.13, wrap=True)

    # 살짝 공간감 (짧은 에코, 반복 경계에서도 자연스럽게)
    d = int(SR * beat * 0.75)
    echo = [out[(i - d) % total] * 0.22 for i in range(total)]
    out = [a + b for a, b in zip(out, echo)]
    return out


def load(path):
    with wave.open(path) as w:
        n = w.getnframes()
        return [v / 32767 for v in struct.unpack("<%dh" % n, w.readframes(n))]


# 따로 들을/쓸 때용: 처음은 점점 커지고 끝은 점점 작아지게 (게임은 반복용 원본을 쓰고 코드로 페이드)
def fade_in_out(x, fade_in, fade_out):
    n = len(x)
    a, b = int(SR * fade_in), int(SR * fade_out)
    out = list(x)
    for i in range(a):
        k = i / a
        out[i] *= k * k                      # 천천히 시작해서 커짐
    for i in range(b):
        k = 1 - i / b
        out[n - b + i] *= k * k              # 점점 작아져서 0
    return out


if __name__ == "__main__":
    import sys
    only = sys.argv[1] if len(sys.argv) > 1 else None   # 예: python3 Tools/make_sounds.py hit
    if only in (None, "hit"):
        save(os.path.join(SFX, "tree_hit_block.wav"), tree_hit_block())
    if only in (None, "step"):
        for k, (seed, p) in enumerate([(31, 1.0), (32, 0.92), (33, 1.08)], 1):
            save(os.path.join(SFX, "tree_step_%d.wav" % k), tree_step(seed, p), 0.8)
    if only is None:
        save(os.path.join(SFX, "tree_get.wav"), tree_get())
        save(os.path.join(SFX, "equip.wav"), equip())
        save(os.path.join(SFX, "ui_open.wav"), ui_pop(True), 0.7)
        save(os.path.join(SFX, "ui_close.wav"), ui_pop(False), 0.7)
        music = bgm()
        save(os.path.join(BGM, "farm_bgm.wav"), music, 0.6)
        save(os.path.join(ROOT, "Assets/Audio/BGM/farm_bgm_fade.wav"), fade_in_out(music, 3.0, 6.0), 0.6)
    if only in (None, "new"):   # 기술·상점·휘두르기·로딩 소리
        save(os.path.join(SFX, "skill_learn.wav"), skill_learn(), 0.75)
        save(os.path.join(SFX, "shop_buy.wav"), shop_buy(), 0.75)
        save(os.path.join(SFX, "swing.wav"), swing(), 0.6)
        save(os.path.join(SFX, "loading.wav"), loading(), 0.6)
    if only == "fade":   # 이미 만든 farm_bgm.wav 로 페이드 버전만
        save(os.path.join(ROOT, "Assets/Audio/BGM/farm_bgm_fade.wav"), fade_in_out(load(os.path.join(BGM, "farm_bgm.wav")), 3.0, 6.0), 0.6)
