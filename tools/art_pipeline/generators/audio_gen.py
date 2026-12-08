"""
Chronogrove Original Procedural Audio Bank Generator (Lightweight 22050 Hz 16-bit Mono WAV).

Produces 10 original, pleasant, copyright-free audio clips (zero external audio dependencies):
  - SFX_Place.wav, SFX_Rotate.wav, SFX_WaterActivate.wav, SFX_EnergyActivate.wav,
    SFX_VegetationGrowth.wav, SFX_Warning.wav, SFX_ObjectiveComplete.wav,
    SFX_Victory.wav, SFX_Discovery.wav, AMB_IslandWind.wav
"""
from __future__ import annotations

import math
import struct
import wave
from pathlib import Path
from typing import Any, Callable, Dict, List

SAMPLE_RATE = 22050


def _write_wav(path: Path, duration_sec: float, fn: Callable[[float, int], float]) -> int:
    path.parent.mkdir(parents=True, exist_ok=True)
    n = int(SAMPLE_RATE * duration_sec)
    frames = bytearray()
    for i in range(n):
        t = i / SAMPLE_RATE
        sample = max(-1.0, min(1.0, fn(t, i)))
        frames.extend(struct.pack("<h", int(sample * 30000)))
    with wave.open(str(path), "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SAMPLE_RATE)
        wf.writeframes(bytes(frames))
    return path.stat().st_size


def _det_noise(i: int) -> float:
    x = (i * 1103515245 + 12345) & 0x7FFFFFFF
    return (x / 0x3FFFFFFF) - 1.0


def generate_all_audio(audio_dir: Path) -> List[Dict[str, Any]]:
    clips: List[tuple[str, float, Callable[[float, int], float]]] = [
        # Tactile wooden/ceramic stone click
        ("SFX_Place", 0.16, lambda t, i: math.exp(-t * 28.0) * (0.6 * math.sin(2 * math.pi * (240 - t * 600) * t) + 0.25 * _det_noise(i))),
        # Crisp mechanical brass ratchet tick
        ("SFX_Rotate", 0.10, lambda t, i: math.exp(-t * 42.0) * (0.55 * math.sin(2 * math.pi * 680 * t) + 0.2 * math.sin(2 * math.pi * 1120 * t))),
        # Rising turquoise water chime + gentle bubble shimmer
        ("SFX_WaterActivate", 0.42, lambda t, i: math.exp(-t * 6.5) * (0.5 * math.sin(2 * math.pi * (392 + 180 * t) * t) + 0.25 * math.sin(2 * math.pi * 784 * t) + 0.08 * _det_noise(i) * math.exp(-t * 8))),
        # Warm golden harmonic hum + crystalline ping
        ("SFX_EnergyActivate", 0.45, lambda t, i: math.exp(-t * 5.2) * (0.45 * math.sin(2 * math.pi * 440 * t) + 0.35 * math.sin(2 * math.pi * 659.25 * t) + 0.2 * math.sin(2 * math.pi * 880 * t))),
        # Ascending pentatonic botanical bloom arpeggio
        ("SFX_VegetationGrowth", 0.50, lambda t, i: math.exp(-t * 4.5) * 0.55 * math.sin(2 * math.pi * (523.25 if t < 0.16 else 659.25 if t < 0.32 else 783.99) * t)),
        # Soft low-brass environmental warning pulse
        ("SFX_Warning", 0.38, lambda t, i: math.exp(-t * 5.0) * (0.55 * math.sin(2 * math.pi * 196 * t) + 0.3 * math.sin(2 * math.pi * 233.08 * t))),
        # Clear two-note objective chime (G5 -> C6)
        ("SFX_ObjectiveComplete", 0.55, lambda t, i: math.exp(-t * 4.2) * 0.55 * math.sin(2 * math.pi * (783.99 if t < 0.20 else 1046.50) * t)),
        # Warm triumphant C-major9 restoration fanfare chord
        ("SFX_Victory", 1.10, lambda t, i: math.exp(-t * 2.4) * (0.28 * math.sin(2 * math.pi * 523.25 * t) + 0.24 * math.sin(2 * math.pi * 659.25 * t) + 0.22 * math.sin(2 * math.pi * 783.99 * t) + 0.18 * math.sin(2 * math.pi * 1174.66 * t))),
        # Shimmering ancient relic discovery bell
        ("SFX_Discovery", 0.72, lambda t, i: math.exp(-t * 3.5) * (0.4 * math.sin(2 * math.pi * 880 * t) + 0.3 * math.sin(2 * math.pi * 1318.5 * t) + 0.2 * math.sin(2 * math.pi * 1760 * t))),
        # Gentle loopable floating-island breeze ambience (2.0s)
        ("AMB_IslandWind", 2.00, lambda t, i: (0.10 + 0.05 * math.sin(2 * math.pi * 0.5 * t)) * (0.6 * math.sin(2 * math.pi * 110 * t) + 0.4 * _det_noise(i) * 0.25)),
    ]

    entries: List[Dict[str, Any]] = []
    for clip_id, dur, fn in clips:
        wav_path = audio_dir / f"{clip_id}.wav"
        size_bytes = _write_wav(wav_path, dur, fn)
        entries.append(
            {
                "assetId": clip_id,
                "category": "Audio",
                "file": str(wav_path.as_posix()),
                "durationSec": dur,
                "sizeBytes": size_bytes,
                "sampleRate": SAMPLE_RATE,
                "status": "ProductionProcedural",
            }
        )
    return entries
