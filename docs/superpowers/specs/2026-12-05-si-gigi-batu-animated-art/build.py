# Rebuilds the approved mock: python3 build.py out.html (reads the game's chars sheet, so a later chars.js port changes nothing here: the new poses are drawn by cast-new.js)
import base64,json,sys,pathlib
d=str(pathlib.Path(__file__).resolve().parent)+'/'
repo=str(pathlib.Path(__file__).resolve().parents[4])+'/'
s=open(d+'mock.src.html').read()
u=lambda p:'data:image/png;base64,'+base64.b64encode(open(p,'rb').read()).decode()
s=s.replace('/*FONT*/',open(d+'font.css').read()).replace('/*ART*/',open(d+'art.js').read()).replace('/*CAST_NEW*/',open(d+'cast-new.js').read()).replace('/*CAST_V5_REF*/',open(d+'cast-v5-ref.js').read())
for k,p in [
  ('%BG_STORM%',d+'bg-storm.png'),
  ('%BG_CALM%',d+'bg-calm.png'),
  ('%PROPS%',d+'props.png'),
  ('%BG_STORM_NC%',d+'bg-storm-nocast.png'),
  ('%BG_CALM_NC%',d+'bg-calm-nocast.png'),
  ('%PROPS_NC%',d+'props-nocast.png'),
  ('%FLOAT%',d+'float_merahputih.png'),
  ('%HOOK%',d+'hook_small.png'),
  ('%TOOTH%',d+'gigi_tooth.png'),
  ('%CHAR_COURIER%',repo+'game/Assets/Resources/Art/chars/courier.png'),
  ('%CHAR_ARLO%',repo+'game/Assets/Resources/Art/chars/arlo.png'),
]:
  s=s.replace(k,u(p))
cj=json.load(open(repo+'game/Assets/Resources/Art/chars/chars.json'))
cast={'cell':cj['cell'],'feet':cj['feet'],'chars':{'courier':cj['chars']['courier'],'arlo':cj['chars']['arlo']}}
s=s.replace('/*CHARS_JSON*/',json.dumps(cast,separators=(',',':')))
open(sys.argv[1],'w').write(s); print(len(s))
