#!/usr/bin/env python3
"""
Procedural Musical & Foley Audio Synthesizer for Fantasia Chronicles.
Generates a complete, balanced, loop-seamless WAV library under:
  Assets/Resources/Audio/BGM/      (15 musical themes: 5 Title themes + 10 biome/mood themes)
  Assets/Resources/Audio/Ambient/  (8 continuous environmental & weather loops)
  Assets/Resources/Audio/SFX/      (38 combat, skill, footstep, UI, RPG, garden & vehicle SFX)

All clips use 22050 Hz 16-bit PCM mono, soft fade envelopes (no raw clicks),
tail-wrapped overlap-add seamless loops (for BGM & Ambient), and clean loudness normalization.
"""
import os
import math
import wave
import numpy as np

PROJECT_ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
AUDIO_ROOT = os.path.join(PROJECT_ROOT, "Assets", "Resources", "Audio")
BGM_DIR = os.path.join(AUDIO_ROOT, "BGM")
AMB_DIR = os.path.join(AUDIO_ROOT, "Ambient")
SFX_DIR = os.path.join(AUDIO_ROOT, "SFX")

SR = 22050


# ==============================================================================
# CORE DSP UTILITIES
# ==============================================================================
def midi_to_hz(note):
    return 440.0 * (2.0 ** ((note - 69.0) / 12.0))


def write_wav(path, samples, peak_db=-2.0):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    x = np.asarray(samples, dtype=np.float64)
    if x.size == 0:
        return
    # Remove DC offset
    x = x - np.mean(x)
    peak = np.max(np.abs(x))
    target = 10.0 ** (peak_db / 20.0)
    if peak > 1e-8:
        x = x * (target / peak)
    # Soft tanh saturation guard
    x = np.tanh(x * 1.05) / np.tanh(1.05)
    pcm = np.clip(np.round(x * 32767.0), -32768, 32767).astype("<i2")
    with wave.open(path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm.tobytes())


