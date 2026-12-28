#!/usr/bin/env python3
"""양 리그 생성기: Pivots.csv + 아래 동작 정의 → 프리팹, 애니메이션 클립 7개, 컨트롤러.

    python3 ArtSource/Sheep/build_sheep_rig.py

주의: 다시 실행하면 Assets/Sheep/Animations 의 클립을 덮어씁니다.
Unity의 Animation 창에서 클립을 직접 고친 뒤에는 실행하지 마세요.

단위: 위치는 원화 픽셀(위쪽이 +), 회전은 도(반시계 방향이 + = 고개를 드는 방향), 시간은 초.
"""
import csv, hashlib, math, os, re, zlib

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..')) + '/'
PPU = 450.0                 # 클수록 게임에서 양이 작아짐
GROUND = (632, 1085)        # 발이 닿는 바닥 (원화 픽셀)
WOOL = {'Body': (0.032, 1.0), 'Forelock': (0.035, 0.35)}   # 이름: (둥실거림, 출렁임)

def guid(path): return hashlib.md5(('sheepfarm:' + path).encode()).hexdigest()
def write(path, text):
    os.makedirs(os.path.dirname(ROOT + path), exist_ok=True)
    open(ROOT + path, 'w', encoding='utf-8', newline='\n').write(text)
def num(v):
    s = f'{v:.6f}'.rstrip('0').rstrip('.')
    return '0' if s in ('-0', '') else s

# ------------------------------------------------------------------ 뼈대
parts = {r['name']: r for r in csv.DictReader(open(ROOT + 'ArtSource/Sheep/Pivots.csv', encoding='utf-8-sig'))}
pivot = {n: (float(r['pivot_x_from_left_px']), float(r['pivot_y_from_top_px'])) for n, r in parts.items()}
parent = {n: r['parent'] for n, r in parts.items()}
pivot['Root'] = GROUND; parent['Root'] = ''
pivot['Mouth_Point'] = (1105, 625); parent['Mouth_Point'] = 'Face'
pivot['Grass'] = (1150, 640); parent['Grass'] = 'Face'
def path_of(n): return n if parent[n] == '' else path_of(parent[n]) + '/' + n
def rest_of(n):
    if parent[n] == '': return (0.0, 0.0)
    px, py = pivot[parent[n]]; x, y = pivot[n]
    return ((x - px) / PPU, (py - y) / PPU)

# ------------------------------------------------------------------ 곡선
class Curve:
    """keys: (시간, 값) 또는 (시간, 값, 들어오는 기울기, 나가는 기울기). 기울기를 안 주면 부드럽게 자동."""
    def __init__(self, keys, loop):
        keys = sorted(keys, key=lambda k: k[0]); self.k = []
        n = len(keys)
        for i, key in enumerate(keys):
            t, v = key[0], key[1]
            if len(key) == 4: self.k.append((t, v, key[2], key[3])); continue
            if loop and n > 2 and i in (0, n - 1):
                span = keys[-1][0] - keys[0][0]
                a = (keys[n - 2][0] - span, keys[n - 2][1]); b = keys[1]
                a, b = ((a[0] + keys[0][0], a[1]), b) if i == 0 else (keys[n - 2], (keys[1][0] + span, keys[1][1]))
            elif i in (0, n - 1): self.k.append((t, v, 0.0, 0.0)); continue
            else: a, b = keys[i - 1], keys[i + 1]
            s1 = (v - a[1]) / (t - a[0]); s2 = (b[1] - v) / (b[0] - t)
            m = 0.0 if s1 * s2 <= 0 else (b[1] - a[1]) / (b[0] - a[0])
            if m: m = math.copysign(min(abs(m), 3 * abs(s1), 3 * abs(s2)), m)
            self.k.append((t, v, m, m))
    def at(self, t):
        """(값, 기울기)"""
        k = self.k
        if t <= k[0][0]: return k[0][1], k[0][3]
        for a, b in zip(k, k[1:]):
            if t <= b[0] + 1e-9:
                h = b[0] - a[0]; u = (t - a[0]) / h; m0, m1 = a[3] * h, b[2] * h
                c3 = 2 * a[1] + m0 - 2 * b[1] + m1; c2 = -3 * a[1] - 2 * m0 + 3 * b[1] - m1
                return ((c3 * u + c2) * u + m0) * u + a[1], (3 * c3 * u * u + 2 * c2 * u + m0) / h
        return k[-1][1], k[-1][2]
    def both(self, t):
        for q in self.k:
            if abs(q[0] - t) < 1e-6: return q[1:]
        v, s = self.at(t); return v, s, s

