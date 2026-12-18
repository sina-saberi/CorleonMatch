"""Create an offline-only extractor variant; never replace the deployed binary.

Usage: python -B prepare_probe.py path/to/extractor.c scratch/probe.c
Build the result against the existing pinned demogobbler headers/library.
"""
import pathlib
import sys

source = pathlib.Path(sys.argv[1]).read_text()
replacements = [
    ('case svc_game_event:k=',
     'case svc_temp_entities:k="tempEntities";b=m->message_svc_temp_entities.data;break;\ncase svc_game_event:k='),
    ('if(m->mtype==svc_game_event_list)fprintf',
     'if(m->mtype==svc_temp_entities)fprintf(c->f,"\\\"entryCount\\\":%u,",m->message_svc_temp_entities.num_entries);if(m->mtype==svc_game_event_list)fprintf'),
]
for original, replacement in replacements:
    if source.count(original) != 1:
        raise ValueError('Extractor changed; review the probe insertion before proceeding')
    source = source.replace(original, replacement)
with pathlib.Path(sys.argv[2]).open('x') as output:
    output.write(source)
