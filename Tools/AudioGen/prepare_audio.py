"""Rebuild Android game audio offline. Optional External samples take priority."""
from math import gcd
import json
import subprocess
from pathlib import Path
import numpy as np
import soundfile as sf
from scipy.signal import butter, resample_poly, sosfilt

HERE = Path(__file__).resolve().parent
OUT = HERE.parents[1] / 'Assets/PCX/Resources/Audio'
FORMATS = ('.wav', '.flac', '.ogg', '.mp3')
LOOPS = {'garage_ambient': .6, 'pc_fan_loop': .28, 'air_spray': .065}


def music_loop(path, name):
    from imageio_ffmpeg import get_ffmpeg_exe
    ffmpeg = get_ffmpeg_exe()
    length = min(sf.info(path).duration, 209.96)
    if length < 90:
        raise ValueError(f'Short music source: {name}')
    # Measure after the fades and EQ. Keep some true-peak headroom for Vorbis.
    chain = (f'atrim=end={length},highpass=f=27,treble=g=-1.5:f=7000,'
             f'afade=t=in:d=1.5,afade=t=out:st={length-1.5}:d=1.5')
    norm = 'loudnorm=I=-15:TP=-2.2:LRA=11:print_format=json'
    def measure(file, filters):
        run = subprocess.run([ffmpeg, '-hide_banner', '-nostats', '-i', str(file), '-af', filters,
                              '-f', 'null', '-'], capture_output=True, check=True)
        return json.loads(run.stderr[run.stderr.rfind(b'{'):run.stderr.rfind(b'}')+1])
    m = measure(path, chain+','+norm)
    data = (f":measured_I={m['input_i']}:measured_LRA={m['input_lra']}:measured_TP={m['input_tp']}"
            f":measured_thresh={m['input_thresh']}:offset={m['target_offset']}:linear=true")
    output = OUT / (name + '.ogg')
    pcm = subprocess.run([ffmpeg, '-loglevel', 'error', '-i', str(path), '-af', chain+','+norm+data,
                          '-ar', '44100', '-ac', '2', '-f', 'f32le', '-'], stdout=subprocess.PIPE, check=True)
    stereo = np.frombuffer(pcm.stdout, dtype='<f4').reshape(-1, 2)
    # libsndfile writes Vorbis granule positions accepted by Unity's FMOD importer.
    with sf.SoundFile(output, 'w', samplerate=44100, channels=2, subtype='VORBIS', compression_level=.38) as stream:
        for i in range(0, len(stereo), 8192):
            stream.write(stereo[i:i+8192].copy())
    levels = measure(output, norm)
    print(name, length, output.stat().st_size, levels['input_i'], 'LUFS', levels['input_tp'], 'dBTP', flush=True)


def prepare(path, name):
    if name.startswith('radio_'):
        return music_loop(path, name)
    rate = 24000
    x, sr = sf.read(path, dtype='float32', always_2d=True)
    x = x.mean(axis=1, keepdims=True)
    g = gcd(rate, sr)
    x = resample_poly(x, rate // g, sr // g, axis=0)
    if len(x) < rate * .024 or not np.isfinite(x).all() or abs(x).max() < 1e-6:
        raise ValueError(f'Invalid recording {path}')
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
    target = -24 if name in LOOPS or name.startswith('ui_') else -20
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