class Clip:
    def __init__(self, name, length, loop):
        self.name, self.length, self.loop = name, length, loop
        self.c = {}; self.events = []
    def set(self, node, prop, keys):
        ks = [(k[0],) + tuple(k[1:]) for k in keys]
        if self.loop and abs(ks[-1][0] - self.length) > 1e-6: ks.append((self.length,) + tuple(ks[0][1:]))
        assert ks[0][0] == 0 and all(a[0] < b[0] for a, b in zip(ks, ks[1:])), (self.name, node, prop, ks)
        self.c.setdefault(node, {})[prop] = Curve(ks, self.loop)
    # u: 0~1 로 적은 주기 시간
    def u(self, node, prop, keys): self.set(node, prop, [(k[0] * self.length,) + tuple(k[1:]) for k in keys])
    def wave(self, node, prop, amp, cycles=1, phase=0.0, base=0.0):
        """부드러운 반복 흔들림. phase: 0~1, 0이면 +amp 에서 시작"""
        n = 4 * cycles; w = 2 * math.pi * cycles / self.length; ks = []
        for i in range(n + 1):
            t = self.length * i / n; a = w * t - 2 * math.pi * phase
            s = -amp * w * math.sin(a); ks.append((t, base + amp * math.cos(a), s, s))
        self.set(node, prop, ks)

LEGS = ('Leg_Hind_Near', 'Leg_Front_Near', 'Leg_Hind_Far', 'Leg_Front_Far')
FAR_HIND_DROP = -62   # 먼 쪽 뒷다리는 원화에서 몸 안에 숨어 있어 그만큼 내려서 씀

# ------------------------------------------------------------------ 동작
def idle():
    c = Clip('Idle', 2.4, True)
    c.wave('Root', 'sy', 0.012, 1, 0.5, 1.0); c.wave('Root', 'sx', 0.010, 1, 0.0, 1.0)
    c.wave('Body', 'y', 3, 1, 0.5)
    c.wave('Face', 'y', 4, 1, 0.65); c.wave('Face', 'rot', 1.2, 1, 0.7)
    c.wave('Forelock', 'y', 3, 1, 0.8)
    c.set('Ear_Near', 'rot', [(0, 0), (0.9, 3), (1.5, -2), (1.62, 9), (1.74, -4), (1.9, 1)])
    c.set('Ear_Far', 'rot', [(0, 0), (0.9, -3), (1.5, 1), (1.62, -7), (1.74, 3), (1.9, -1)])
    c.wave('Tail', 'rot', 5, 2, 0.2)
    c.set('Eye', 'sy', [(0, 1), (0.7, 1), (0.76, 0.2), (0.84, 1), (2.0, 1)])
    c.set('Body', 'ripple', [(0, 1), (1.2, 1.15)])
    return c

def gait(c, legs, swing, lift, drop):
    """legs: {다리: 위상}. 앞에서 뒤로 밀고(땅) → 들어서 앞으로 되돌림(공중)"""
    for leg, ph in legs.items():
        base = -drop + (FAR_HIND_DROP if leg == 'Leg_Hind_Far' else 0)
        c.wave(leg, 'rot', swing, 1, ph)
        ks = []
        for u, v in ((0.0, 0), (0.5, 0), (0.75, lift)):
            ks.append(((u + ph) % 1.0, base + v))
        ks.sort()
        if ks[0][0] > 1e-6:   # 주기 시작점의 값을 채워 넣음
            tmp = Curve([(u - 1, v) for u, v in ks] + ks + [(u + 1, v) for u, v in ks], False)
            v0, s0 = tmp.at(0.0)
            ks = [(0.0, v0, s0 / c.length, s0 / c.length)] + ks
        c.u(leg, 'y', ks)

def walk():
    c = Clip('Walk', 0.8, True)
    drop = 30
    gait(c, {'Leg_Hind_Near': 0.0, 'Leg_Front_Far': 0.05, 'Leg_Front_Near': 0.5, 'Leg_Hind_Far': 0.55}, 24, 26, drop)
    c.wave('Body', 'y', 8, 2, 0.5, drop + 4)
    c.wave('Body', 'rot', 1.8, 1, 0.1)
    c.wave('Root', 'sy', 0.015, 2, 0.6, 1.0); c.wave('Root', 'sx', 0.012, 2, 0.1, 1.0)
    c.wave('Face', 'y', 6, 2, 0.72); c.wave('Face', 'x', 5, 2, 0.3); c.wave('Face', 'rot', 2.2, 1, 0.3)
    c.wave('Forelock', 'y', 5, 2, 0.85); c.wave('Forelock', 'rot', 1.5, 1, 0.45)
    c.wave('Ear_Near', 'rot', 8, 2, 0.8); c.wave('Ear_Far', 'rot', 7, 2, 0.3)
    c.wave('Tail', 'rot', 14, 2, 0.25)
    c.wave('Body', 'ripple', 0.2, 2, 0.2, 1.4)
    return c

def run():
    c = Clip('Run', 0.46, True)
    drop = 46
    gait(c, {'Leg_Hind_Near': 0.0, 'Leg_Hind_Far': 0.1, 'Leg_Front_Near': 0.45, 'Leg_Front_Far': 0.55}, 40, 34, drop)
    c.wave('Root', 'y', 28, 1, 0.8, 28)
    c.wave('Root', 'sx', 0.045, 1, 0.75, 1.01); c.wave('Root', 'sy', 0.045, 1, 0.25, 0.99)
    c.wave('Body', 'y', 6, 1, 0.8, drop); c.wave('Body', 'rot', 7.5, 1, 0.55, -2)
    c.wave('Face', 'y', 9, 1, 0.0); c.wave('Face', 'x', 8, 1, 0.3, 8); c.wave('Face', 'rot', 5, 1, 0.1, -2)
    c.wave('Forelock', 'y', 8, 1, 0.15); c.wave('Forelock', 'x', 5, 1, 0.4, -8); c.wave('Forelock', 'rot', 3, 1, 0.2, 3)
    c.wave('Ear_Near', 'rot', 12, 1, 0.1, -16); c.wave('Ear_Far', 'rot', 11, 1, 0.6, 14)
    c.wave('Tail', 'rot', 18, 1, 0.3, -6)
    c.wave('Body', 'ripple', 0.4, 1, 0.2, 1.8)
    return c

