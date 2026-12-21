"""Valley Nocturne. Run after score.py with FluidSynth 2 and TimGM6mb installed."""
import ctypes as c, re
from pathlib import Path
import numpy as np
import soundfile as sf
lib=c.CDLL("libfluidsynth.so.3")
ptr=c.c_void_p
lib.new_fluid_settings.restype=lib.new_fluid_synth.restype=ptr
settings=ptr(lib.new_fluid_settings())
sr=24000
lib.fluid_settings_setnum(settings,b'synth.sample-rate',c.c_double(sr))
lib.fluid_settings_setint(settings,b'synth.chorus.active',0)
syn=ptr(lib.new_fluid_synth(settings))
assert lib.fluid_synth_sfload(syn,b'/usr/share/sounds/sf2/TimGM6mb.sf2',1)>0
out=Path('Assets/Resources/Voices')
song=re.search('song="([0-4]+)"',Path('Assets/Scripts/Core/Voices.cs').read_text())[1]
mel=[(60,62,64,67,69)[int(x)] for x in song]
assert len(mel)==48
# Am(add9), Fmaj7, C/E, E7sus, Dm9, G, Cmaj7, E7, Am, Em/G, Fmaj7-E7, Am
chords=[(33,52,57,60,64),(41,48,53,57,64),(40,48,55,60,64),(40,47,52,56,62),
 (38,45,53,57,60),(31,50,55,59,62),(36,48,55,59,64),(40,47,52,56,62),
 (33,52,57,60,64),(31,47,52,55,62),(41,48,53,57,60),(33,52,57,60,64)]
def render(layer,target,seconds=36):
    lib.fluid_synth_system_reset(syn)
    lib.fluid_synth_all_sounds_off(syn,-1)
    for channel,program in enumerate([0,42,73,41,48,46]):
        lib.fluid_synth_program_change(syn,channel,program)
    events=[]
    def play(ch,t,k,v,d):
        events.extend([(round(t*sr),v,ch,k),(round((t+d)*sr),0,ch,k)])
    if layer>=6:
        k=melody[layer-6]
        play(0,0,k+12,88,1.04)
        play(2,0,k,68,.69)
    else:
        for bar,(bass,*h) in enumerate(chords):
            t=bar*3
            strength=[0,-4,-2,1,5,6,8,3,9,1,-3,-7][bar]
            if layer==0:
                play(1,t,bass+12,59+strength,2.85)
                play(0,t,bass,71+strength,2.2)
                pattern=[0,1,2,3,2,1,2,1] if bar%2==0 else [1,2,3,2,1,0,1,2]
                for n,k in enumerate(pattern):
                    if bar==11 and n>=5:break
                    if bar==10 and n>=4:h=[47,52,56,62]
                    play(0,t+n*.375+.015,h[k],66+strength-n%4*4,.69)
                for n in [0,2]:
                    play(0,t+n*.75,mel[4*bar+n]+12,66+strength,1.24)
            if layer==1:
                for n in range(4):
                    if n==3 and bar%3==2:continue
                    play(2,t+n*.75,mel[4*bar+n]+12,71+strength-3*n,1.21 if n==2 and bar%3==2 else .705)
            if layer==2:
                play(3,t,h[2],61+strength,1.54)
                play(3,t+1.48,h[1],56+strength,1.43)
            if layer==3:
                for k in [h[0],h[3]]:play(4,t,k,61+strength,2.96)
            if layer==4:
                for n,k in enumerate([0,1,2,3,2,1]):
                    play(5,t+1.5+n*.24,h[k]+12,62+strength-3*n,.82)
    size=seconds*sr
    data=np.zeros((size+3*sr,2),np.float32)
    prev=0
    for pos,v,ch,k in sorted(events)+[(len(data),0,0,0)]:
        if pos>prev:
            p=ptr(data[prev:].ctypes.data)
            lib.fluid_synth_write_float(syn,pos-prev,p,0,2,p,1,2)
        if v:lib.fluid_synth_noteon(syn,ch,k,v)
        else:lib.fluid_synth_noteoff(syn,ch,k)
        prev=pos
    if layer<6:data[:3*sr]+=data[size:]
    else:data[size-sr:size]*=np.linspace(1,0,sr)[:,None]
    data=data[:size]
    rms=np.mean(data**2)**.5
    assert rms>0
    data*=min(target/rms,.42/np.max(abs(data)))
    sf.write(out/f's{layer}.ogg',data,sr)
melody=[60,62,64,67,69]
for i,v in enumerate([.066,.033,.025,.028,.019]):render(i,v)
for i in range(6,11):render(i,.054,2)
