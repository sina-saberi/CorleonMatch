import hashlib,json,pathlib,subprocess,sys,tempfile
exe=pathlib.Path(sys.argv[1]).resolve()
root=pathlib.Path(sys.argv[2]).resolve()
cases=["clean-combat.dem","combat-demo-snapshot.dem","economy/economy.dem","economy/objective-defuse.dem","economy/objective-explosion.dem","utility/utility.dem","weapons/weapon.dem","shadow-sentinel-9458377d/map-0/match.dem","shadow-sentinel-9458377d/map-1/match.dem","shadow-sentinel-9458377d/map-2/match.dem","finalization-smoke/match.dem"]
def run(src,out):
    r=subprocess.run([str(exe),str(src),"--output",str(out)],capture_output=True,timeout=120)
    if not out.exists():return (r.returncode,None,None)
    with out.open() as f:d=json.load(f)
    assert d["schemaVersion"]==1 and d["extractorVersion"]=="1.0.0"
    q=d["diagnostics"]
    assert sum(x["kind"]=="gameEvent" for x in d["records"])==q["gameEvents"]
    assert sum(x["kind"]=="entityUpdate" for x in d["records"])==q["entityUpdates"]
    assert (d["captureIntegrity"]=="Complete")== (r.returncode==0 and q["stopSeen"] and not q["propertyErrors"] and q["parserError"] is None)
    return r.returncode,d,hashlib.sha256(out.read_bytes()).hexdigest()
with tempfile.TemporaryDirectory() as temp:
    tmp=pathlib.Path(temp)
    hashes={}
    for i,name in enumerate(cases):
        code,d,h=run(root/name,tmp/f"{i}.json")
        assert d is not None,name
        identities=sum(x["kind"]=="identitySnapshot" for x in d["records"])
        print(name,code,d["captureIntegrity"],d["diagnostics"]["gameEvents"],"identity snapshots",identities,flush=True)
        if name.startswith("shadow-sentinel") or name.startswith("finalization-smoke") or name=="clean-combat.dem":
            assert code==0 and identities>0,name
        hashes[name]=h
    assert run(root/cases[0],tmp/"repeat.json")[2]==hashes[cases[0]]
    clean=(root/cases[0]).read_bytes()
    for name,data in [("empty",b""),("wrong-magic",b"BADDEMO!"+clean[8:]),("short",clean[:100]),("protocol",clean[:8]+b"\x04\x00\x00\x00"+clean[12:]),("mid",clean[:len(clean)//2]),("tail",clean[:-64])]:
        src=tmp/(name+".dem");src.write_bytes(data)
        code,d,h=run(src,tmp/(name+".json"))
        assert code!=0 and (d is None or d["captureIntegrity"]=="Partial"),name
        print(name,"rejected or partial",code,flush=True)
    sentinel=tmp/"existing.json";sentinel.write_text("unchanged")
    r=subprocess.run([str(exe),str(root/cases[0]),"--output",str(sentinel)],capture_output=True)
    assert r.returncode!=0 and sentinel.read_text()=="unchanged"
print("PASS: native extractor regression",flush=True)