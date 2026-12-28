from pathlib import Path
source=Path('tools/players.py').read_text().split('game = mount(options.game.resolve())')[0]
exec(compile(source,'tools/players.py','exec'))
fs=mount(options.game.resolve());clips=shared_library(fs)
print('THROWS',[(n,d.frame_count) for n,(d,f) in clips.items() if 'throw' in n or 'gren' in n and 'shoot' in n])
from SourceIO.library.models.mdl.v44.mdl_file import MdlV44
from SourceIO.library.utils import MemoryBuffer
for name in ['w_pist_elite']:
 path='models/weapons/'+name+'.mdl'
 mdl=MdlV44.from_buffer(MemoryBuffer(bytes(fs.read_file_bytes(path))))
 print('MODEL',name,'ATTACH',[(a.name,mdl.bones[a.parent_bone].name,tuple(a.pos)) for a in mdl.attachments])
 print('BONES',[(b.name,tuple(b.position)) for b in mdl.bones ])
