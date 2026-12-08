import json,re,collections,pathlib
p=pathlib.Path(__file__).parent
s=(p/'four-round.html').read_text(encoding='utf-8')
tables={}
for m in re.finditer(r'^\s*const ([A-Z_]+) = (.*);\s*$',s,re.M):
    try: tables[m[1]]=json.loads(m[2])
    except ValueError: pass
print('TABLES',[(k,len(v) if isinstance(v,(dict,list,str)) else v) for k,v in tables.items()])
print('META',tables.get('META'))
print('PLAYERS',json.dumps(tables.get('ENTITY_NAMES'),ensure_ascii=True))
events=tables.get('EVENTS',[])
print('EVENTS',json.dumps(events,ensure_ascii=True))
for k in ['ENTITY_TRACKS','ENTITY_YAWS','ENTITY_LIFE_STATES','ENTITY_OBSERVER','ENTITY_WEAPONS']:
    print(k,[(i,len(v),v[:1],v[-1:]) for i,v in tables.get(k,{}).items()])
print('WEAPON_CLASSES',tables.get('WEAPON_CLASSES'))
print('USER_COMMANDS',len(json.loads((p/'commands.json').read_text())))
(p/'observed-tables.json').write_text(json.dumps(tables,indent=2),encoding='utf-8')
