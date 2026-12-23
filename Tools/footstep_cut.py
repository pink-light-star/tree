# 걷는 소리 녹음에서 또렷한 걸음만 잘라 발소리 파일을 만든다.
# 사용법: python3 Tools/footstep_cut.py <녹음.wav (16비트)> <나오는 폴더>
import array, math, sys, wave

STEPS = [1.32, 2.90, 5.02, 6.48, 9.38, 10.76]   # 녹음에서 발이 닿는 때 (초)
BEFORE, AFTER = 0.07, 0.21                      # 닿기 전 / 뒤로 남길 길이 (초)
LOUD = 6000                                     # 맞출 크기 (평균)
PEAK = 30000                                    # 가장 큰 순간이 넘지 않을 크기

w = wave.open(sys.argv[1])
rate, ch = w.getframerate(), w.getnchannels()
raw = array.array('h', w.readframes(w.getnframes()))
mono = [sum(raw[i:i + ch]) / ch for i in range(0, len(raw), ch)]

for n, t in enumerate(STEPS, 1):
    # 적어 둔 때 근처에서 가장 큰 순간을 닿는 순간으로
    a, b = int((t - 0.02) * rate), int((t + 0.04) * rate)
    hit = max(range(a, b), key=lambda i: abs(mono[i]))
    part = mono[hit - int(BEFORE * rate):hit + int(AFTER * rate)]
    # 낮은 웅웅거림 빼기 (80Hz 아래)
    k, px, y, out = 1 / (1 + 2 * math.pi * 80 / rate), part[0], 0.0, []
    for x in part:
        y = k * (y + x - px); px = x; out.append(y)
    # 앞뒤를 부드럽게 (딱 끊기는 소리 막기)
    fi, fo = int(0.03 * rate), int(0.12 * rate)
    for i in range(fi): out[i] *= i / fi
    for i in range(fo): out[-1 - i] *= i / fo
    rms = math.sqrt(sum(x * x for x in out) / len(out))
    top = max(abs(x) for x in out)
    # 크게 키우되, 튀는 순간만 부드럽게 눌러서 깨지지 않게
    gain = LOUD / rms
    data = array.array('h', (int(PEAK * math.tanh(x * gain / PEAK)) for x in out))
    o = wave.open(f'{sys.argv[2]}/footstep_walk_{n}.wav', 'wb')
    o.setnchannels(1); o.setsampwidth(2); o.setframerate(rate); o.writeframes(data.tobytes()); o.close()
    print(n, f'닿는 때 {hit / rate:.3f}초, 원래 크기 {rms:.0f}/{top:.0f}, {gain:.1f}배')
