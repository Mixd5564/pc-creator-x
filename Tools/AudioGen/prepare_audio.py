"""Rebuild Android game audio offline. Optional External samples take priority."""
from math import gcd
from pathlib import Path
import numpy as np
import soundfile as sf
from scipy.signal import butter, resample_poly, sosfilt

HERE = Path(__file__).resolve().parent
OUT = HERE.parents[1] / 'Assets/PCX/Resources/Audio'
FORMATS = ('.wav', '.flac', '.ogg', '.mp3')
LOOPS = {'garage_ambient': .6, 'pc_fan_loop': .28, 'air_spray': .065}


def prepare(path, name):
    music = name.startswith('radio_')
    rate = 32000 if music else 24000
    x, sr = sf.read(path, dtype='float32', always_2d=True)
    if not music or x.shape[1] > 2:
        x = x.mean(axis=1, keepdims=True)
    g = gcd(rate, sr)
    x = resample_poly(x, rate // g, sr // g, axis=0)
    if len(x) < rate * .024 or not np.isfinite(x).all() or abs(x).max() < 1e-6:
        raise ValueError(f'Invalid recording {path}')
    if not music:
        # Keep the transient, remove pre-roll and low-frequency handling noise.
        x = sosfilt(butter(2, 650 if name == 'post_beep' else 45, 'highpass', fs=rate, output='sos'), x, axis=0)
        if name not in LOOPS:
            onset = np.flatnonzero(abs(x[:, 0]) >= abs(x).max() * .058)[0]
            x = x[max(0, onset - int(.007 * rate)):]
    if name in LOOPS:
        n = min(int(LOOPS[name] * rate), len(x) // 4)
        t = np.linspace(0, np.pi / 2, n)[:, None]
        blend = x[-n:] * np.cos(t) + x[:n] * np.sin(t)
        x = np.concatenate((blend, x[n:-n]))
    else:
        n = int(rate * .006)
        fade = np.sin(np.linspace(0, np.pi / 2, n))[:, None] ** 2
        x[:n] *= fade
        x[-n:] *= fade[::-1]
    # Active 40 ms frames keep silence and long reverb tails out of the RMS estimate.
    window = min(len(x), int(.04 * rate))
    frames = x[:len(x) // window * window].reshape(-1, window * x.shape[1])
    power = np.mean(frames ** 2, axis=1)
    rms = np.sqrt(np.mean(power[power > power.max() * .01]))
    target = -21 if music else -24 if name in LOOPS or name.startswith('ui_') else -20
    x *= min(10 ** (target / 20) / rms, .84 / abs(x).max())
    if not np.isfinite(x).all() or len(x) <= .02 * rate:
        raise ValueError(name)
    sf.write(OUT / (name + '.wav'), x, rate, subtype='PCM_16')
    print(f'{name:17s} {len(x)/rate:7.3f}s  peak {abs(x).max():.3f}  {path.parent.name}')


if __name__ == '__main__':
    OUT.mkdir(parents=True, exist_ok=True)
    for src in sorted((HERE / 'Sources').iterdir()):
        if src.suffix.lower() not in FORMATS:
            continue
        override = next((HERE/'External'/(src.stem+ext) for ext in FORMATS
                         if (HERE/'External'/(src.stem+ext)).is_file()), src)
        prepare(override, src.stem)
