import pathlib,subprocess,json,hashlib,sys,struct
def classify(code,d):
    if not isinstance(d,dict) or d.get('schemaVersion')!=1 or not isinstance(d.get('records'),list):return 'invalid'
    q=d.get('diagnostics',{})
    if not any(r.get('kind')=='header' for r in d['records']):return 'invalid'
    if q.get('propertyErrors')!=0 or q.get('parserError') is not None or q.get('stopSeen') is not True or code!=0:return 'partial'
    return 'clean'
def extract(exe,src,out):
    with src.open('rb') as f:header=f.read(1072)
    if len(header)!=1072 or header[:8]!=b'HL2DEMO\0':return {'status':'invalid','reason':'invalid header or magic'}
    if struct.unpack_from('<ii',header,8)!=(3,24):return {'status':'invalid','reason':'unsupported protocol'}
    if out.exists():out.unlink()
    try:
        p=subprocess.run([str(exe),str(src),'--output',str(out)],capture_output=True,timeout=120)
        code=p.returncode
    except subprocess.TimeoutExpired:
        return {'status':'timeout'}
    try:d=json.loads(out.read_text())
    except (OSError,ValueError):return {'status':'invalid','exitCode':code}
    return {'status':classify(code,d),'exitCode':code,'diagnostics':d.get('diagnostics'),'sha256':hashlib.sha256(out.read_bytes()).hexdigest()}
def main(root):
    work=root/'reliability';work.mkdir(exist_ok=True)
    inputs=['clean-combat.dem','combat-demo-snapshot.dem','economy/economy.dem','economy/objective-defuse.dem','economy/objective-explosion.dem','utility/utility.dem','weapons/weapon.dem']
    clean=(root/inputs[0]).read_bytes()
    for name,data in [('empty',b''),('bad-magic',b'BADDEMO!'+clean[8:]),('short-header',clean[:100]),('mid-file',clean[:len(clean)//2]),('missing-tail',clean[:-64])]:
        (work/(name+'.dem')).write_bytes(data)
        inputs.append('reliability/'+name+'.dem')
    results={}
    for i,name in enumerate(inputs):
        r=extract(root/'corleon-extractor',root/name,work/('result-'+str(i)+'.json'))
        results[name]=r;print(name,json.dumps(r),flush=True)
    repeat=extract(root/'corleon-extractor',root/inputs[0],work/'repeat-clean.json')
    assert repeat['sha256']==results[inputs[0]]['sha256']
    assert results[inputs[0]]['status']=='clean'
    assert all(results['reliability/'+n+'.dem']['status']!='clean' for n in ('empty','bad-magic','short-header','mid-file','missing-tail'))
    (work/'report.json').write_text(json.dumps(results,indent=2))
    print('PASS: deterministic clean extraction and five malformed input rejections',flush=True)
if __name__=='__main__':main(pathlib.Path(sys.argv[1]))
