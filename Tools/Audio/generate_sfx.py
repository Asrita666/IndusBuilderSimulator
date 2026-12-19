import math
import os
import random
import struct
import wave
AUDIO_DIR = r"C:\IndusBuilderSimulator\Assets\Art\Audio"
SR = 22050
def write_wav(name, samples):
    os.makedirs(AUDIO_DIR, exist_ok=True)
    path = os.path.join(AUDIO_DIR, name)
    with wave.open(path, "w") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        buf = bytearray()
        for s in samples:
            v = max(-1.0, min(1.0, s))
            buf.extend(struct.pack("<h", int(v * 32767.0)))
        wf.writeframes(buf)
def fade_loop(samples, fade_len=1100):
    n = len(samples)
    for i in range(fade_len):
        t = i / float(fade_len)
        samples[i] = samples[i] * t + samples[n - fade_len + i] * (1.0 - t)
    return samples[:n - fade_len]
def gen_jungle_ambient():
    rng = random.Random(101)
    n = SR * 8 + 1100
    b0 = b1 = b2 = 0.0
    out = []
    for i in range(n):
        t = i / float(SR)
        w = rng.uniform(-1.0, 1.0)
        b0 = 0.997 * b0 + w * 0.029
        b1 = 0.985 * b1 + w * 0.032
        b2 = 0.950 * b2 + w * 0.048
        wind = (b0 + b1 + b2) * 0.25 * (0.75 + 0.25 * math.sin(t * 0.9))
        cicada = math.sin(2.0 * math.pi * (4200.0 + 180.0 * math.sin(t * 14.0)) * t) * 0.015 * (0.5 + 0.5 * math.sin(t * 3.1))
        bird = 0.0
        for bt, bf in ((1.2, 2350.0), (1.42, 2680.0), (4.6, 1980.0), (4.85, 2420.0), (6.4, 2900.0)):
            dt = t - bt
            if 0.0 <= dt < 0.16:
                env = math.sin(dt / 0.16 * math.pi)
                freq = bf + math.sin(dt * 42.0) * 180.0 - dt * 600.0
                bird += math.sin(2.0 * math.pi * freq * dt) * env * 0.09
        out.append(wind + cicada + bird)
    write_wav("jungle_ambient.wav", fade_loop(out))
def gen_creek_water():
    rng = random.Random(202)
    n = SR * 6 + 1100
    lp = 0.0
    hp_prev = 0.0
    out = []
    for i in range(n):
        t = i / float(SR)
        w = rng.uniform(-1.0, 1.0)
        lp = lp * 0.82 + w * 0.18
        band = lp - hp_prev * 0.55
        hp_prev = lp
        bub = math.sin(2.0 * math.pi * (520.0 + 210.0 * math.sin(t * 7.3)) * t) * 0.03 * max(0.0, math.sin(t * 11.7))
        mod = 0.72 + 0.28 * math.sin(t * 2.4) * math.cos(t * 5.1)
        out.append((band * 0.55 * mod) + bub)
    write_wav("creek_water.wav", fade_loop(out))
def gen_footstep_grass():
    rng = random.Random(303)
    n = int(SR * 0.22)
    lp = 0.0
    out = []
    for i in range(n):
        t = i / float(n)
        env = math.sin(min(1.0, t * 3.5) * math.pi * 0.5) * ((1.0 - t) ** 1.8)
        lp = lp * 0.55 + rng.uniform(-1.0, 1.0) * 0.45
        thump = math.sin(2.0 * math.pi * (110.0 - 50.0 * t) * (i / float(SR))) * 0.18 * ((1.0 - t) ** 3.5)
        out.append(lp * env * 0.48 + thump)
    write_wav("footstep_grass.wav", out)
