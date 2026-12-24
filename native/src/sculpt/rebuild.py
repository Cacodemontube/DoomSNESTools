"""Rebuild the embedded visual intro without an external ROM or archive."""
from pathlib import Path
import argparse,json,shutil,subprocess,tempfile
parser=argparse.ArgumentParser()
parser.add_argument('--ca65',default='ca65')
parser.add_argument('--ld65',default='ld65')
parser.add_argument('--check',action='store_true')
args=parser.parse_args()
native=Path(__file__).resolve().parent
root=native.parents[2]
assets=root/'editor/DoomSNESed/assets'
art=(assets/'sculpt-art.bin').read_bytes()
assert len(art)==3770
with tempfile.TemporaryDirectory(prefix='doomsnestools-sculpt-') as name:
    work=Path(name)
    for file in ['sculpt.s','sculpt.cfg']:shutil.copy2(native/file,work/file)
    for file,data in [('SCULPT.DEF',art[:3363]),('SCULPT.MAP',art[3363:3642]),('SCULPT.RGB',art[3642:])]:
        (work/file).write_bytes(data)
    subprocess.run([args.ca65,'sculpt.s','-o','sculpt.o'],cwd=work,check=True)
    subprocess.run([args.ld65,'-C','sculpt.cfg','sculpt.o','-Ln','sculpt.labels'],cwd=work,check=True)
    labels={}
    for line in (work/'sculpt.labels').read_text().splitlines():
        parts=line.split()
        if len(parts)==3:labels[parts[2].lstrip('.')]=int(parts[1],16)
    fixes=[]
    for row in json.loads((native/'relocations.json').read_text()):
        address=labels[row['target']]
        fixes.append(dict(kind=row['kind'],offset=5 if row['site']=='EntrySecondCall' else labels[row['site']]-0x5f8000+1,targetSection='art' if address<0x5f0000 else 'code',targetOffset=address-(0x5e8000 if address<0x5f0000 else 0x5f8000)))
    assert len(fixes)==102
    code=(work/'sculpt-code.bin').read_bytes()
    rebuilt_art=(work/'sculpt-art.bin').read_bytes()
    assert len(code)==1788 and len(rebuilt_art)==3770
    relocation_json=(json.dumps(dict(relocations=fixes),separators=(',',':'))+'\n').encode('utf-8')
    for file,data in [('sculpt-code.bin',code),('sculpt-art.bin',rebuilt_art),('sculpt-relocations.json',relocation_json)]:
        target=assets/file
        if args.check:
            if file.endswith('.json'):assert json.loads(target.read_text())==json.loads(data),file+' differs'
            else:assert target.read_bytes()==data,file+' differs'
        else:target.write_bytes(data)
print('PASS: independent ca65 source rebuild matches embedded Sculptured code, artwork and 102 relocations' if args.check else 'Rebuilt embedded Sculptured intro data')
