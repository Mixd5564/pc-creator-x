# Deterministic mono PCM effects. No external samples or dependencies.
from math import sin, tau, exp
from pathlib import Path
from random import Random
import wave
import struct

rate = 22050
out = Path(__file__).resolve().parents[2] / 'Assets/PCX/Resources/Audio'
out.mkdir(parents=True, exist_ok=True)
rng = Random(4002)


def render(name, duration, level, synth, loop=False):
    n = round(rate * duration)
    noise = [rng.uniform(-1, 1) for _ in range(n)]
    samples = []
    for i, v in enumerate(noise):
        t = i / rate
        # Circular FIR taps keep loop boundaries statistically identical to the interior.
        soft = sum(noise[(i-k) % n] for k in range(8)) / 8
        edge = 1 if loop else min(1, t*900, (duration-t)*130)
        samples.append(edge*synth(t, v, soft))
    gain = 32767*level/max(map(abs, samples))
    with wave.open(str(out/(name+'.wav')), 'wb') as wav:
        wav.setparams((1, 2, rate, n, 'NONE', 'PCM'))
        wav.writeframes(struct.pack('<%dh' % n, *(round(x*gain) for x in samples)))


def tone(t, f):
    return sin(tau*t*f)


def click(t, f, noise):
    return 0 if t < 0 else min(1, t*1600)*exp(-t*79)*(noise+.6*tone(t,f)+.3*tone(t,f*2.7))


def beep(t, duration):
    return max(0, min(1, t*300, (duration-t)*170))*(tone(t,1050)+.17*tone(t,3150))


render('screw', .2, .54, lambda t,w,s: sum(click(t-j*.033, 1430+j*90, w) for j in range(5)))
render('slot_snap', .12, .62, lambda t,w,s: click(t, 1370, w)+1.4*click(t-.031, 654, w))
render('paste', .25, .32, lambda t,w,s: sin(tau*2*t)*(s+.21*tone(t,260-380*t)))
render('air_spray', .8, .35, lambda t,w,s: (.52*w+s)*(1+.065*tone(t,3.75)), True)
render('post_ok', .15, .31, lambda t,w,s: beep(t,.14))
render('post_err', .6, .32, lambda t,w,s: beep(t%.2,.116))
render('fan_hum', 1.2, .15, lambda t,w,s: .52*s+.28*tone(t,95)+.11*tone(t,190)+.06*tone(t,325), True)
render('ui_tap', .06, .3, lambda t,w,s: click(t,860,.29*s))
render('order_done', .4, .45, lambda t,w,s: min(1,t*120)*exp(-8*t)*(tone(t,660)+.78*tone(t,990)))