def hop_arc(t0, t1, height):
    """포물선: 땅을 박차는 순간과 닿는 순간은 부드럽지 않고 딱 끊어짐"""
    tm = (t0 + t1) / 2; s = 2 * height / (tm - t0)
    return [(t0, 0, 0, s), (tm, height, 0, 0), (t1, 0, -s, 0)]

def leap_pose(c, t0, t1, end, spread, drop):
    """뛰는 동안의 다리: 박차기 → 앞뒤로 쭉 → 착지"""
    tm = (t0 + t1) / 2
    for leg in LEGS:
        front = 'Front' in leg; far = 'Far' in leg
        d = FAR_HIND_DROP if leg == 'Leg_Hind_Far' else 0
        a = spread * (1 if front else -1) * (0.8 if far else 1)
        c.set(leg, 'rot', [(0, 0), (t0, -8 if front else 8), (tm - 0.05, a), (t1 - 0.03, a * 0.25), (t1 + 0.12, 0), (end, 0)])
        c.set(leg, 'y', [(0, d), (t0 - 0.03, d + 10), (t0 + 0.08, d - drop), (t1 - 0.05, d - drop * 0.8), (t1 + 0.07, d + 12), (end, d)])

def jump():
    c = Clip('Jump', 0.95, True)
    a, b = 0.24, 0.70
    c.set('Root', 'y', [(0, 0)] + hop_arc(a, b, 215))
    c.set('Root', 'sx', [(0, 1), (0.15, 1.10), (a + 0.04, 0.92), (0.47, 1.0), (b, 0.96), (b + 0.07, 1.13), (0.88, 0.98)])
    c.set('Root', 'sy', [(0, 1), (0.15, 0.85), (a + 0.04, 1.12), (0.47, 1.0), (b, 1.05), (b + 0.07, 0.82), (0.88, 1.03)])
    leap_pose(c, a, b, c.length, 34, 44)
    c.set('Body', 'rot', [(0, 0), (0.15, -2), (0.32, 7), (0.47, 1), (0.66, -6), (0.80, 1)])
    c.set('Face', 'rot', [(0, 0), (0.15, -5), (0.34, 7), (0.52, 3), (0.70, -7), (0.82, 2)])
    c.set('Face', 'y', [(0, 0), (0.15, -10), (0.34, 4), (0.55, 12), (0.76, -16), (0.88, 5)])
    c.set('Forelock', 'y', [(0, 0), (0.16, 0), (0.32, 0), (0.58, 16), (0.77, -12), (0.88, 5)])
    c.set('Ear_Near', 'rot', [(0, 0), (0.16, 8), (0.32, 24), (0.58, -28), (0.76, 16), (0.88, -5)])
    c.set('Ear_Far', 'rot', [(0, 0), (0.16, -8), (0.32, -22), (0.58, 26), (0.76, -14), (0.88, 5)])
    c.set('Tail', 'rot', [(0, 0), (0.16, -8), (0.34, 22), (0.58, -24), (0.76, 14), (0.88, -5)])
    c.set('Eye', 'sy', [(0, 1), (0.36, 1), (0.44, 0.42), (0.60, 0.42), (0.68, 1)])
    c.set('Body', 'puff', [(0, 0), (0.15, -0.02), (0.47, 0.035), (0.74, -0.015), (0.84, 0.02)])
    c.set('Body', 'ripple', [(0, 1.2), (0.47, 1.8)])
    return c

