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

# Four bars at 75 BPM. Wrap note tails across the loop boundary.
chords = [(41,57,60,64,67),(45,55,59,60,64),(38,53,57,60,64),(43,53,57,59,64)]
def radio(t, noise, soft):
    value = 0
    for bar, chord in enumerate(chords):
        for j, midi in enumerate(chord):
            age = (t-bar*3.2-j*.021) % 12.8
            f = 440*2**((midi-69)/12)
            value += (1.45 if not j else .57)*(1-exp(-age*24))*exp(-age*1.14)*(
                sin(tau*f*age+.19*sin(tau*f*2*age))+.17*sin(tau*f*2.003*age))
    kick = t % 1.6
    snare = (t-.8) % 1.6
    hat = (t-.043) % .4
    return (value+1.5*sin(tau*(51*kick-3*exp(-kick*22)))*exp(-kick*10)
            +soft*2.2*exp(-snare*17)+(noise-soft)*.18*exp(-hat*45))

render('garage_radio',12.8,.57,radio,True)


def cardboard(t, w, soft):
    # Tape separating in short fibres, then the flap folding back.
    rip = min(1, t*75)*max(0, 1-t/.18)*(.6+.4*tone(t, 58+205*t))
    flap = max(0, t-.132)
    return (rip*(.42*w+soft)+.45*click(t-.009, 570, soft)
            +min(1, flap*160)*exp(-flap*29)*(1.8*soft+.45*tone(flap, 156)))


render('box_open', .25, .58, cardboard)
render('cable_plug', .12, .68, lambda t,w,s:
       .52*click(t, 1360, w)+click(t-.017, 415, s+.25*w)
       +.49*exp(-max(0,t-.017)*49)*tone(max(0,t-.017), 205))

render('switch_click', .105, .61, lambda t,w,s:
       .65*click(t, 1860, w)+click(t-.014, 575, .75*w+s)
       +.38*exp(-max(0,t-.014)*64)*tone(max(0,t-.014), 272))

# Household effects use their own seed so selective rebuilds are identical.
rng.seed(6005)
render('kettle_boil',2.5,.36,lambda t,w,s:
       min(1,.12+t*.56)*(.35*w+s+.08*tone(t,460+t*40))*(1+.12*tone(t,4.2))
       +.18*max(0,tone(t,9+t*2))**8*tone(t,120+t*66)+click(t-2.43,640,w))
render('microwave_hum',3,.14,lambda t,w,s:
       .45*tone(t,100)+.19*tone(t,200)+.22*s+.05*tone(t,350))
render('microwave_ding',1.18,.38,lambda t,w,s:
       exp(-4.3*t)*(tone(t,1220)+.56*tone(t,1264)+.24*tone(t,3173))+.16*click(t,1100,w))
render('courier_bell',1.15,.42,lambda t,w,s:
       (tone(t,607)+.32*tone(t,1263))*exp(-5*t)+.64*(tone(t,454)+.16*s)*exp(-6*max(0,t-.26))*(t>.26))
render('sip',.53,.29,lambda t,w,s:
       sin(t*5.92)**2*(s+.14*tone(t,227-74*t))+.24*click(t-.42,158,s))
render('discard',.39,.42,lambda t,w,s:
       click(t,212,s)+.72*click(t-.09,347,w)+exp(-12*t)*(.32*s+.44*tone(t,88)))
