import re,base64,json,pathlib
P=pathlib.Path
s=P('Assets/Scripts/Core/Voices.cs').read_text().split('// Shared')[1].split('\n',1)[1].rsplit('}',2)[0]
s=s.replace('(int)(i/3.0)','Math.floor(i/3)').replace('(int)song[i]-48','Number(song[i])').replace('(int)played','Math.floor(played)').replace('(int)age','Math.floor(age)').replace('(int)((p+30)/460)','Math.floor((p+30)/460)')
s=s.replace('(int)(a/400.0)','Math.floor(a/400)')
T=r'(?:int|double|string|bool|void)'
s=re.sub(r'\b'+T+r' (\w+)\(([^)]*)\)\{',lambda m:'function '+m[1]+'('+re.sub(T+r' ','',m[2])+'){',s)
s=re.sub(T+r'\[\] (\w+)=\{([\s\S]*?)\};',r'let \1=[\2];',s)
s=re.sub(r'new '+T+r'\[(\d+)\]',r'Array(\1).fill(0)',s)
s=re.sub(r'\b'+T+r'(?:\[\])? ', 'let ',s)
P('Build').mkdir(exist_ok=True)
P('Build/logic.js').write_text(s)
def data(f,m):return 'data:'+m+';base64,'+base64.b64encode(f.read_bytes()).decode()
a=P('Assets/Resources/Voices')
for i,n in enumerate(['03_Cat','01_Sanc','02_Chime','03_Moon','01_Sanc','02_Sil','04_Boss','05_Harm','Samurai','Lynx','Wolf','Ferret','Boar','Shogun']):
 d='Characters' if i>=8 else 'Backdrops' if i in (1,2,3) else 'Story'
 f=next(f for f in P('Assets/Textures',d).glob('*_'+n+'*') if f.suffix in ['.jpg','.png'])
 (a/f'p{i}.bytes').write_bytes(f.read_bytes())
imgs=[data(a/f'p{i}.bytes','image/png' if i>=8 else 'image/jpeg') for i in range(14)]
audio=[data(a/f's{i}.ogg','audio/ogg') for i in range(16)]
html=P('Tools/page.html').read_text().replace('/*GAME*/',s).replace('/*ART*/',json.dumps(imgs)).replace('/*AUDIO*/',json.dumps(audio))
P('Build/Arpeggio.html').write_text(html)