def shake():
    c = Clip('Shake', 1.6, False)
    end = c.length
    # 1) 0.00~0.85초: 좌우로 부르르
    t0, t1, n = 0.14, 0.84, 11              # 11번 방향을 바꿈
    ts = [t0 + (t1 - t0) * i / (n - 1) for i in range(n)]
    env = [0.35, 0.7, 1, 1, 1, 1, 1, 1, 0.95, 0.75, 0.4]
    def rattle(node, prop, amp, lag=0.0, base=0.0, flip=1, tail=()):
        ks = [(0, 0 if base == 0 else base)] + [(t + lag, base + flip * amp * e * (1 if i % 2 else -1)) for i, (t, e) in enumerate(zip(ts, env))]
        c.set(node, prop, ks + list(tail) + ([] if tail and tail[-1][0] == end else [(end, base)]))
    a, b = 1.02, 1.36                       # 2) 뿅! 뛰어올랐다가 착지
    rattle('Body', 'rot', 7, tail=[(0.96, -2), (1.08, 6), (1.32, -4), (1.45, 1), (end, 0)])
    rattle('Body', 'x', 18, tail=[(0.96, 0), (end, 0)])
    rattle('Body', 'sway', 1.4, 0.015, tail=[(0.95, 0), (end, 0)])
    rattle('Face', 'rot', 11, 0.03, flip=-1, tail=[(0.98, -6), (1.10, 9), (1.34, -6), (1.46, 2), (end, 0)])
    rattle('Face', 'x', 14, 0.03, flip=-1, tail=[(0.98, 0), (end, 0)])
    rattle('Forelock', 'rot', 8, 0.05, tail=[(0.99, 0), (end, 0)])
    rattle('Ear_Near', 'rot', 34, 0.045, tail=[(0.99, 10), (1.09, 26), (1.27, -28), (1.42, 14), (1.52, -4), (end, 0)])
    rattle('Ear_Far', 'rot', 32, 0.045, flip=-1, tail=[(0.99, -10), (1.09, -24), (1.27, 26), (1.42, -12), (1.52, 4), (end, 0)])
    rattle('Tail', 'rot', 30, 0.04, flip=-1, tail=[(0.99, -8), (1.10, 24), (1.27, -24), (1.42, 12), (end, 0)])
    c.set('Root', 'y', [(0, 0)] + hop_arc(a, b, 190) + [(end, 0)])
    c.set('Root', 'sx', [(0, 1), (0.12, 1.06), (0.5, 1.02), (0.84, 1.03), (0.95, 1.15), (a + 0.04, 0.88), (1.19, 1.03), (b, 0.97), (b + 0.07, 1.12), (1.52, 0.985), (end, 1)])
    c.set('Root', 'sy', [(0, 1), (0.12, 0.92), (0.5, 0.97), (0.84, 0.95), (0.95, 0.79), (a + 0.04, 1.17), (1.19, 1.0), (b, 1.04), (b + 0.07, 0.84), (1.52, 1.02), (end, 1)])
    leap_pose(c, a, b, end, 32, 44)
    c.set('Face', 'y', [(0, 0), (0.12, -8), (0.84, -6), (0.95, -18), (1.10, 8), (1.25, 12), (1.42, -14), (1.52, 4), (end, 0)])
    c.set('Forelock', 'y', [(0, 0), (0.95, 0), (1.08, 0), (1.26, 16), (1.42, -10), (end, 0)])
    c.set('Eye', 'sy', [(0, 1), (0.10, 0.32), (0.93, 0.32), (1.04, 1.15), (1.25, 1), (end, 1)])
    # 털: 떠는 동안 잘게 일렁 → 웅크릴 때 모였다가 → 뛰는 순간 펑 부풂
    c.set('Body', 'ripple', [(0, 1), (0.2, 2.4), (0.84, 2.4), (1.0, 1.2), (1.2, 2), (end, 1)])
    c.set('Body', 'puff', [(0, 0), (0.2, 0.02), (0.84, 0.03), (0.96, -0.04), (1.07, 0.11), (1.2, 0.05), (1.42, -0.02), (1.52, 0.015), (end, 0)])
    c.set('Forelock', 'puff', [(0, 0), (0.96, -0.04), (1.07, 0.10), (1.25, 0.03), (end, 0)])
    c.events.append((1.03, 'OnWoolPop'))
    return c

def eat():
    c = Clip('Eat', 2.0, True)
    bites = [0.42, 0.74, 1.06, 1.38]        # 입을 다무는 순간들
    def chew(node, prop, up, down, rest0, tail):
        ks = [(0, rest0)]
        for t in bites: ks += [(t - 0.14, up), (t, down)]
        c.set(node, prop, ks + tail)
    # 고개를 번쩍 들고 → 우물우물 네 번 → 꿀꺽하고 내려놓기
    chew('Face', 'rot', 19, 13, 0, [(1.58, 13), (1.72, 5), (1.86, -2)])
    chew('Face', 'y', 50, 34, 0, [(1.58, 30), (1.74, 4), (1.86, -4)])
    chew('Face', 'x', 8, 12, 0, [(1.58, 8), (1.80, 0)])
    chew('Face', 'sy', 1.02, 0.965, 1, [(1.58, 1.02), (1.80, 1)])
    chew('Mouth', 'y', 3, -7, 0, [(1.58, 0), (1.80, 0)])
    chew('Mouth', 'rot', 0, -16, 0, [(1.58, 0), (1.80, 0)])
    chew('Mouth', 'sy', 1.1, 0.75, 1, [(1.58, 1), (1.80, 1)])
    chew('Nose', 'y', 2, -3, 0, [(1.58, 0), (1.80, 0)])
    chew('Forelock', 'y', -3, 5, 0, [(1.58, -2), (1.80, 3)])
    chew('Ear_Near', 'rot', -8, 9, 0, [(1.58, -6), (1.80, 5)])
    chew('Ear_Far', 'rot', 8, -7, 0, [(1.58, 6), (1.80, -4)])
    chew('Body', 'y', 5, 0, 0, [(1.58, 3), (1.78, -3)])
    chew('Root', 'sy', 1.015, 0.985, 1, [(1.58, 1.01), (1.74, 0.975), (1.88, 1.01)])
    chew('Root', 'sx', 0.99, 1.012, 1, [(1.58, 0.99), (1.74, 1.02), (1.88, 0.995)])
    c.set('Eye', 'sy', [(0, 1), (0.24, 1.05), (0.40, 0.38), (1.44, 0.38), (1.60, 1)])
    c.wave('Tail', 'rot', 16, 5, 0.25)
    c.set('Body', 'ripple', [(0, 1), (0.9, 1.5)])
    c.set('Body', 'puff', [(0, 0), (0.42, 0.0), (1.40, 0.02), (1.76, 0.035), (1.9, 0.005)])
    # 풀: 한 입마다 줄어듦
    g = [(0, 0.62), (0.40, 0.62), (0.44, 0.5), (0.72, 0.5), (0.76, 0.36), (1.04, 0.36), (1.08, 0.2), (1.36, 0.2), (1.40, 0.0), (1.90, 0.0), (2.0, 0.0)]
    pop = [(0, 0.0), (0.16, 0.7), (0.24, 0.62)] + g[1:]
    c.set('Grass', 'sx', pop); c.set('Grass', 'sy', pop)
    return c

