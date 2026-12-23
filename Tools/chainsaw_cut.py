# 전기톱 녹음에서 세게 가는 부분만 잘라, 끊김 없이 반복되는 소리를 만든다.
# 사용법: python3 Tools/chainsaw_cut.py <녹음.wav (16비트, 모노)> <나오는 파일.wav>
import array, math, sys, wave

START, END = 4.65, 6.40   # 녹음에서 쓸 부분 (초)
BLEND = 0.20              # 끝과 처음을 겹쳐 잇는 길이 (초)
LOUD = 6000               # 맞출 크기 (평균)
PEAK = 30000              # 가장 큰 순간이 넘지 않을 크기

w = wave.open(sys.argv[1])
assert w.getnchannels() == 1 and w.getsampwidth() == 2
rate = w.getframerate()
raw = array.array('h', w.readframes(w.getnframes()))
a, b, m = int(START * rate), int(END * rate), int(BLEND * rate)
out = [float(x) for x in raw[a:b]]
# 끝난 다음에 이어질 소리를 처음에 겹치면, 끝 → 처음이 자연스럽게 이어짐
for i in range(m):
    t = i / m
    out[i] = raw[a + i] * math.sqrt(t) + raw[b + i] * math.sqrt(1 - t)
gain = LOUD / math.sqrt(sum(x * x for x in out) / len(out))
data = array.array('h', (int(PEAK * math.tanh(x * gain / PEAK)) for x in out))
o = wave.open(sys.argv[2], 'wb')
o.setnchannels(1); o.setsampwidth(2); o.setframerate(rate); o.writeframes(data.tobytes()); o.close()
print(f'{len(out) / rate:.2f}초, {gain:.2f}배, 가장 큰 값 {max(map(abs, data))}, 이음매 차이 {abs(data[0] - data[-1])}')
