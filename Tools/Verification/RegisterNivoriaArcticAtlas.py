import sys
from pathlib import Path
ROOT=Path('C:/Users/Kevin/EDRARH');sys.path.insert(0,str(ROOT/'Tools/Verification'))
from RegisterNivoriaEntranceAssets import record
record('nivoria/arctic-construction-atlas-20261207-v001','texture','generated',[('Assets/Game/Resources/Nivoria/EntranceExpansion/ArcticSurfaceAtlas.png','shipped'),('Docs/Phase10/EntranceExpansion_20261207/ArcticSurfacePrompt.txt','source')],['nivoria/entrance-runtime-kit-20261207-v001'],'One generated four-cell atlas: glacier ice, packed snow, frosted granite, deep ice. New closed glacier volumes replace rejected open ship-derived fragments. Existing Tripo hero models and vendor resources preserved; visual review pending.',{'prompt_file':'Docs/Phase10/EntranceExpansion_20261207/ArcticSurfacePrompt.txt'})