def held():
    """등 털을 잡혀 들어 올려진 동안: 털은 위로 쭉, 다리는 제각각 버둥버둥, 몸은 좌우로 바동바동"""
    c = Clip('Held', 1.2, True)
    c.wave('Root', 'y', 9, 2, 0.1, 315)     # 315px = 게임에서 0.7칸 높이
    c.wave('Root', 'sx', 0.02, 4, 0.0, 0.96); c.wave('Root', 'sy', 0.025, 4, 0.5, 1.05)
    c.wave('Body', 'rot', 6, 2, 0.0); c.wave('Body', 'x', 9, 2, 0.12)
    c.wave('Body', 'sway', 0.5, 2, 0.6)
    # 앞다리와 뒷다리, 가까운 쪽과 먼 쪽의 박자를 다르게 해서 허우적대는 느낌
    for leg, cycles, ph, base in (('Leg_Front_Near', 4, 0.0, 12), ('Leg_Hind_Near', 4, 0.45, -12), ('Leg_Front_Far', 5, 0.3, 16), ('Leg_Hind_Far', 5, 0.8, -8)):
        c.wave(leg, 'rot', 38, cycles, ph, base)
        c.wave(leg, 'y', 14, cycles, ph + 0.25, -58 + (FAR_HIND_DROP if leg == 'Leg_Hind_Far' else 0))
    c.wave('Face', 'rot', 8, 2, 0.2, 3); c.wave('Face', 'y', 7, 4, 0.3, -6); c.wave('Face', 'x', 6, 2, 0.35)
    c.wave('Ear_Near', 'rot', 20, 4, 0.2, -14); c.wave('Ear_Far', 'rot', 18, 4, 0.7, 12)
    c.wave('Tail', 'rot', 28, 6, 0.0)
    # 눈: 동그랗게 떴다가 질끈
    c.set('Eye', 'sy', [(0, 1.18), (0.42, 1.18), (0.50, 0.3), (0.72, 0.3), (0.80, 1.18)])
    c.set('Eye', 'sx', [(0, 1.08), (0.42, 1.08), (0.50, 1.12), (0.72, 1.12), (0.80, 1.08)])
    c.wave('Mouth', 'sy', 0.2, 4, 0.0, 1.15)
    c.wave('Body', 'pull', 0.1, 4, 0.0, 1.0); c.wave('Forelock', 'pull', 0.08, 4, 0.1, 0.4)
    c.wave('Body', 'ripple', 0.4, 2, 0.2, 1.8)
    return c

CLIPS = [idle(), walk(), run(), jump(), shake(), eat(), held()]

# ------------------------------------------------------------------ .anim 쓰기
HEAD = '%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n'
WOOL_GUID = guid('Assets/Scripts/Sheep/WoolMesh.cs')
def vec(a): return '{x: %s, y: %s, z: %s}' % tuple(num(v) for v in a)
THIRD = vec((1 / 3,) * 3)

def key_yaml(t, value, ins, outs, mode, w):
    return (f'      - serializedVersion: 3\n        time: {num(t)}\n        value: {value}\n        inSlope: {ins}\n        outSlope: {outs}\n'
            f'        tangentMode: {mode}\n        weightedMode: 0\n        inWeight: {w}\n        outWeight: {w}\n')
CURVE_TAIL = '      m_PreInfinity: 2\n      m_PostInfinity: 2\n      m_RotationOrder: 4\n'
CURVE_HEAD = '  - curve:\n      serializedVersion: 2\n      m_Curve:\n'
def block(name, items): return f'  {name}:' + (' []\n' if not items else '\n' + ''.join(items))

def scalar(curve, scale, offset, attribute, path, class_id, script):
    s = CURVE_HEAD
    for t, v, i, o in curve.k: s += key_yaml(t, num(v * scale + offset), num(i * scale), num(o * scale), 136 if i == o else 0, '0.33333334')
    return s + CURVE_TAIL + f'    attribute: {attribute}\n    path: {path}\n    classID: {class_id}\n    script: {script}\n'

def constant(v): return Curve([(0, v), (1, v)], False)