def apply_edge_fade(x, fade_in_ms=6.0, fade_out_ms=10.0):
    y = np.array(x, dtype=np.float64, copy=True)
    n = y.size
    fi = min(n // 2, max(1, int(SR * fade_in_ms / 1000.0)))
    fo = min(n // 2, max(1, int(SR * fade_out_ms / 1000.0)))
    y[:fi] *= np.linspace(0.0, 1.0, fi)
    y[-fo:] *= np.linspace(1.0, 0.0, fo)
    return y


def fft_filter(x, low_hz=None, high_hz=None):
    """Smooth zero-phase frequency-domain filter using rfft."""
    n = len(x)
    spec = np.fft.rfft(x)
    freqs = np.fft.rfftfreq(n, 1.0 / SR)
    gain = np.ones_like(freqs)
    if low_hz is not None and low_hz > 0:
        gain *= 1.0 / np.sqrt(1.0 + (low_hz / np.maximum(freqs, 1e-3)) ** 4)
    if high_hz is not None and high_hz > 0:
        gain *= 1.0 / np.sqrt(1.0 + (freqs / high_hz) ** 4)
    return np.fft.irfft(spec * gain, n=n)


def add_reverb(x, wet=0.24, decay=0.45):
    """Lush multi-tap prime-delay reverb with lowpass damping."""
    delays_ms = [29, 47, 73, 109, 157, 211]
    out = np.array(x, dtype=np.float64, copy=True)
    tail = np.zeros_like(out)
    for idx, d_ms in enumerate(delays_ms):
        d = int(SR * d_ms / 1000.0)
        if d >= len(x):
            continue
        g = wet * (decay ** (idx * 0.55))
        tail[d:] += x[:-d] * g
    tail = fft_filter(tail, low_hz=120, high_hz=4200)
    return out + tail


def wrap_loop(buf, loop_samples):
    """Wrap overhang tail onto start so reverb/notes ring seamlessly across loop seam."""
    out = np.array(buf[:loop_samples], dtype=np.float64, copy=True)
    extra = len(buf) - loop_samples
    if extra > 0:
        wrap_n = min(extra, loop_samples)
        out[:wrap_n] += buf[loop_samples:loop_samples + wrap_n]
    # Tiny 12ms micro-crossfade guard at seam
    cf = min(loop_samples // 16, int(SR * 0.012))
    if cf > 4:
        w = np.linspace(0.0, 1.0, cf)
        a = out[-cf:].copy()
        b = out[:cf].copy()
        out[:cf] = b * w + a * (1.0 - w) * 0.15
    return out


def mix_into(buf, sig, start_idx, gain=1.0):
    if start_idx >= len(buf) or len(sig) == 0:
        return
    if start_idx < 0:
        sig = sig[-start_idx:]
        start_idx = 0
    end = min(len(buf), start_idx + len(sig))
    n = end - start_idx
    if n > 0:
        buf[start_idx:end] += sig[:n] * gain


# ==============================================================================
# MUSICAL INSTRUMENTS
# ==============================================================================
def inst_pluck(freq, dur, bright=1.0, body=0.4):
    """Warm harp / lute / koto / dan tranh plucked tone."""
    n = max(16, int(SR * dur))
    t = np.arange(n, dtype=np.float64) / SR
    sig = np.zeros(n, dtype=np.float64)
    harmonics = [(1, 1.0, 2.2), (2, 0.52 * bright, 3.8), (3, 0.28 * bright, 5.5),
                 (4, 0.15 * bright, 7.8), (5, 0.08 * bright, 10.5)]
    for h, amp, dec in harmonics:
        if freq * h < SR * 0.45:
            sig += amp * np.sin(2.0 * np.pi * freq * h * t) * np.exp(-t * dec / max(0.25, dur))
    # Subtle string pluck transient
    sig += body * 0.12 * np.sin(2.0 * np.pi * freq * 2.01 * t) * np.exp(-t * 38.0)
    env = np.minimum(1.0, t / 0.008) * np.exp(-t * (1.9 / max(0.3, dur)))
    return apply_edge_fade(sig * env, 4.0, 18.0)


def inst_rhodes(freq, dur, trem_hz=0.0):
    """Warm Rhodes electric piano / music-box bell."""
    n = max(16, int(SR * dur))
    t = np.arange(n, dtype=np.float64) / SR
    tine = 0.26 * np.sin(2.0 * np.pi * freq * 3.0 * t) * np.exp(-t * 14.0)
    sig = (np.sin(2.0 * np.pi * freq * t)
           + 0.34 * np.sin(2.0 * np.pi * freq * 2.0 * t) * np.exp(-t * 3.2)
           + tine)
    env = np.minimum(1.0, t / 0.012) * np.exp(-t * (1.5 / max(0.35, dur)))
    if trem_hz > 0:
        env *= (0.88 + 0.12 * np.sin(2.0 * np.pi * trem_hz * t))
    return apply_edge_fade(sig * env, 5.0, 25.0)


def inst_celesta(freq, dur):
    """Sparkling winter/fairy celesta bell."""
    n = max(16, int(SR * dur))
    t = np.arange(n, dtype=np.float64) / SR
    sig = (np.sin(2.0 * np.pi * freq * t)
           + 0.38 * np.sin(2.0 * np.pi * freq * 2.0 * t) * np.exp(-t * 5.0)
           + 0.20 * np.sin(2.0 * np.pi * freq * 4.01 * t) * np.exp(-t * 11.0))
    env = np.minimum(1.0, t / 0.006) * np.exp(-t * (2.6 / max(0.25, dur)))
    return apply_edge_fade(sig * env, 3.0, 18.0)


def inst_flute(freq, dur, breath=0.06, vib_hz=5.2):
    """Expressive bamboo / fantasy flute with soft vibrato & breath."""
    n = max(16, int(SR * dur))
    t = np.arange(n, dtype=np.float64) / SR
    vib = 1.0 + 0.0055 * np.sin(2.0 * np.pi * vib_hz * t) * np.minimum(1.0, t / 0.22)
    phase = 2.0 * np.pi * np.cumsum(freq * vib) / SR
    sig = np.sin(phase) + 0.26 * np.sin(2.0 * phase) + 0.08 * np.sin(3.0 * phase)
    rng = np.random.default_rng(int(freq * 13) % 10000)
    air = fft_filter(rng.standard_normal(n), low_hz=max(300, freq * 0.8), high_hz=min(5500, freq * 3.5))
    sig = sig + breath * air
    atk = min(0.09, dur * 0.25)
    rel = min(0.14, dur * 0.30)
    env = np.minimum(1.0, t / max(0.01, atk)) * np.minimum(1.0, (dur - t) / max(0.01, rel))
    return apply_edge_fade(sig * np.clip(env, 0.0, 1.0), 8.0, 18.0)


def inst_pad(freq, dur, dark=0.0):
    """Lush detuned string/choir pad."""
    n = max(16, int(SR * dur))
    t = np.arange(n, dtype=np.float64) / SR
    sig = np.zeros(n, dtype=np.float64)
    for det in (-0.004, 0.0, 0.0045):
        f = freq * (1.0 + det)
        sig += np.sin(2.0 * np.pi * f * t)
        sig += (0.38 - 0.18 * dark) * np.sin(2.0 * np.pi * f * 2.0 * t)
        sig += (0.16 - 0.10 * dark) * np.sin(2.0 * np.pi * f * 3.0 * t)
    sig /= 3.0
    atk = min(0.32, dur * 0.35)
    rel = min(0.38, dur * 0.35)
    env = np.minimum(1.0, t / max(0.02, atk)) * np.minimum(1.0, (dur - t) / max(0.02, rel))
    return apply_edge_fade(sig * np.clip(env, 0.0, 1.0), 15.0, 30.0)


def inst_brass(freq, dur):
    """Warm heroic French horn / brass."""
    n = max(16, int(SR * dur))
    t = np.arange(n, dtype=np.float64) / SR
    sig = (np.sin(2.0 * np.pi * freq * t)
           + 0.65 * np.sin(2.0 * np.pi * freq * 2.0 * t)
           + 0.42 * np.sin(2.0 * np.pi * freq * 3.0 * t) * np.minimum(1.0, t / 0.08)
           + 0.22 * np.sin(2.0 * np.pi * freq * 4.0 * t) * np.minimum(1.0, t / 0.12)
           + 0.10 * np.sin(2.0 * np.pi * freq * 5.0 * t) * np.minimum(1.0, t / 0.15))
    atk = min(0.07, dur * 0.22)
    rel = min(0.12, dur * 0.28)
    env = np.minimum(1.0, t / max(0.01, atk)) * np.minimum(1.0, (dur - t) / max(0.01, rel))
    return apply_edge_fade(sig * np.clip(env, 0.0, 1.0), 6.0, 15.0)


def inst_bass(freq, dur, synth=False):
    """Warm plucked/bowed bass or deep synth bass."""
    n = max(16, int(SR * dur))
    t = np.arange(n, dtype=np.float64) / SR
    if synth:
        sig = (np.sin(2.0 * np.pi * freq * t)
               + 0.45 * np.sin(2.0 * np.pi * freq * 2.0 * t) * np.exp(-t * 4.0)
               + 0.22 * np.sin(2.0 * np.pi * freq * 3.0 * t) * np.exp(-t * 7.5))
    else:
        sig = (np.sin(2.0 * np.pi * freq * t)
               + 0.35 * np.sin(2.0 * np.pi * freq * 2.0 * t) * np.exp(-t * 2.2)
               + 0.10 * np.sin(2.0 * np.pi * freq * 3.0 * t) * np.exp(-t * 5.0))
    env = np.minimum(1.0, t / 0.014) * np.exp(-t * (1.2 / max(0.25, dur)))
    return apply_edge_fade(sig * env, 5.0, 16.0)


def inst_marimba(freq, dur):
    """Warm wooden tropical marimba."""
    n = max(16, int(SR * dur))
    t = np.arange(n, dtype=np.float64) / SR
    sig = (np.sin(2.0 * np.pi * freq * t)
           + 0.22 * np.sin(2.0 * np.pi * freq * 4.0 * t) * np.exp(-t * 22.0))
    env = np.minimum(1.0, t / 0.005) * np.exp(-t * (4.2 / max(0.2, dur)))
    return apply_edge_fade(sig * env, 3.0, 12.0)


def inst_harpsichord(freq, dur):
    """Playful spooky harpsichord for Halloween waltz."""
    n = max(16, int(SR * dur))
    t = np.arange(n, dtype=np.float64) / SR
    sig = np.zeros(n, dtype=np.float64)
    for h in range(1, 8):
        if freq * h < SR * 0.45:
            sig += (1.0 / (h ** 0.85)) * np.sin(2.0 * np.pi * freq * h * t) * np.exp(-t * (1.4 + h * 0.9))
    env = np.minimum(1.0, t / 0.004) * np.exp(-t * (2.8 / max(0.2, dur)))
    return apply_edge_fade(sig * env, 3.0, 14.0)


def drum_kick(deep=False):
    dur = 0.26 if deep else 0.18
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    f0 = 110.0 if deep else 135.0
    f1 = 42.0 if deep else 50.0
    freqs = f1 + (f0 - f1) * np.exp(-t * 28.0)
    phase = 2.0 * np.pi * np.cumsum(freqs) / SR
    sig = np.sin(phase) * np.exp(-t * (8.5 if deep else 13.0))
    return apply_edge_fade(sig, 2.0, 12.0)


def drum_snare(seed=1, soft=False):
    dur = 0.16
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    rng = np.random.default_rng(seed)
    noise = fft_filter(rng.standard_normal(n), low_hz=900, high_hz=6200)
    body = np.sin(2.0 * np.pi * 195.0 * t) * np.exp(-t * 24.0)
    sig = (noise * np.exp(-t * (26.0 if soft else 18.0)) * (0.45 if soft else 0.72) + body * 0.4)
    return apply_edge_fade(sig, 2.0, 10.0)


def drum_hat(seed=2):
    dur = 0.065
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    rng = np.random.default_rng(seed)
    noise = fft_filter(rng.standard_normal(n), low_hz=4500, high_hz=9800)
    return apply_edge_fade(noise * np.exp(-t * 58.0) * 0.45, 2.0, 6.0)


def drum_taiko():
    dur = 0.45
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    freqs = 62.0 + 78.0 * np.exp(-t * 20.0)
    phase = 2.0 * np.pi * np.cumsum(freqs) / SR
    rng = np.random.default_rng(77)
    slap = fft_filter(rng.standard_normal(n), low_hz=250, high_hz=1800) * np.exp(-t * 45.0) * 0.3
    sig = np.sin(phase) * np.exp(-t * 6.5) + slap
    return apply_edge_fade(sig, 2.0, 20.0)


# ==============================================================================
# SEQUENCER HELPER FOR BGM
# ==============================================================================
def render_bgm(bpm, bars, beats_per_bar, render_fn, reverb_wet=0.25, peak_db=-10.5):
    beat_sec = 60.0 / bpm
    total_beats = bars * beats_per_bar
    loop_sec = total_beats * beat_sec
    loop_samples = int(round(loop_sec * SR))
    buf = np.zeros(loop_samples + int(SR * 2.5), dtype=np.float64)
    render_fn(buf, beat_sec, total_beats)
    if reverb_wet > 0:
        buf = add_reverb(buf, wet=reverb_wet, decay=0.48)
    out = wrap_loop(buf, loop_samples)
    return out, peak_db


def place_note(buf, beat_sec, beat_pos, sig, gain=1.0):
    mix_into(buf, sig, int(round(beat_pos * beat_sec * SR)), gain)


# ==============================================================================
# 15 BGM TRACKS
# ==============================================================================
def build_all_bgm():
    # 1. Title Default — Ethereal Twilight JRPG (D minor / F major, 88 BPM, 8 bars = ~21.8s)
    def bgm_title_default(buf, bs, tb):
        chords = [
            (50, [57, 62, 65, 69]), (46, [53, 58, 62, 65]),
            (48, [55, 60, 64, 67]), (45, [52, 57, 60, 64]),
            (50, [57, 62, 65, 69]), (46, [53, 58, 62, 65]),
            (43, [50, 55, 58, 62]), (45, [52, 57, 61, 64]),
        ]
        melody = [
            (0.0, 74, 1.5), (1.5, 77, 1.0), (2.5, 76, 1.5),
            (4.0, 74, 2.0), (6.0, 72, 1.0), (7.0, 74, 1.0),
            (8.0, 76, 2.0), (10.0, 79, 1.5), (11.5, 77, 0.5),
            (12.0, 76, 3.0), (15.0, 72, 1.0),
            (16.0, 74, 1.5), (17.5, 81, 1.5), (19.0, 79, 1.0),
            (20.0, 77, 2.0), (22.0, 74, 2.0),
            (24.0, 70, 1.5), (25.5, 74, 1.5), (27.0, 72, 1.0),
            (28.0, 73, 3.0), (31.0, 72, 1.0),
        ]
        for bar, (root, notes) in enumerate(chords):
            b0 = bar * 4.0
            place_note(buf, bs, b0, inst_pad(midi_to_hz(root), 4.2 * bs, dark=0.2), 0.34)
            place_note(buf, bs, b0, inst_pad(midi_to_hz(notes[1]), 4.2 * bs, dark=0.3), 0.18)
            for s in range(8):
                n = notes[s % len(notes)] + (12 if s >= 4 else 0)
                place_note(buf, bs, b0 + s * 0.5, inst_pluck(midi_to_hz(n), 1.3 * bs, bright=0.9), 0.20)
        for bp, m, d in melody:
            place_note(buf, bs, bp, inst_flute(midi_to_hz(m), d * bs, breath=0.05), 0.28)
            place_note(buf, bs, bp, inst_celesta(midi_to_hz(m), d * bs * 0.9), 0.10)

    # 2. Title Tết — Festive Vietnamese Pentatonic (D major pentatonic, 108 BPM, 8 bars)
    def bgm_title_tet(buf, bs, tb):
        chords = [
            (50, [62, 66, 69]), (57, [64, 69, 73]), (55, [62, 67, 71]), (50, [62, 66, 69]),
            (59, [62, 66, 71]), (55, [62, 67, 71]), (57, [64, 69, 73]), (50, [62, 66, 69]),
        ]
        mel = [
            (0.0, 74, 0.5), (0.5, 76, 0.5), (1.0, 78, 1.0), (2.0, 81, 1.0), (3.0, 78, 1.0),
            (4.0, 76, 1.0), (5.0, 74, 0.5), (5.5, 76, 0.5), (6.0, 78, 2.0),
            (8.0, 79, 0.5), (8.5, 81, 0.5), (9.0, 83, 1.0), (10.0, 81, 1.0), (11.0, 78, 1.0),
            (12.0, 74, 2.0), (14.0, 76, 1.0), (15.0, 78, 1.0),
            (16.0, 83, 1.0), (17.0, 81, 0.5), (17.5, 78, 0.5), (18.0, 76, 1.0), (19.0, 74, 1.0),
            (20.0, 79, 1.0), (21.0, 78, 1.0), (22.0, 76, 1.0), (23.0, 74, 1.0),
            (24.0, 76, 1.0), (25.0, 78, 0.5), (25.5, 81, 0.5), (26.0, 83, 1.0), (27.0, 81, 1.0),
            (28.0, 74, 3.0),
        ]
        tk = drum_taiko()
        sn = drum_snare(12, soft=True)
        for bar, (root, notes) in enumerate(chords):
            b0 = bar * 4.0
            place_note(buf, bs, b0, inst_bass(midi_to_hz(root), 2.0 * bs), 0.34)
            place_note(buf, bs, b0 + 2.0, inst_bass(midi_to_hz(root + 7), 1.8 * bs), 0.24)
            place_note(buf, bs, b0, tk, 0.32)
            place_note(buf, bs, b0 + 2.0, tk, 0.24)
            place_note(buf, bs, b0 + 1.0, sn, 0.16)
            place_note(buf, bs, b0 + 3.0, sn, 0.18)
            for s in range(8):
                n = notes[s % 3] + (12 if s % 4 == 3 else 0)
                place_note(buf, bs, b0 + s * 0.5, inst_pluck(midi_to_hz(n), 0.9 * bs, bright=1.35), 0.20)
        for bp, m, d in mel:
            place_note(buf, bs, bp, inst_flute(midi_to_hz(m), d * bs, breath=0.07), 0.30)

    # 3. Title Christmas — Warm Winter Music-Box & Bells (G major, 96 BPM, 8 bars)
    def bgm_title_christmas(buf, bs, tb):
        chords = [
            (55, [62, 67, 71]), (52, [59, 64, 67]), (48, [60, 64, 67]), (50, [62, 66, 69]),
            (55, [62, 67, 71]), (48, [60, 64, 67]), (50, [62, 66, 69]), (55, [62, 67, 71]),
        ]
        mel = [
            (0.0, 74, 1.0), (1.0, 79, 1.0), (2.0, 78, 0.5), (2.5, 79, 0.5), (3.0, 81, 1.0),
            (4.0, 79, 1.5), (5.5, 76, 0.5), (6.0, 74, 2.0),
            (8.0, 72, 1.0), (9.0, 76, 1.0), (10.0, 79, 1.0), (11.0, 76, 1.0),
            (12.0, 74, 2.5), (14.5, 71, 0.5), (15.0, 72, 1.0),
            (16.0, 74, 1.0), (17.0, 79, 1.0), (18.0, 83, 1.0), (19.0, 81, 1.0),
            (20.0, 79, 1.0), (21.0, 76, 1.0), (22.0, 72, 1.0), (23.0, 76, 1.0),
            (24.0, 74, 1.0), (25.0, 78, 1.0), (26.0, 81, 1.0), (27.0, 78, 1.0),
            (28.0, 79, 3.5),
        ]
        ht = drum_hat(33)
        for bar, (root, notes) in enumerate(chords):
            b0 = bar * 4.0
            place_note(buf, bs, b0, inst_pad(midi_to_hz(root), 4.1 * bs), 0.32)
            for s in range(4):
                place_note(buf, bs, b0 + s, inst_celesta(midi_to_hz(notes[s % 3]), 1.1 * bs), 0.18)
                place_note(buf, bs, b0 + s + 0.5, ht, 0.14)  # sleigh bell shimmer
        for bp, m, d in mel:
            place_note(buf, bs, bp, inst_celesta(midi_to_hz(m), d * bs * 1.15), 0.30)
            place_note(buf, bs, bp, inst_rhodes(midi_to_hz(m - 12), d * bs), 0.16)

    # 4. Title Halloween — Spooky Playful Harpsichord Waltz (A harmonic minor, 3/4, 126 BPM, 8 bars)
    def bgm_title_halloween(buf, bs, tb):
        chords = [
            (45, [57, 60, 64]), (45, [57, 60, 64]), (50, [57, 62, 65]), (52, [56, 59, 64]),
            (45, [57, 60, 64]), (53, [57, 60, 65]), (52, [56, 59, 64]), (45, [57, 60, 64]),
        ]
        mel = [
            (0.0, 69, 1.0), (1.0, 72, 1.0), (2.0, 76, 1.0),
            (3.0, 77, 1.5), (4.5, 76, 0.5), (5.0, 72, 1.0),
            (6.0, 74, 1.0), (7.0, 77, 1.0), (8.0, 74, 1.0),
            (9.0, 71, 1.5), (10.5, 68, 0.5), (11.0, 71, 1.0),
            (12.0, 69, 1.0), (13.0, 76, 1.0), (14.0, 81, 1.0),
            (15.0, 80, 1.0), (16.0, 77, 1.0), (17.0, 76, 1.0),
            (18.0, 74, 1.0), (19.0, 71, 1.0), (20.0, 68, 1.0),
            (21.0, 69, 2.5),
        ]
        for bar, (root, notes) in enumerate(chords):
            b0 = bar * 3.0
            place_note(buf, bs, b0, inst_bass(midi_to_hz(root), 1.4 * bs), 0.36)
            for off in (1.0, 2.0):
                for n in notes:
                    place_note(buf, bs, b0 + off, inst_harpsichord(midi_to_hz(n), 0.8 * bs), 0.11)
        for bp, m, d in mel:
            place_note(buf, bs, bp, inst_harpsichord(midi_to_hz(m), d * bs * 1.1), 0.24)
            place_note(buf, bs, bp, inst_flute(midi_to_hz(m), d * bs, breath=0.04, vib_hz=6.8), 0.16)

    # 5. Title New Year — Celebratory Sparkling Anthem (C major, 118 BPM, 8 bars)
    def bgm_title_newyear(buf, bs, tb):
        chords = [
            (48, [60, 64, 67]), (55, [59, 62, 67]), (57, [60, 64, 69]), (53, [60, 65, 69]),
            (48, [60, 64, 67]), (53, [60, 65, 69]), (55, [59, 62, 67]), (48, [60, 64, 67]),
        ]
        mel = [
            (0.0, 72, 0.5), (0.5, 76, 0.5), (1.0, 79, 1.0), (2.0, 84, 1.5), (3.5, 83, 0.5),
            (4.0, 79, 2.0), (6.0, 76, 1.0), (7.0, 79, 1.0),
            (8.0, 81, 1.5), (9.5, 79, 0.5), (10.0, 76, 1.0), (11.0, 72, 1.0),
            (12.0, 74, 2.0), (14.0, 76, 1.0), (15.0, 79, 1.0),
            (16.0, 84, 1.0), (17.0, 83, 1.0), (18.0, 79, 1.0), (19.0, 76, 1.0),
            (20.0, 77, 1.0), (21.0, 81, 1.0), (22.0, 84, 2.0),
            (24.0, 83, 1.0), (25.0, 79, 1.0), (26.0, 74, 1.0), (27.0, 79, 1.0),
            (28.0, 84, 3.5),
        ]
        kk = drum_kick()
        sn = drum_snare(55, soft=True)
        ht = drum_hat(56)
        for bar, (root, notes) in enumerate(chords):
            b0 = bar * 4.0
            place_note(buf, bs, b0, inst_bass(midi_to_hz(root), 3.6 * bs, synth=True), 0.32)
            for s in range(4):
                place_note(buf, bs, b0 + s, kk if s % 2 == 0 else sn, 0.24)
                place_note(buf, bs, b0 + s + 0.5, ht, 0.14)
            for s in range(8):
                n = notes[s % 3] + (12 if s >= 4 else 0)
                place_note(buf, bs, b0 + s * 0.5, inst_celesta(midi_to_hz(n), 0.7 * bs), 0.16)
        for bp, m, d in mel:
            place_note(buf, bs, bp, inst_brass(midi_to_hz(m), d * bs), 0.22)
            place_note(buf, bs, bp, inst_celesta(midi_to_hz(m + 12), d * bs * 0.7), 0.10)

    # 6. Real Home — Cozy Warm Lo-Fi Rhodes (Fmaj7 - Dm7 - Gm7 - C9, 82 BPM, 8 bars)
    def bgm_real_home(buf, bs, tb):
        chords = [
            (53, [60, 64, 65, 69]), (50, [57, 60, 62, 65]),
            (55, [58, 62, 65, 67]), (48, [58, 62, 64, 67]),
            (53, [60, 64, 65, 69]), (45, [57, 60, 64, 67]),
            (55, [58, 62, 65, 69]), (48, [58, 60, 64, 67]),
        ]
        mel = [
            (0.5, 72, 1.5), (2.0, 74, 1.0), (3.0, 76, 1.0),
            (4.5, 74, 2.0), (6.5, 72, 1.5),
            (8.5, 70, 1.5), (10.0, 72, 1.0), (11.0, 74, 1.0),
            (12.0, 72, 3.0),
            (16.5, 77, 1.5), (18.0, 76, 1.0), (19.0, 72, 1.0),
            (20.5, 76, 2.0), (22.5, 72, 1.5),
            (24.5, 74, 1.5), (26.0, 72, 1.0), (27.0, 70, 1.0),
            (28.0, 69, 3.0),
        ]
        for bar, (root, notes) in enumerate(chords):
            b0 = bar * 4.0
            place_note(buf, bs, b0, inst_bass(midi_to_hz(root - 12), 3.8 * bs), 0.30)
            for idx, n in enumerate(notes):
                place_note(buf, bs, b0 + idx * 0.08, inst_rhodes(midi_to_hz(n), 3.6 * bs, trem_hz=3.5), 0.14)
        for bp, m, d in mel:
            place_note(buf, bs, bp, inst_rhodes(midi_to_hz(m), d * bs * 1.15), 0.22)

    # 7. Real City — Bright Slice-of-Life Urban Groove (C major, 106 BPM, 8 bars)
    def bgm_real_city(buf, bs, tb):
        chords = [
            (48, [60, 64, 67, 71]), (53, [60, 65, 69, 72]),
            (50, [62, 65, 69, 72]), (55, [59, 62, 67, 71]),
            (57, [60, 64, 69, 72]), (53, [60, 65, 69, 72]),
            (50, [62, 65, 69, 72]), (55, [59, 62, 65, 67]),
        ]
        mel = [
            (0.0, 76, 1.0), (1.0, 79, 0.5), (1.5, 81, 0.5), (2.0, 79, 1.5), (3.5, 76, 0.5),
            (4.0, 77, 1.5), (5.5, 76, 0.5), (6.0, 72, 2.0),
            (8.0, 74, 1.0), (9.0, 77, 1.0), (10.0, 76, 1.0), (11.0, 74, 1.0),
            (12.0, 79, 2.5), (14.5, 76, 0.5), (15.0, 79, 1.0),
            (16.0, 81, 1.0), (17.0, 79, 0.5), (17.5, 76, 0.5), (18.0, 72, 2.0),
            (20.0, 77, 1.0), (21.0, 76, 1.0), (22.0, 74, 1.0), (23.0, 72, 1.0),
            (24.0, 74, 1.5), (25.5, 76, 0.5), (26.0, 77, 1.0), (27.0, 79, 1.0),
            (28.0, 76, 3.0),
        ]
        kk = drum_kick()
        sn = drum_snare(71, soft=True)
        ht = drum_hat(72)
        for bar, (root, notes) in enumerate(chords):
            b0 = bar * 4.0
            place_note(buf, bs, b0, inst_bass(midi_to_hz(root), 1.8 * bs), 0.30)
            place_note(buf, bs, b0 + 2.0, inst_bass(midi_to_hz(root), 1.8 * bs), 0.24)
            place_note(buf, bs, b0, kk, 0.22)
            place_note(buf, bs, b0 + 1.0, sn, 0.14)
            place_note(buf, bs, b0 + 2.5, kk, 0.18)
            place_note(buf, bs, b0 + 3.0, sn, 0.15)
            for s in range(8):
                place_note(buf, bs, b0 + s * 0.5, ht, 0.09)
            for n in notes:
                place_note(buf, bs, b0, inst_rhodes(midi_to_hz(n), 2.5 * bs), 0.11)
        for bp, m, d in mel:
            place_note(buf, bs, bp, inst_rhodes(midi_to_hz(m), d * bs), 0.22)

    # 8. Nightclub — Deep 120 BPM Neon House/Synthwave (8 bars)
    def bgm_real_nightclub(buf, bs, tb):
        roots = [45, 45, 41, 41, 48, 48, 43, 43]
        arp_chords = [
            [57, 60, 64, 69], [57, 60, 64, 69], [53, 57, 60, 65], [53, 57, 60, 65],
            [60, 64, 67, 72], [60, 64, 67, 72], [55, 59, 62, 67], [55, 59, 62, 67],
        ]
        kk = drum_kick(deep=True)
        sn = drum_snare(81)
        ht = drum_hat(82)
        for bar, (r, ch) in enumerate(zip(roots, arp_chords)):
            b0 = bar * 4.0
            for b in range(4):
                place_note(buf, bs, b0 + b, kk, 0.42)
                place_note(buf, bs, b0 + b + 0.5, ht, 0.22)
                place_note(buf, bs, b0 + b + 0.5, inst_bass(midi_to_hz(r), 0.48 * bs, synth=True), 0.34)
                if b in (1, 3):
                    place_note(buf, bs, b0 + b, sn, 0.24)
            for s in range(16):
                n = ch[s % 4] + (12 if (s // 4) % 2 == 1 else 0)
                place_note(buf, bs, b0 + s * 0.25, inst_celesta(midi_to_hz(n), 0.32 * bs), 0.15)
            place_note(buf, bs, b0, inst_pad(midi_to_hz(r + 12), 4.0 * bs), 0.20)

    # 9. Fantasia Peaceful — Pastoral Flute, Lute & Strings (G major, 94 BPM, 8 bars)
    def bgm_fantasia_peaceful(buf, bs, tb):
        chords = [
            (55, [59, 62, 67]), (50, [57, 62, 66]), (52, [59, 64, 67]), (47, [59, 62, 66]),
            (48, [60, 64, 67]), (55, [59, 62, 67]), (48, [60, 64, 67]), (50, [57, 62, 66]),
        ]
        mel = [
            (0.0, 74, 1.5), (1.5, 76, 0.5), (2.0, 79, 1.5), (3.5, 78, 0.5),
            (4.0, 74, 2.0), (6.0, 71, 2.0),
            (8.0, 72, 1.5), (9.5, 74, 0.5), (10.0, 76, 1.5), (11.5, 74, 0.5),
            (12.0, 71, 3.0), (15.0, 74, 1.0),
            (16.0, 76, 1.5), (17.5, 79, 0.5), (18.0, 81, 1.5), (19.5, 79, 0.5),
            (20.0, 74, 2.0), (22.0, 79, 2.0),
            (24.0, 76, 1.0), (25.0, 74, 1.0), (26.0, 72, 1.0), (27.0, 71, 1.0),
            (28.0, 74, 3.5),
        ]
        for bar, (root, notes) in enumerate(chords):
            b0 = bar * 4.0
            place_note(buf, bs, b0, inst_pad(midi_to_hz(root), 4.1 * bs), 0.28)
            for s in range(8):
                n = notes[s % 3] + (12 if s in (3, 7) else 0)
                place_note(buf, bs, b0 + s * 0.5, inst_pluck(midi_to_hz(n), 1.1 * bs, bright=0.85), 0.19)
        for bp, m, d in mel:
            place_note(buf, bs, bp, inst_flute(midi_to_hz(m), d * bs, breath=0.06), 0.29)

    # 10. Fantasia City / Castle — Noble Medieval Royal March (Bb major, 102 BPM, 8 bars)
    def bgm_fantasia_city(buf, bs, tb):
        chords = [
            (46, [58, 62, 65]), (53, [57, 60, 65]), (55, [58, 62, 67]), (51, [58, 63, 67]),
            (46, [58, 62, 65]), (51, [58, 63, 67]), (48, [60, 63, 67]), (53, [57, 60, 65]),
        ]
        mel = [
            (0.0, 70, 1.0), (1.0, 74, 0.5), (1.5, 77, 0.5), (2.0, 82, 1.5), (3.5, 81, 0.5),
            (4.0, 77, 2.0), (6.0, 74, 1.0), (7.0, 77, 1.0),
            (8.0, 79, 1.5), (9.5, 77, 0.5), (10.0, 74, 1.0), (11.0, 70, 1.0),
            (12.0, 75, 2.5), (14.5, 74, 0.5), (15.0, 72, 1.0),
            (16.0, 74, 1.0), (17.0, 77, 1.0), (18.0, 82, 1.5), (19.5, 79, 0.5),
            (20.0, 75, 1.5), (21.5, 74, 0.5), (22.0, 70, 2.0),
            (24.0, 72, 1.0), (25.0, 75, 1.0), (26.0, 79, 1.0), (27.0, 77, 1.0),
            (28.0, 77, 3.0),
        ]
        sn = drum_snare(101, soft=True)
        for bar, (root, notes) in enumerate(chords):
            b0 = bar * 4.0
            place_note(buf, bs, b0, inst_bass(midi_to_hz(root), 3.8 * bs), 0.34)
            place_note(buf, bs, b0, inst_pad(midi_to_hz(root + 12), 4.0 * bs), 0.24)
            place_note(buf, bs, b0 + 1.0, sn, 0.14)
            place_note(buf, bs, b0 + 3.0, sn, 0.16)
            for s in range(4):
                place_note(buf, bs, b0 + s, inst_pluck(midi_to_hz(notes[s % 3] + 12), 1.0 * bs), 0.15)
        for bp, m, d in mel:
            place_note(buf, bs, bp, inst_brass(midi_to_hz(m), d * bs), 0.23)

    # 11. Fantasia Eastern — Japan / China / VanXuan Koto & Shakuhachi (E Hirajoshi/Pentatonic, 86 BPM, 8 bars)
    def bgm_fantasia_eastern(buf, bs, tb):
        # E minor pentatonic + Japanese flavor
        chords = [
            (52, [59, 64, 67]), (48, [55, 60, 64]), (50, [57, 62, 66]), (52, [59, 64, 67]),
            (55, [59, 62, 67]), (50, [57, 62, 66]), (48, [55, 60, 64]), (47, [54, 59, 64]),
        ]
        mel = [
            (0.0, 76, 1.5), (1.5, 79, 0.5), (2.0, 83, 1.5), (3.5, 81, 0.5),
            (4.0, 79, 2.0), (6.0, 76, 1.5), (7.5, 74, 0.5),
            (8.0, 71, 2.0), (10.0, 74, 1.0), (11.0, 76, 1.0),
            (12.0, 76, 3.0),
            (16.0, 79, 1.5), (17.5, 83, 0.5), (18.0, 86, 1.5), (19.5, 83, 0.5),
            (20.0, 81, 2.0), (22.0, 79, 2.0),
            (24.0, 76, 1.5), (25.5, 74, 0.5), (26.0, 71, 2.0),
            (28.0, 76, 3.5),
        ]
        for bar, (root, notes) in enumerate(chords):
            b0 = bar * 4.0
            place_note(buf, bs, b0, inst_pad(midi_to_hz(root), 4.2 * bs, dark=0.2), 0.25)
            for s in range(8):
                n = notes[s % 3] + (12 if s % 4 == 2 else 0)
                place_note(buf, bs, b0 + s * 0.5, inst_pluck(midi_to_hz(n), 1.35 * bs, bright=1.45, body=0.6), 0.21)
        for bp, m, d in mel:
            place_note(buf, bs, bp, inst_flute(midi_to_hz(m), d * bs, breath=0.11, vib_hz=4.8), 0.28)

    # 12. Fantasia Beach / Amazon — Breezy Tropical Marimba & Acoustic Guitar (C major, 108 BPM, 8 bars)
    def bgm_fantasia_beach(buf, bs, tb):
        chords = [
            (48, [60, 64, 67]), (53, [60, 65, 69]), (55, [59, 62, 67]), (48, [60, 64, 67]),
            (57, [60, 64, 69]), (53, [60, 65, 69]), (55, [59, 62, 67]), (48, [60, 64, 67]),
        ]
        mel = [
            (0.0, 76, 0.75), (0.75, 79, 0.75), (1.5, 84, 1.0), (2.5, 81, 0.5), (3.0, 79, 1.0),
            (4.0, 77, 1.0), (5.0, 76, 0.5), (5.5, 74, 0.5), (6.0, 72, 2.0),
            (8.0, 74, 0.75), (8.75, 76, 0.75), (9.5, 79, 1.0), (10.5, 76, 1.5),
            (12.0, 72, 2.5), (14.5, 76, 0.5), (15.0, 79, 1.0),
            (16.0, 81, 1.0), (17.0, 79, 0.5), (17.5, 76, 0.5), (18.0, 72, 1.0), (19.0, 76, 1.0),
            (20.0, 77, 1.0), (21.0, 81, 1.0), (22.0, 79, 2.0),
            (24.0, 74, 1.0), (25.0, 76, 0.5), (25.5, 79, 0.5), (26.0, 74, 1.0), (27.0, 76, 1.0),
            (28.0, 72, 3.0),
        ]
        ht = drum_hat(121)
        for bar, (root, notes) in enumerate(chords):
            b0 = bar * 4.0
            place_note(buf, bs, b0, inst_bass(midi_to_hz(root), 1.5 * bs), 0.30)
            place_note(buf, bs, b0 + 1.5, inst_bass(midi_to_hz(root + 7), 1.0 * bs), 0.24)
            place_note(buf, bs, b0 + 2.5, inst_bass(midi_to_hz(root), 1.2 * bs), 0.26)
            for off in (0.5, 1.5, 2.5, 3.5):
                place_note(buf, bs, b0 + off, ht, 0.11)
                for n in notes:
                    place_note(buf, bs, b0 + off, inst_pluck(midi_to_hz(n), 0.65 * bs, bright=0.9), 0.10)
        for bp, m, d in mel:
            place_note(buf, bs, bp, inst_marimba(midi_to_hz(m), d * bs * 1.1), 0.30)

    # 13. Frost & Desert — Crystalline Mystical Ambient-Fantasy (D Phrygian/Dorian shimmer, 84 BPM, 8 bars)
    def bgm_fantasia_frost_desert(buf, bs, tb):
        chords = [
            (50, [62, 65, 69]), (51, [63, 67, 70]), (48, [60, 63, 67]), (50, [62, 65, 69]),
            (55, [62, 67, 70]), (51, [63, 67, 70]), (48, [60, 63, 67]), (45, [57, 61, 64]),
        ]
        mel = [
            (0.0, 74, 2.0), (2.0, 75, 1.0), (3.0, 79, 1.0),
            (4.0, 77, 2.0), (6.0, 75, 2.0),
            (8.0, 72, 1.5), (9.5, 74, 0.5), (10.0, 75, 2.0),
            (12.0, 74, 3.5),
            (16.0, 79, 1.5), (17.5, 81, 0.5), (18.0, 82, 2.0),
            (20.0, 79, 1.5), (21.5, 77, 0.5), (22.0, 75, 2.0),
            (24.0, 74, 1.5), (25.5, 72, 0.5), (26.0, 70, 2.0),
            (28.0, 73, 3.5),
        ]
        for bar, (root, notes) in enumerate(chords):
            b0 = bar * 4.0
            place_note(buf, bs, b0, inst_pad(midi_to_hz(root), 4.3 * bs, dark=0.25), 0.32)
            for s in range(4):
                place_note(buf, bs, b0 + s, inst_celesta(midi_to_hz(notes[s % 3] + 12), 1.4 * bs), 0.16)
        for bp, m, d in mel:
            place_note(buf, bs, bp, inst_flute(midi_to_hz(m), d * bs, breath=0.09), 0.25)

    # 14. Fantasia Dungeon — Tense Underground Cello & Deep Pulse (C minor, 92 BPM, 8 bars)
    def bgm_fantasia_dungeon(buf, bs, tb):
        roots = [36, 36, 39, 38, 36, 36, 44, 43]
        ostinato = [48, 55, 51, 55, 48, 55, 50, 55]
        tk = drum_taiko()
        for bar, r in enumerate(roots):
            b0 = bar * 4.0
            place_note(buf, bs, b0, inst_pad(midi_to_hz(r + 12), 4.2 * bs, dark=0.8), 0.32)
            place_note(buf, bs, b0, inst_pad(midi_to_hz(r + 19), 4.2 * bs, dark=0.85), 0.18)
            place_note(buf, bs, b0, tk, 0.28)
            if bar % 2 == 1:
                place_note(buf, bs, b0 + 2.5, tk, 0.20)
            for s in range(8):
                n = ostinato[s] + (r - 36)
                place_note(buf, bs, b0 + s * 0.5, inst_bass(midi_to_hz(n), 0.7 * bs), 0.22)
        mel = [
            (2.0, 67, 2.0), (4.0, 68, 2.0), (6.0, 67, 2.0), (8.0, 63, 3.0),
            (18.0, 72, 2.0), (20.0, 71, 2.0), (22.0, 68, 2.0), (24.0, 67, 3.5),
        ]
        for bp, m, d in mel:
            place_note(buf, bs, bp, inst_flute(midi_to_hz(m), d * bs, breath=0.10, vib_hz=4.4), 0.20)

    # 15. Fantasia Arena / Boss — Heroic Combat Brass & War Drums (E minor, 128 BPM, 8 bars)
    def bgm_fantasia_arena(buf, bs, tb):
        chords = [
            (40, [52, 55, 59]), (40, [52, 55, 59]), (48, [55, 60, 64]), (50, [57, 62, 66]),
            (40, [52, 55, 59]), (48, [55, 60, 64]), (47, [54, 59, 63]), (47, [54, 59, 63]),
        ]
        mel = [
            (0.0, 76, 1.0), (1.0, 79, 0.5), (1.5, 83, 0.5), (2.0, 81, 1.0), (3.0, 79, 1.0),
            (4.0, 76, 1.5), (5.5, 74, 0.5), (6.0, 76, 2.0),
            (8.0, 79, 1.0), (9.0, 81, 1.0), (10.0, 84, 1.5), (11.5, 83, 0.5),
            (12.0, 81, 2.0), (14.0, 78, 2.0),
            (16.0, 76, 0.5), (16.5, 79, 0.5), (17.0, 83, 1.0), (18.0, 88, 1.5), (19.5, 86, 0.5),
            (20.0, 84, 1.0), (21.0, 83, 1.0), (22.0, 79, 2.0),
            (24.0, 83, 1.0), (25.0, 81, 1.0), (26.0, 78, 1.0), (27.0, 75, 1.0),
            (28.0, 76, 3.0),
        ]
        kk = drum_kick(deep=True)
        sn = drum_snare(151)
        tk = drum_taiko()
        for bar, (root, notes) in enumerate(chords):
            b0 = bar * 4.0
            for s in range(8):
                place_note(buf, bs, b0 + s * 0.5, inst_bass(midi_to_hz(root), 0.45 * bs, synth=True), 0.30)
            place_note(buf, bs, b0, tk, 0.34)
            place_note(buf, bs, b0 + 1.0, sn, 0.24)
            place_note(buf, bs, b0 + 2.0, kk, 0.34)
            place_note(buf, bs, b0 + 2.5, kk, 0.24)
            place_note(buf, bs, b0 + 3.0, sn, 0.28)
        for bp, m, d in mel:
            place_note(buf, bs, bp, inst_brass(midi_to_hz(m), d * bs), 0.28)

    specs = [
        ("bgm_title_default.wav",      88,  8, 4, bgm_title_default,      0.30, -10.5),
        ("bgm_title_tet.wav",         108,  8, 4, bgm_title_tet,          0.22, -10.0),
        ("bgm_title_christmas.wav",    96,  8, 4, bgm_title_christmas,    0.32, -10.5),
        ("bgm_title_halloween.wav",   126,  8, 3, bgm_title_halloween,    0.26, -10.5),
        ("bgm_title_newyear.wav",     118,  8, 4, bgm_title_newyear,      0.24, -10.0),
        ("bgm_real_home.wav",          82,  8, 4, bgm_real_home,          0.24, -11.5),
        ("bgm_real_city.wav",         106,  8, 4, bgm_real_city,          0.20, -11.0),
        ("bgm_real_nightclub.wav",    120,  8, 4, bgm_real_nightclub,     0.22, -10.5),
        ("bgm_fantasia_peaceful.wav",  94,  8, 4, bgm_fantasia_peaceful,  0.28, -10.5),
        ("bgm_fantasia_city.wav",     102,  8, 4, bgm_fantasia_city,      0.24, -10.5),
        ("bgm_fantasia_eastern.wav",   86,  8, 4, bgm_fantasia_eastern,   0.32, -10.5),
        ("bgm_fantasia_beach.wav",    108,  8, 4, bgm_fantasia_beach,     0.22, -10.5),
        ("bgm_fantasia_frost_desert.wav", 84, 8, 4, bgm_fantasia_frost_desert, 0.34, -11.0),
        ("bgm_fantasia_dungeon.wav",   92,  8, 4, bgm_fantasia_dungeon,   0.36, -11.0),
        ("bgm_fantasia_arena.wav",    128,  8, 4, bgm_fantasia_arena,     0.22, -10.0),
    ]
    for fn, bpm, bars, bpb, fn_cb, rev, pdb in specs:
        y, db = render_bgm(bpm, bars, bpb, fn_cb, reverb_wet=rev, peak_db=pdb)
        write_wav(os.path.join(BGM_DIR, fn), y, peak_db=db)
    print(f"Built {len(specs)} BGM tracks -> {BGM_DIR}")


# ==============================================================================
# 8 AMBIENT ENVIRONMENTAL LOOPS (6-8s seamless)
# ==============================================================================
def make_seamless_noise_loop(dur, seed, low_hz, high_hz, mod_hz=0.25, mod_depth=0.25):
    n = int(SR * dur)
    rng = np.random.default_rng(seed)
    raw = rng.standard_normal(n)
    # Periodic FFT filtering guarantees mathematically seamless loop!
    filt = fft_filter(raw, low_hz=low_hz, high_hz=high_hz)
    t = np.arange(n, dtype=np.float64) / SR
    cycles = max(1, round(dur * mod_hz))
    mod = 1.0 - mod_depth * 0.5 + mod_depth * 0.5 * np.sin(2.0 * np.pi * cycles * t / dur)
    return filt * mod


def build_all_ambient():
    # 1. Warm indoor room tone
    room = make_seamless_noise_loop(6.0, 201, low_hz=45, high_hz=320, mod_hz=0.17, mod_depth=0.12)
    write_wav(os.path.join(AMB_DIR, "amb_room_tone.wav"), room, peak_db=-18.0)

    # 2. City breeze & soft urban air
    city = (make_seamless_noise_loop(7.0, 202, low_hz=70, high_hz=680, mod_hz=0.28, mod_depth=0.22)
            + 0.25 * make_seamless_noise_loop(7.0, 203, low_hz=800, high_hz=2200, mod_hz=0.14, mod_depth=0.35))
    write_wav(os.path.join(AMB_DIR, "amb_city_breeze.wav"), city, peak_db=-16.0)

    # 3. Forest nature (gentle wind + occasional soft melodic bird chirps)
    dur = 8.0
    forest = make_seamless_noise_loop(dur, 204, low_hz=180, high_hz=1900, mod_hz=0.25, mod_depth=0.38) * 0.55
    rng = np.random.default_rng(205)
    for t_chirp in [1.1, 2.7, 4.9, 6.4]:
        # 2-syllable soft woodland bird trill
        for sub in range(2):
            clen = int(SR * 0.14)
            ct = np.arange(clen) / SR
            f0 = rng.uniform(2200, 3100)
            f1 = f0 * rng.uniform(1.18, 1.38)
            freq = f0 + (f1 - f0) * np.sin(np.pi * ct / 0.14)
            chirp = np.sin(2.0 * np.pi * np.cumsum(freq) / SR) * np.sin(np.pi * ct / 0.14) ** 1.5
            mix_into(forest, chirp, int((t_chirp + sub * 0.18) * SR), 0.22)
    write_wav(os.path.join(AMB_DIR, "amb_forest_nature.wav"), forest, peak_db=-15.0)

    # 4. Ocean waves rolling onto shore
    dur = 8.0
    n = int(SR * dur)
    t = np.arange(n) / SR
    wave_env = 0.35 + 0.65 * (0.5 - 0.5 * np.cos(2.0 * np.pi * 2 * t / dur)) ** 1.6
    surf = make_seamless_noise_loop(dur, 206, low_hz=120, high_hz=2800, mod_hz=0.25, mod_depth=0.10) * wave_env
    deep = make_seamless_noise_loop(dur, 207, low_hz=45, high_hz=240, mod_hz=0.25, mod_depth=0.20) * 0.7
    write_wav(os.path.join(AMB_DIR, "amb_ocean_waves.wav"), surf + deep, peak_db=-14.0)

    # 5. Cold icy wind
    dur = 7.0
    cold = (make_seamless_noise_loop(dur, 208, low_hz=260, high_hz=1600, mod_hz=0.28, mod_depth=0.45)
            + 0.45 * make_seamless_noise_loop(dur, 209, low_hz=900, high_hz=2900, mod_hz=0.14, mod_depth=0.55))
    write_wav(os.path.join(AMB_DIR, "amb_cold_wind.wav"), cold, peak_db=-15.0)

    # 6. Desert howling sand wind
    dur = 7.0
    desert = (make_seamless_noise_loop(dur, 210, low_hz=180, high_hz=1100, mod_hz=0.28, mod_depth=0.48)
              + 0.35 * make_seamless_noise_loop(dur, 211, low_hz=1400, high_hz=4200, mod_hz=0.42, mod_depth=0.42))
    write_wav(os.path.join(AMB_DIR, "amb_desert_wind.wav"), desert, peak_db=-15.0)

    # 7. Dungeon / cave low rumble + echoing water drops
    dur = 8.0
    dung = make_seamless_noise_loop(dur, 212, low_hz=38, high_hz=210, mod_hz=0.125, mod_depth=0.25) * 0.75
    for t_drop, f0 in [(1.4, 980.0), (4.2, 1240.0), (6.7, 860.0)]:
        dlen = int(SR * 0.11)
        dt = np.arange(dlen) / SR
        freq = f0 * (1.0 + 0.45 * (dt / 0.11))
        drop = np.sin(2.0 * np.pi * np.cumsum(freq) / SR) * np.exp(-dt * 34.0)
        drop = add_reverb(np.pad(drop, (0, int(SR * 0.5))), wet=0.45, decay=0.6)
        mix_into(dung, drop, int(t_drop * SR), 0.32)
    write_wav(os.path.join(AMB_DIR, "amb_dungeon_drip.wav"), dung, peak_db=-15.0)

    # 8. Rain patter
    dur = 6.0
    rain = (make_seamless_noise_loop(dur, 213, low_hz=450, high_hz=5800, mod_hz=0.33, mod_depth=0.12)
            + 0.45 * make_seamless_noise_loop(dur, 214, low_hz=120, high_hz=600, mod_hz=0.17, mod_depth=0.18))
    write_wav(os.path.join(AMB_DIR, "amb_rain.wav"), rain, peak_db=-14.0)
    print(f"Built 8 Ambient tracks -> {AMB_DIR}")


# ==============================================================================
# 38 GAMEPLAY, COMBAT, UI, RPG, GARDEN & VEHICLE SFX
# ==============================================================================
def build_all_sfx():
    def save(name, sig, db=-2.5):
        write_wav(os.path.join(SFX_DIR, name), apply_edge_fade(sig, 4.0, 8.0), peak_db=db)

    # --- FOOTSTEPS (5 surfaces) ---
    def make_step(seed, lo, hi, thump_hz, dur=0.11):
        n = int(SR * dur)
        t = np.arange(n) / SR
        rng = np.random.default_rng(seed)
        ns = fft_filter(rng.standard_normal(n), low_hz=lo, high_hz=hi) * np.exp(-t * (28.0 / dur * 0.11))
        th = np.sin(2.0 * np.pi * thump_hz * t) * np.exp(-t * 36.0)
        return ns * 0.65 + th * 0.45

    save("sfx_step_wood.wav",  make_step(301, 220, 1400, 145.0, 0.095), -5.0)
    save("sfx_step_stone.wav", make_step(302, 500, 3200, 210.0, 0.085), -5.0)
    save("sfx_step_grass.wav", make_step(303, 900, 4800, 110.0, 0.120), -6.0)
    save("sfx_step_snow.wav",  make_step(304, 1400, 6200, 130.0, 0.140), -5.5)
    save("sfx_step_sand.wav",  make_step(305, 1100, 5200, 95.0,  0.135), -5.5)

    # --- COMBAT SWINGS & IMPACTS ---
    # Punch swing
    t = np.arange(int(SR * 0.16)) / SR
    rng = np.random.default_rng(310)
    punch_n = fft_filter(rng.standard_normal(len(t)), low_hz=260, high_hz=1500) * np.sin(np.pi * t / 0.16)
    punch_s = np.sin(2 * np.pi * np.cumsum(300 - 190 * (t / 0.16)) / SR) * np.exp(-t * 18)
    save("sfx_punch_swing.wav", punch_n * 0.7 + punch_s * 0.35, -3.5)

    # Melee steel slash
    t = np.arange(int(SR * 0.21)) / SR
    rng = np.random.default_rng(311)
    swish = fft_filter(rng.standard_normal(len(t)), low_hz=900, high_hz=6400) * (np.sin(np.pi * t / 0.21) ** 1.4)
    steel = np.sin(2 * np.pi * np.cumsum(1650 - 950 * (t / 0.21)) / SR) * np.exp(-t * 14) * 0.28
    save("sfx_melee_swing.wav", swish * 0.8 + steel, -2.5)

    # Hit flesh
    t = np.arange(int(SR * 0.17)) / SR
    rng = np.random.default_rng(312)
    thud = np.sin(2 * np.pi * np.cumsum(175 * np.exp(-t * 22) + 52) / SR) * np.exp(-t * 18)
    crack = fft_filter(rng.standard_normal(len(t)), low_hz=700, high_hz=4500) * np.exp(-t * 32)
    save("sfx_hit_flesh.wav", thud * 0.85 + crack * 0.55, -2.0)

    # Critical hit
    t = np.arange(int(SR * 0.32)) / SR
    rng = np.random.default_rng(313)
    thud = np.sin(2 * np.pi * np.cumsum(240 * np.exp(-t * 24) + 55) / SR) * np.exp(-t * 12)
    crack = fft_filter(rng.standard_normal(len(t)), low_hz=1200, high_hz=7200) * np.exp(-t * 22)
    ring = (np.sin(2 * np.pi * 1175 * t) + 0.5 * np.sin(2 * np.pi * 1760 * t)) * np.exp(-t * 11)
    save("sfx_hit_crit.wav", thud * 0.7 + crack * 0.5 + ring * 0.45, -1.5)

    # Player hurt
    t = np.arange(int(SR * 0.24)) / SR
    rng = np.random.default_rng(314)
    low = np.sin(2 * np.pi * np.cumsum(145 - 80 * (t / 0.24)) / SR) * np.exp(-t * 11)
    grit = fft_filter(rng.standard_normal(len(t)), low_hz=200, high_hz=1600) * np.exp(-t * 20)
    save("sfx_player_hurt.wav", low * 0.85 + grit * 0.45, -2.0)

    # Shield block metallic clang
    t = np.arange(int(SR * 0.35)) / SR
    clang = (np.sin(2 * np.pi * 920 * t) * np.exp(-t * 12)
             + 0.7 * np.sin(2 * np.pi * 1490 * t) * np.exp(-t * 14)
             + 0.45 * np.sin(2 * np.pi * 2340 * t) * np.exp(-t * 18))
    save("sfx_shield_block.wav", add_reverb(clang, wet=0.22), -2.0)

    # Dodge whoosh
    t = np.arange(int(SR * 0.18)) / SR
    rng = np.random.default_rng(316)
    whoosh = fft_filter(rng.standard_normal(len(t)), low_hz=1100, high_hz=5500) * np.sin(np.pi * t / 0.18)
    sweep = np.sin(2 * np.pi * np.cumsum(420 + 680 * (t / 0.18)) / SR) * np.exp(-t * 14) * 0.25
    save("sfx_dodge_whoosh.wav", whoosh * 0.75 + sweep, -3.5)

    # Enemy attack growl / claw
    t = np.arange(int(SR * 0.25)) / SR
    rng = np.random.default_rng(317)
    growl = (np.sin(2 * np.pi * np.cumsum(155 - 55 * (t / 0.25)) / SR)
             + 0.5 * np.sin(2 * np.pi * np.cumsum(232 - 80 * (t / 0.25)) / SR)) * np.exp(-t * 9)
    claw = fft_filter(rng.standard_normal(len(t)), low_hz=1000, high_hz=4800) * np.exp(-t * 22)
    save("sfx_enemy_attack.wav", growl * 0.65 + claw * 0.45, -3.0)

    # Enemy defeat
    buf = np.zeros(int(SR * 0.55))
    t = np.arange(int(SR * 0.32)) / SR
    drop = np.sin(2 * np.pi * np.cumsum(220 * np.exp(-t * 7) + 48) / SR) * np.exp(-t * 8)
    mix_into(buf, drop, 0, 0.65)
    mix_into(buf, inst_celesta(midi_to_hz(76), 0.26), int(SR * 0.14), 0.40)
    mix_into(buf, inst_celesta(midi_to_hz(83), 0.30), int(SR * 0.22), 0.45)
    save("sfx_enemy_defeat.wav", add_reverb(buf, wet=0.25), -2.5)

    # Boss defeat fanfare
    buf = np.zeros(int(SR * 1.45))
    for off, note, d in [(0.0, 62, 0.25), (0.14, 66, 0.25), (0.28, 69, 0.25), (0.42, 74, 0.85)]:
        mix_into(buf, inst_brass(midi_to_hz(note), d), int(SR * off), 0.45)
        mix_into(buf, inst_celesta(midi_to_hz(note + 12), d * 0.9), int(SR * off), 0.22)
    mix_into(buf, drum_taiko(), 0, 0.5)
    mix_into(buf, drum_taiko(), int(SR * 0.42), 0.6)
    save("sfx_boss_defeat.wav", add_reverb(buf, wet=0.35), -1.5)

    # Player defeat sting
    buf = np.zeros(int(SR * 1.25))
    for off, note, d in [(0.0, 62, 0.38), (0.28, 60, 0.38), (0.56, 57, 0.62)]:
        mix_into(buf, inst_pad(midi_to_hz(note), d, dark=0.6), int(SR * off), 0.55)
        mix_into(buf, inst_bass(midi_to_hz(note - 12), d), int(SR * off), 0.40)
    save("sfx_player_defeat.wav", add_reverb(buf, wet=0.35), -2.5)

    # --- 6 UNIQUE PLAYER SKILLS ---
    # 1. Whirlwind
    t = np.arange(int(SR * 0.52)) / SR
    rng = np.random.default_rng(321)
    spin = (0.5 + 0.5 * np.sin(2 * np.pi * 11 * t)) * np.sin(np.pi * t / 0.52)
    wind = fft_filter(rng.standard_normal(len(t)), low_hz=700, high_hz=5800) * spin
    blade = np.sin(2 * np.pi * np.cumsum(700 + 500 * np.sin(2 * np.pi * 6 * t)) / SR) * spin * 0.28
    save("sfx_skill_whirlwind.wav", wind * 0.85 + blade, -2.0)

    # 2. Aegis Guard
    buf = np.zeros(int(SR * 0.72))
    for off, n in [(0.0, 67), (0.07, 74), (0.14, 79), (0.21, 83)]:
        mix_into(buf, inst_celesta(midi_to_hz(n), 0.48), int(SR * off), 0.42)
    mix_into(buf, inst_pad(midi_to_hz(55), 0.65), 0, 0.35)
    save("sfx_skill_aegis.wav", add_reverb(buf, wet=0.35), -2.0)

    # 3. Dash Strike
    t = np.arange(int(SR * 0.34)) / SR
    rng = np.random.default_rng(323)
    zip_s = np.sin(2 * np.pi * np.cumsum(380 + 1800 * np.exp(-t * 14)) / SR) * np.exp(-t * 9)
    air = fft_filter(rng.standard_normal(len(t)), low_hz=1200, high_hz=7000) * np.exp(-t * 12)
    save("sfx_skill_dash.wav", zip_s * 0.6 + air * 0.7, -2.0)

    # 4. War Cry
    buf = np.zeros(int(SR * 0.75))
    mix_into(buf, inst_brass(midi_to_hz(50), 0.68), 0, 0.55)
    mix_into(buf, inst_brass(midi_to_hz(57), 0.65), int(SR * 0.05), 0.50)
    mix_into(buf, inst_brass(midi_to_hz(62), 0.60), int(SR * 0.12), 0.45)
    mix_into(buf, drum_taiko(), 0, 0.55)
    save("sfx_skill_warcry.wav", add_reverb(buf, wet=0.30), -2.0)

    # 5. Vital Surge (Heal)
    buf = np.zeros(int(SR * 0.80))
    for idx, n in enumerate([64, 68, 71, 76, 80, 83]):
        mix_into(buf, inst_celesta(midi_to_hz(n), 0.42), int(SR * idx * 0.075), 0.36)
    mix_into(buf, inst_pad(midi_to_hz(64), 0.70), 0, 0.28)
    save("sfx_skill_vitalsurge.wav", add_reverb(buf, wet=0.38), -2.0)

    # 6. Dragon Cleave (Fire Explosion + Slash)
    t = np.arange(int(SR * 0.68)) / SR
    rng = np.random.default_rng(326)
    boom = np.sin(2 * np.pi * np.cumsum(190 * np.exp(-t * 9) + 42) / SR) * np.exp(-t * 5.5)
    roar = fft_filter(rng.standard_normal(len(t)), low_hz=140, high_hz=3800) * np.exp(-t * 5.0)
    blaze = fft_filter(rng.standard_normal(len(t)), low_hz=1800, high_hz=6800) * np.exp(-t * 8.5)
    save("sfx_skill_dragoncleave.wav", add_reverb(boom * 0.75 + roar * 0.65 + blaze * 0.35, wet=0.28), -1.5)

    # --- RPG PROGRESSION, ECONOMY & INVENTORY ---
    # Level Up (JRPG ascending major 9th arpeggio)
    buf = np.zeros(int(SR * 1.15))
    for off, n, d in [(0.0, 60, 0.24), (0.09, 64, 0.24), (0.18, 67, 0.24), (0.27, 72, 0.32), (0.38, 74, 0.32), (0.49, 76, 0.62)]:
        mix_into(buf, inst_celesta(midi_to_hz(n), d), int(SR * off), 0.44)
        mix_into(buf, inst_rhodes(midi_to_hz(n - 12), d), int(SR * off), 0.22)
    save("sfx_level_up.wav", add_reverb(buf, wet=0.34), -1.8)

    # Quest Complete
    buf = np.zeros(int(SR * 1.05))
    for off, n, d in [(0.0, 62, 0.22), (0.12, 66, 0.22), (0.24, 69, 0.24), (0.38, 74, 0.60)]:
        mix_into(buf, inst_pluck(midi_to_hz(n), d, bright=1.2), int(SR * off), 0.42)
        mix_into(buf, inst_celesta(midi_to_hz(n + 12), d), int(SR * off), 0.28)
    save("sfx_quest_complete.wav", add_reverb(buf, wet=0.32), -2.0)

    # Quest Progress ding
    buf = np.zeros(int(SR * 0.42))
    mix_into(buf, inst_celesta(midi_to_hz(74), 0.22), 0, 0.45)
    mix_into(buf, inst_celesta(midi_to_hz(81), 0.30), int(SR * 0.10), 0.50)
    save("sfx_quest_progress.wav", add_reverb(buf, wet=0.25), -2.5)

    # Pickup item (880 -> 1320 Hz sparkling blip)
    t = np.arange(int(SR * 0.16)) / SR
    freq = 880.0 + 440.0 * (t / 0.16)
    pk = (np.sin(2 * np.pi * np.cumsum(freq) / SR) + 0.35 * np.sin(4 * np.pi * np.cumsum(freq) / SR)) * np.exp(-t * 15)
    save("sfx_pickup_item.wav", pk, -2.5)

    # Coin trade (double metallic gold clink)
    buf = np.zeros(int(SR * 0.36))
    for off, f0 in [(0.0, 2093.0), (0.085, 2637.0)]:
        tc = np.arange(int(SR * 0.22)) / SR
        cl = (np.sin(2 * np.pi * f0 * tc) + 0.45 * np.sin(2 * np.pi * f0 * 1.52 * tc)) * np.exp(-tc * 18)
        mix_into(buf, cl, int(SR * off), 0.50)
    save("sfx_coin_trade.wav", add_reverb(buf, wet=0.18), -2.5)

    # Equip gear (leather/steel snap)
    buf = np.zeros(int(SR * 0.24))
    t = np.arange(int(SR * 0.14)) / SR
    rng = np.random.default_rng(341)
    snap = fft_filter(rng.standard_normal(len(t)), low_hz=600, high_hz=3600) * np.exp(-t * 32)
    clink = np.sin(2 * np.pi * 1380 * t) * np.exp(-t * 24)
    mix_into(buf, snap * 0.65, 0, 1.0)
    mix_into(buf, clink * 0.45, int(SR * 0.05), 1.0)
    save("sfx_equip_gear.wav", buf, -3.0)

    # Drink potion (bubbly glug + sparkle)
    buf = np.zeros(int(SR * 0.46))
    for idx, f0 in enumerate([340, 460, 620]):
        tg = np.arange(int(SR * 0.085)) / SR
        glug = np.sin(2 * np.pi * np.cumsum(f0 + 180 * (tg / 0.085)) / SR) * np.sin(np.pi * tg / 0.085)
        mix_into(buf, glug, int(SR * idx * 0.09), 0.55)
    mix_into(buf, inst_celesta(midi_to_hz(84), 0.22), int(SR * 0.24), 0.35)
    save("sfx_drink_potion.wav", buf, -3.0)

    # Eat food (crisp double crunch)
    buf = np.zeros(int(SR * 0.36))
    rng = np.random.default_rng(343)
    for off in (0.0, 0.15):
        tc = np.arange(int(SR * 0.11)) / SR
        cr = fft_filter(rng.standard_normal(len(tc)), low_hz=750, high_hz=4400) * np.sin(np.pi * tc / 0.11) ** 1.3
        mix_into(buf, cr, int(SR * off), 0.75)
    save("sfx_eat_food.wav", buf, -3.5)

    # Friend heart chime
    buf = np.zeros(int(SR * 0.55))
    mix_into(buf, inst_celesta(midi_to_hz(76), 0.30), 0, 0.45)
    mix_into(buf, inst_celesta(midi_to_hz(81), 0.36), int(SR * 0.11), 0.52)
    mix_into(buf, inst_rhodes(midi_to_hz(69), 0.38), int(SR * 0.11), 0.22)
    save("sfx_friend_heart.wav", add_reverb(buf, wet=0.30), -2.5)

    # Companion join triad
    buf = np.zeros(int(SR * 0.70))
    for off, n in [(0.0, 67), (0.10, 71), (0.20, 74), (0.30, 79)]:
        mix_into(buf, inst_pluck(midi_to_hz(n), 0.36, bright=1.2), int(SR * off), 0.44)
    save("sfx_companion_join.wav", add_reverb(buf, wet=0.28), -2.5)

    # --- WORLD INTERACTION, DOORS, TELEPORT, GARDEN & VEHICLES ---
    # Door transition
    t = np.arange(int(SR * 0.28)) / SR
    rng = np.random.default_rng(350)
    latch = fft_filter(rng.standard_normal(len(t)), low_hz=300, high_hz=2200) * np.exp(-t * 24)
    wood = np.sin(2 * np.pi * np.cumsum(165 - 60 * (t / 0.28)) / SR) * np.exp(-t * 11)
    save("sfx_door_open.wav", latch * 0.6 + wood * 0.65, -3.5)

    # Arcane teleport warp
    t = np.arange(int(SR * 0.88)) / SR
    freq = 280.0 + 980.0 * (t / 0.88) ** 1.4
    shimmer = (np.sin(2 * np.pi * np.cumsum(freq) / SR)
               + 0.45 * np.sin(2 * np.pi * np.cumsum(freq * 1.5) / SR)) * np.sin(np.pi * t / 0.88)
    buf = add_reverb(shimmer * 0.6, wet=0.38)
    mix_into(buf, inst_celesta(midi_to_hz(84), 0.35), int(SR * 0.50), 0.42)
    save("sfx_teleport_warp.wav", buf, -2.2)

    # Garden plant
    t = np.arange(int(SR * 0.20)) / SR
    rng = np.random.default_rng(352)
    soil = fft_filter(rng.standard_normal(len(t)), low_hz=350, high_hz=2600) * np.sin(np.pi * t / 0.20)
    save("sfx_garden_plant.wav", soil, -3.5)

    # Garden water splash
    t = np.arange(int(SR * 0.38)) / SR
    rng = np.random.default_rng(353)
    splash = fft_filter(rng.standard_normal(len(t)), low_hz=900, high_hz=5600) * np.sin(np.pi * t / 0.38)
    for off, f0 in [(0.05, 680), (0.13, 880), (0.21, 1080)]:
        td = np.arange(int(SR * 0.06)) / SR
        mix_into(splash, np.sin(2 * np.pi * np.cumsum(f0 + 300 * (td / 0.06)) / SR) * np.exp(-td * 35), int(SR * off), 0.28)
    save("sfx_garden_water.wav", splash, -3.0)

    # Garden harvest pop + chime
    buf = np.zeros(int(SR * 0.34))
    tp = np.arange(int(SR * 0.09)) / SR
    pop = np.sin(2 * np.pi * np.cumsum(260 + 560 * (tp / 0.09)) / SR) * np.exp(-tp * 26)
    mix_into(buf, pop, 0, 0.70)
    mix_into(buf, inst_celesta(midi_to_hz(79), 0.24), int(SR * 0.06), 0.45)
    save("sfx_garden_harvest.wav", buf, -2.5)

    # Vehicle mount
    t = np.arange(int(SR * 0.32)) / SR
    rev = (np.sin(2 * np.pi * np.cumsum(85 + 95 * np.sin(np.pi * t / 0.32)) / SR)
           + 0.45 * np.sin(2 * np.pi * np.cumsum(170 + 190 * np.sin(np.pi * t / 0.32)) / SR)) * np.sin(np.pi * t / 0.32)
    save("sfx_vehicle_mount.wav", rev, -3.5)

    # Vehicle loops (seamless 2.0s)
    # Moto idle/cruise engine purr
    dur = 2.0
    n = int(SR * dur)
    t = np.arange(n) / SR
    moto = (np.sin(2 * np.pi * 64 * t) + 0.55 * np.sin(2 * np.pi * 128 * t) + 0.25 * np.sin(2 * np.pi * 192 * t))
    moto *= (0.85 + 0.15 * np.sin(2 * np.pi * 16 * t))
    moto += make_seamless_noise_loop(dur, 360, low_hz=110, high_hz=480, mod_hz=4.0, mod_depth=0.2) * 0.25
    write_wav(os.path.join(SFX_DIR, "sfx_loop_moto.wav"), moto, peak_db=-12.0)

    # Horse gallop loop
    dur = 1.2
    buf = np.zeros(int(SR * dur))
    for off, p in [(0.0, 1.0), (0.14, 0.85), (0.28, 0.95), (0.60, 1.0), (0.74, 0.85), (0.88, 0.95)]:
        mix_into(buf, make_step(361 + int(off * 100), 280, 2200, 155.0 * p, 0.09), int(SR * off), 0.75 * p)
    write_wav(os.path.join(SFX_DIR, "sfx_loop_horse.wav"), buf, peak_db=-9.0)

    # Boat water glide loop
    boat = make_seamless_noise_loop(4.0, 365, low_hz=200, high_hz=2200, mod_hz=0.75, mod_depth=0.45)
    write_wav(os.path.join(SFX_DIR, "sfx_loop_boat.wav"), boat, peak_db=-14.0)

    # --- UI & DIALOGUE ---
    # UI click (clean 28ms wooden/crystal tap)
    t = np.arange(int(SR * 0.032)) / SR
    rng = np.random.default_rng(370)
    clk = (np.sin(2 * np.pi * 1180 * t) * np.exp(-t * 110) * 0.65
           + fft_filter(rng.standard_normal(len(t)), low_hz=1600, high_hz=5500) * np.exp(-t * 140) * 0.45)
    save("sfx_ui_click.wav", clk, -4.0)

    # UI hover (ultra soft 18ms tick)
    t = np.arange(int(SR * 0.020)) / SR
    hov = np.sin(2 * np.pi * 1480 * t) * np.exp(-t * 170)
    save("sfx_ui_hover.wav", hov, -9.0)

    # UI open (warm rising two-tone sweep)
    buf = np.zeros(int(SR * 0.19))
    mix_into(buf, inst_celesta(midi_to_hz(69), 0.12), 0, 0.42)
    mix_into(buf, inst_celesta(midi_to_hz(76), 0.14), int(SR * 0.05), 0.48)
    save("sfx_ui_open.wav", buf, -4.0)

    # UI close (soft descending pop)
    buf = np.zeros(int(SR * 0.16))
    mix_into(buf, inst_celesta(midi_to_hz(74), 0.10), 0, 0.40)
    mix_into(buf, inst_celesta(midi_to_hz(67), 0.12), int(SR * 0.045), 0.38)
    save("sfx_ui_close.wav", buf, -4.5)

    # UI error (gentle low double-buzz)
    buf = np.zeros(int(SR * 0.26))
    for off in (0.0, 0.12):
        te = np.arange(int(SR * 0.09)) / SR
        er = (np.sin(2 * np.pi * 210 * te) + 0.45 * np.sin(2 * np.pi * 315 * te)) * np.exp(-te * 18)
        mix_into(buf, er, int(SR * off), 0.60)
    save("sfx_ui_error.wav", buf, -3.5)

    # NPC talk open chime
    buf = np.zeros(int(SR * 0.22))
    mix_into(buf, inst_rhodes(midi_to_hz(72), 0.14), 0, 0.45)
    mix_into(buf, inst_rhodes(midi_to_hz(79), 0.16), int(SR * 0.055), 0.48)
    save("sfx_npc_talk.wav", buf, -4.0)

    print(f"Built 41 SFX clips -> {SFX_DIR}")


def main():
    build_all_bgm()
    build_all_ambient()
    build_all_sfx()
    total_files = 0
    total_bytes = 0
    for r, _, files in os.walk(AUDIO_ROOT):
        for fn in files:
            if fn.endswith(".wav"):
                total_files += 1
                total_bytes += os.path.getsize(os.path.join(r, fn))
    print(f"TOTAL AUDIO LIBRARY: {total_files} WAV files, {total_bytes / (1024 * 1024):.2f} MB")


if __name__ == "__main__":
    main()