def gen_footstep_sand():
    rng = random.Random(404)
    n = int(SR * 0.24)
    lp = 0.0
    prev = 0.0
    out = []
    for i in range(n):
        t = i / float(n)
        env = math.sin(t * math.pi) * ((1.0 - t) ** 1.2)
        w = rng.uniform(-1.0, 1.0)
        lp = lp * 0.35 + w * 0.65
        grit = lp - prev * 0.4
        prev = lp
        out.append(grit * env * 0.42)
    write_wav("footstep_sand.wav", out)
def gen_footstep_water():
    rng = random.Random(505)
    n = int(SR * 0.32)
    lp = 0.0
    out = []
    for i in range(n):
        t = i / float(n)
        env = math.sin(min(1.0, t * 5.0) * math.pi * 0.5) * ((1.0 - t) ** 1.5)
        lp = lp * 0.68 + rng.uniform(-1.0, 1.0) * 0.32
        splash = math.sin(2.0 * math.pi * (280.0 + 180.0 * math.sin(t * 28.0)) * (i / float(SR))) * 0.12
        out.append((lp * 0.58 + splash) * env)
    write_wav("footstep_water.wav", out)
def gen_dig_dirt():
    rng = random.Random(606)
    n = int(SR * 0.34)
    lp = 0.0
    out = []
    for i in range(n):
        t = i / float(n)
        dt = i / float(SR)
        env = math.sin(min(1.0, t * 7.0) * math.pi * 0.5) * ((1.0 - t) ** 1.5)
        lp = lp * 0.60 + rng.uniform(-1.0, 1.0) * 0.40
        thud = math.sin(2.0 * math.pi * (140.0 - 75.0 * t) * dt) * 0.55 * ((1.0 - t) ** 2.6)
        out.append(thud + lp * env * 0.46)
    write_wav("dig_dirt.wav", out)
def gen_chop_wood():
    rng = random.Random(707)
    n = int(SR * 0.28)
    out = []
    for i in range(n):
        t = i / float(n)
        dt = i / float(SR)
        knock = math.sin(2.0 * math.pi * (260.0 - 150.0 * t) * dt) * ((1.0 - t) ** 4.2) * 0.72
        crack = rng.uniform(-1.0, 1.0) * ((1.0 - t) ** 6.0) * 0.48
        body = math.sin(2.0 * math.pi * 115.0 * dt) * ((1.0 - t) ** 3.2) * 0.38
        out.append(knock + crack + body)
    write_wav("chop_wood.wav", out)
def gen_tree_fall():
    rng = random.Random(808)
    n = int(SR * 1.15)
    lp = 0.0
    out = []
    for i in range(n):
        t = i / float(n)
        dt = i / float(SR)
        creak = math.sin(2.0 * math.pi * (95.0 + 35.0 * math.sin(dt * 12.0)) * dt) * max(0.0, 0.55 - t) * 0.35
        hit = 0.0
        if t > 0.58:
            ht = (t - 0.58) / 0.42
            lp = lp * 0.78 + rng.uniform(-1.0, 1.0) * 0.22
            boom = math.sin(2.0 * math.pi * (78.0 - 38.0 * ht) * (dt - 0.66)) * ((1.0 - ht) ** 2.2) * 0.85
            hit = boom + lp * ((1.0 - ht) ** 1.7) * 0.65
        out.append(creak + hit)
    write_wav("tree_fall.wav", out)
def gen_pickup_item():
    n = int(SR * 0.16)
    out = []
    for i in range(n):
        t = i / float(n)
        dt = i / float(SR)
        freq = 440.0 + 420.0 * (t ** 0.7)
        env = math.sin(t * math.pi)
        out.append(math.sin(2.0 * math.pi * freq * dt) * env * 0.32)
    write_wav("pickup_item.wav", out)
def main():
    gen_jungle_ambient()
    gen_creek_water()
    gen_footstep_grass()
    gen_footstep_sand()
    gen_footstep_water()
    gen_dig_dirt()
    gen_chop_wood()
    gen_tree_fall()
    gen_pickup_item()
    print("SFX_GENERATED")
if __name__ == "__main__":
    main()