def clip_yaml(c):
    pos, eul, sca, flo, ed, bind = [], [], [], [], [], []
    def add_bind(path, attribute, type_id=4, custom=0, script='{fileID: 0}'):
        bind.append(f'    - serializedVersion: 2\n      path: {zlib.crc32(path.encode())}\n      attribute: {attribute}\n      script: {script}\n'
                    f'      typeID: {type_id}\n      customType: {custom}\n      isPPtrCurve: 0\n      isIntCurve: 0\n')
    for node, props in c.c.items():
        path = path_of(node); rx, ry = rest_of(node)
        groups = [(('x', 'y', None), 1 / PPU, (rx, ry, 0), pos, 'm_LocalPosition', 1, 0, 0.0),
                  ((None, None, 'rot'), 1.0, (0, 0, 0), eul, 'localEulerAnglesRaw', 4, 4, 0.0),
                  (('sx', 'sy', None), 1.0, (0, 0, 0), sca, 'm_LocalScale', 3, 0, 1.0)]
        for names, scale, off, out, attribute, attr_id, custom, default in groups:
            if not any(n in props for n in names if n): continue
            flat = Curve([(0, default), (c.length, default)], False)
            curves = [props.get(n, flat) if n else flat for n in names]
            times = sorted({round(k[0], 6) for q in curves for k in q.k})
            s = CURVE_HEAD
            for t in times:
                vals = [q.both(t) for q in curves]
                s += key_yaml(t, vec([v[0] * scale + o for v, o in zip(vals, off)]), vec([v[1] * scale for v in vals]), vec([v[2] * scale for v in vals]), 0, THIRD)
            out.append(s + CURVE_TAIL + f'    path: {path}\n')
            for axis, q, o in zip('xyz', curves, off): ed.append(scalar(q, scale, o, f'{attribute}.{axis}', path, 4, '{fileID: 0}'))
            add_bind(path, attr_id, custom=custom)
        for prop in ('ripple', 'puff', 'sway', 'pull'):
            if prop in props:
                script = '{fileID: 11500000, guid: %s, type: 3}' % WOOL_GUID
                s = scalar(props[prop], 1, 0, prop, path, 114, script)
                flo.append(s); ed.append(s)
                add_bind(path, zlib.crc32(prop.encode()), 114, 0, script)
    events = ''.join(f'  - time: {num(t)}\n    functionName: {f}\n    data: \n    objectReferenceParameter: {{fileID: 0}}\n    floatParameter: 0\n    intParameter: 0\n    messageOptions: 1\n' for t, f in c.events)
    return (HEAD + f'''--- !u!74 &7400000
AnimationClip:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: {c.name}
  serializedVersion: 7
  m_Legacy: 0
  m_Compressed: 0
  m_UseHighQualityCurve: 1
  m_RotationCurves: []
  m_CompressedRotationCurves: []
''' + block('m_EulerCurves', eul) + block('m_PositionCurves', pos) + block('m_ScaleCurves', sca) + block('m_FloatCurves', flo) + '''  m_PPtrCurves: []
  m_SampleRate: 60
  m_WrapMode: 0
  m_Bounds:
    m_Center: {x: 0, y: 0, z: 0}
    m_Extent: {x: 0, y: 0, z: 0}
  m_ClipBindingConstant:
    genericBindings:
''' + ''.join(bind) + f'''    pptrCurveMapping: []
  m_AnimationClipSettings:
    serializedVersion: 2
    m_AdditiveReferencePoseClip: {{fileID: 0}}
    m_AdditiveReferencePoseTime: 0
    m_StartTime: 0
    m_StopTime: {num(c.length)}
    m_OrientationOffsetY: 0
    m_Level: 0
    m_CycleOffset: 0
    m_HasAdditiveReferencePose: 0
    m_LoopTime: {int(c.loop)}
    m_LoopBlend: 0
    m_LoopBlendOrientation: 0
    m_LoopBlendPositionY: 0
    m_LoopBlendPositionXZ: 0
    m_KeepOriginalOrientation: 0
    m_KeepOriginalPositionY: 1
    m_KeepOriginalPositionXZ: 0
    m_HeightFromFeet: 0
    m_Mirror: 0
''' + block('m_EditorCurves', ed) + '  m_EulerEditorCurves: []\n  m_HasGenericRootTransform: 0\n  m_HasMotionFloatCurves: 0\n'
        + ('  m_Events: []\n' if not events else '  m_Events:\n' + events)).replace('serializedVersion: 7\n  m_Legacy', 'serializedVersion: 6\n  m_Legacy')

