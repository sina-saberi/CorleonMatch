import hashlib,json,pathlib,subprocess,sys,tempfile
exe=pathlib.Path(sys.argv[1]).resolve()
root=pathlib.Path(sys.argv[2]).resolve()
cases=["clean-combat.dem","combat-demo-snapshot.dem","economy/economy.dem","economy/objective-defuse.dem","economy/objective-explosion.dem","utility/utility.dem","weapons/weapon.dem","shadow-sentinel-9458377d/map-0/match.dem","shadow-sentinel-9458377d/map-1/match.dem","shadow-sentinel-9458377d/map-2/match.dem","finalization-smoke/match.dem"]
def run(src,out):
    r=subprocess.run([str(exe),str(src),"--output",str(out)],capture_output=True,timeout=120)
    if not out.exists():return (r.returncode,None,None)
    with out.open(encoding='utf-8') as f:d=json.load(f)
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
    # Modify only the server-name header field to exercise JSON string encoding.
    encoding_cases = [
        ("persian", "\u0633\u0644\u0627\u0645".encode(), "\u0633\u0644\u0627\u0645"),
        ("unicode", "\u00e9\u4e2d\U0001f600".encode(), "\u00e9\u4e2d\U0001f600"),
        ("escapes", b'A"\\\x01\x7f', 'A"\\\x01\x7f'),
        ("invalid", b'\xc0\xaf\xed\xa0\x80\xf4\x90\x80\x80\xe2\x82',
         '\xc0\xaf\xed\xa0\x80\xf4\x90\x80\x80\xe2\x82'),
        ("ascii", b"Plain server", "Plain server"),
    ]
    for name, raw, expected in encoding_cases:
        src = tmp / ("encoding-" + name + ".dem")
        src.write_bytes(clean[:16] + raw.ljust(260, b'\0') + clean[276:])
        code, d, _ = run(src, tmp / ("encoding-" + name + ".json"))
        assert code == 0 and d["captureIntegrity"] == "Complete", name
        assert next(r["server"] for r in d["records"] if r["kind"] == "header") == expected, name
        print("encoding", name, "PASS", flush=True)
    sentinel=tmp/"existing.json";sentinel.write_text("unchanged")
    r=subprocess.run([str(exe),str(root/cases[0]),"--output",str(sentinel)],capture_output=True)
    assert r.returncode!=0 and sentinel.read_text()=="unchanged"
print("PASS: native extractor regression",flush=True)