# ------------------------------------------------------------------ 컨트롤러
def controller_yaml():
    s = HEAD + '''--- !u!91 &9100000
AnimatorController:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_Name: Sheep
  serializedVersion: 5
  m_AnimatorParameters: []
  m_AnimatorLayers:
  - serializedVersion: 5
    m_Name: Base Layer
    m_StateMachine: {fileID: 1107000000000000001}
    m_Mask: {fileID: 0}
    m_Motions: []
    m_Behaviours: []
    m_BlendingMode: 0
    m_SyncedLayerIndex: -1
    m_DefaultWeight: 0
    m_IKPass: 0
    m_SyncedLayerAffectsTiming: 0
    m_Controller: {fileID: 9100000}
'''
    children = ''
    for i, c in enumerate(CLIPS):
        fid = 1102000000000000001 + i
        s += f'''--- !u!1102 &{fid}
AnimatorState:
  serializedVersion: 6
  m_ObjectHideFlags: 1
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: {c.name}
  m_Speed: 1
  m_CycleOffset: 0
  m_Transitions: []
  m_StateMachineBehaviours: []
  m_Position: {{x: 50, y: 50, z: 0}}
  m_IKOnFeet: 0
  m_WriteDefaultValues: 1
  m_Mirror: 0
  m_SpeedParameterActive: 0
  m_MirrorParameterActive: 0
  m_CycleOffsetParameterActive: 0
  m_TimeParameterActive: 0
  m_Motion: {{fileID: 7400000, guid: {guid(f"Assets/Sheep/Animations/{c.name}.anim")}, type: 2}}
  m_Tag: 
  m_SpeedParameter: 
  m_MirrorParameter: 
  m_CycleOffsetParameter: 
  m_TimeParameter: 
'''
        children += f'  - serializedVersion: 1\n    m_State: {{fileID: {fid}}}\n    m_Position: {{x: 300, y: {i * 60}, z: 0}}\n'
    return s + '''--- !u!1107 &1107000000000000001
AnimatorStateMachine:
  serializedVersion: 6
  m_ObjectHideFlags: 1
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_Name: Base Layer
  m_ChildStates:
''' + children + '''  m_ChildStateMachines: []
  m_AnyStateTransitions: []
  m_EntryTransitions: []
  m_StateMachineTransitions: {}
  m_StateMachineBehaviours: []
  m_AnyStatePosition: {x: 50, y: 20, z: 0}
  m_EntryPosition: {x: 50, y: 120, z: 0}
  m_ExitPosition: {x: 800, y: 120, z: 0}
  m_ParentStateMachinePosition: {x: 800, y: 20, z: 0}
  m_DefaultState: {fileID: 1102000000000000001}
'''

# ------------------------------------------------------------------ 프리팹
OBJ = '  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n'
RENDER = '''  m_Enabled: 1
  m_CastShadows: 0
  m_ReceiveShadows: 0
  m_DynamicOccludee: 1
  m_StaticShadowCaster: 0
  m_MotionVectors: 1
  m_LightProbeUsage: 0
  m_ReflectionProbeUsage: 0
  m_RayTracingMode: 0
  m_RayTraceProcedural: 0
  m_RenderingLayerMask: 1
  m_RendererPriority: 0
  m_Materials:
  - {fileID: 10754, guid: 0000000000000000f000000000000000, type: 0}
  m_StaticBatchInfo:
    firstSubMesh: 0
    subMeshCount: 0
  m_StaticBatchRoot: {fileID: 0}
  m_ProbeAnchor: {fileID: 0}
  m_LightProbeVolumeOverride: {fileID: 0}
  m_ScaleInLightmap: 1
  m_ReceiveGI: 1
  m_PreserveUVs: 0
  m_IgnoreNormalsForChartDetection: 0
  m_ImportantGI: 0
  m_StitchLightmapSeams: 0
  m_SelectedEditorRenderState: 0
  m_MinimumChartSize: 4
  m_AutoUVMaxDistance: 0.5
  m_AutoUVMaxAngle: 89
  m_LightmapParameters: {fileID: 0}
  m_SortingLayerID: 0
  m_SortingLayer: 0
'''
def sprite_ref(n):
    p = 'Assets/Resources/Art/grass.png' if n == 'Grass' else f'Assets/Sheep/Parts/{n}.png'
    return '{fileID: 21300000, guid: %s, type: 3}' % guid(p)

def prefab_yaml():
    names = ['Sheep', 'Root'] + list(parts) + ['Mouth_Point', 'Grass']
    ids = {n: 1000000 * (i + 1) for i, n in enumerate(names)}
    kids = {n: [] for n in names}
    for n in names[1:]: kids[parent[n] or 'Sheep'].append(n)
    order = {n: int(r['order']) for n, r in parts.items()}; order['Grass'] = 15   # 맨 앞
    s = HEAD
    for n in names:
        g = ids[n]; go = f'  m_GameObject: {{fileID: {g}}}\n'
        comps = [(4, g + 4)]; body = ''
        def mono(script, fid, fields):
            return (f'--- !u!114 &{fid}\nMonoBehaviour:\n' + OBJ + go + '  m_Enabled: 1\n  m_EditorHideFlags: 0\n'
                    f'  m_Script: {{fileID: 11500000, guid: {guid(script)}, type: 3}}\n  m_Name: \n  m_EditorClassIdentifier: \n' + fields)
        if n == 'Sheep':
            comps += [(95, g + 95), (210, g + 210), (114, g + 114)]
            body += f'--- !u!95 &{g + 95}\nAnimator:\n  serializedVersion: 6\n' + OBJ + go + f'''  m_Enabled: 1
  m_Avatar: {{fileID: 0}}
  m_Controller: {{fileID: 9100000, guid: {guid("Assets/Sheep/Sheep.controller")}, type: 2}}
  m_CullingMode: 0
  m_UpdateMode: 0
  m_ApplyRootMotion: 0
  m_LinearVelocityBlending: 0
  m_StabilizeFeet: 0
  m_AnimatePhysics: 0
  m_WarningMessage: 
  m_HasTransformHierarchy: 1
  m_AllowConstantClipSamplingOptimization: 1
  m_KeepAnimatorStateOnDisable: 0
'''
            body += f'--- !u!210 &{g + 210}\nSortingGroup:\n' + OBJ + go + '  m_Enabled: 1\n  m_SortingLayerID: 0\n  m_SortingLayer: 0\n  m_SortingOrder: 0\n'
            body += mono('Assets/Scripts/Sheep/SheepRig.cs', g + 114, '  wool:\n' + ''.join(f'  - {{fileID: {ids[w] + 114}}}\n' for w in WOOL)
                         + f'  tail: {{fileID: {ids["Tail"] + 212}}}\n  grass: {{fileID: {ids["Grass"] + 212}}}\n  mouth: {{fileID: {ids["Mouth_Point"] + 4}}}\n  root: {{fileID: {ids["Root"] + 4}}}\n  baseSpeed: 0.8\n  woolFloat: 0.25\n  woolBounce: 1.25\n')
        elif n in WOOL:
            comps += [(33, g + 33), (23, g + 23), (114, g + 114)]
            body += f'--- !u!33 &{g + 33}\nMeshFilter:\n' + OBJ + go + '  m_Mesh: {fileID: 0}\n'
            body += f'--- !u!23 &{g + 23}\nMeshRenderer:\n' + OBJ + go + RENDER + f'  m_SortingOrder: {order[n]}\n  m_AdditionalVertexStreams: {{fileID: 0}}\n'
            f, b = WOOL[n]
            body += mono('Assets/Scripts/Sheep/WoolMesh.cs', g + 114, f'  sprite: {sprite_ref(n)}\n  color: {{r: 1, g: 1, b: 1, a: 1}}\n  floatAmount: {f}\n  floatSpeed: 1\n  bounce: {b}\n  stiffness: 170\n  damping: 8\n  ripple: 1\n  puff: 0\n  sway: 0\n')
        elif n in order:
            comps += [(212, g + 212)]
            body += f'--- !u!212 &{g + 212}\nSpriteRenderer:\n' + OBJ + go + RENDER + f'''  m_SortingOrder: {order[n]}
  m_Sprite: {sprite_ref(n)}
  m_Color: {{r: 1, g: 1, b: 1, a: 1}}
  m_FlipX: 0
  m_FlipY: 0
  m_DrawMode: 0
  m_Size: {{x: 1, y: 1}}
  m_AdaptiveModeThreshold: 0.5
  m_SpriteTileMode: 0
  m_WasSpriteAssigned: 1
  m_MaskInteraction: 0
  m_SpriteSortPoint: 0
'''
        s += f'--- !u!1 &{g}\nGameObject:\n' + OBJ + '  serializedVersion: 6\n  m_Component:\n' + ''.join(f'  - component: {{fileID: {c}}}\n' for _, c in comps)
        s += f'  m_Layer: 0\n  m_Name: {n}\n  m_TagString: Untagged\n  m_Icon: {{fileID: 0}}\n  m_NavMeshLayer: 0\n  m_StaticEditorFlags: 0\n  m_IsActive: 1\n'
        x, y = (0, 0) if n in ('Sheep', 'Root') else rest_of(n)
        scale = '{x: 0, y: 0, z: 1}' if n == 'Grass' else '{x: 1, y: 1, z: 1}'   # 풀은 평소에 안 보임
        dad = 0 if n == 'Sheep' else ids[parent[n] or 'Sheep'] + 4
        k = ' []\n' if not kids[n] else '\n' + ''.join(f'  - {{fileID: {ids[q] + 4}}}\n' for q in kids[n])
        s += (f'--- !u!4 &{g + 4}\nTransform:\n' + OBJ + go + f'  serializedVersion: 2\n  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}\n  m_LocalPosition: {vec((x, y, 0))}\n'
              f'  m_LocalScale: {scale}\n  m_ConstrainProportionsScale: 0\n  m_Children:{k}  m_Father: {{fileID: {dad}}}\n  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}\n')
        s += body
    return s

# ------------------------------------------------------------------ 그림 설정(.meta)
def sprite_meta(path, ppu, px, py):
    """기존 그림의 설정을 본떠 PPU와 피벗만 바꿈"""
    t = open(ROOT + 'Assets/Resources/Art/coin.png.meta', encoding='utf-8').read()
    t = re.sub(r'guid: \w+', 'guid: ' + guid(path), t, count=1)
    t = re.sub(r'spritePixelsToUnits: \S+', f'spritePixelsToUnits: {num(ppu)}', t)
    t = re.sub(r'  alignment: \d+', '  alignment: 9', t)
    t = re.sub(r'spritePivot: .*', f'spritePivot: {{x: {px}, y: {py}}}', t)
    t = re.sub(r'spriteID: \w+', 'spriteID: ' + guid('sprite:' + path), t)
    write(path + '.meta', t)

for n, r in parts.items(): sprite_meta(f'Assets/Sheep/Parts/{n}.png', PPU, r['trim_pivot_unity_x'], r['trim_pivot_unity_y'])
sprite_meta('Assets/Resources/Art/sheep_icon.png', 200, 0.5, 0.5)
for c in CLIPS: write(f'Assets/Sheep/Animations/{c.name}.anim', clip_yaml(c))
write('Assets/Sheep/Sheep.controller', controller_yaml())
write('Assets/Resources/Sheep.prefab', prefab_yaml())
print('OK', [(c.name, c.length) for c in CLIPS])
