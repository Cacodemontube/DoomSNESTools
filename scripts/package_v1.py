"""Create release archives from explicitly enumerated binaries. Python 3.10+.

This script neither touches the working installation nor publishes anything.
Run with fresh staging and output directories. See release/BUILD.md.
"""
import argparse
import hashlib
import json
from pathlib import Path
import plistlib
import re
import shutil
import stat
import struct
import subprocess
import sys
import tarfile
import zipfile
import zlib

sys.path.insert(0, str(Path(__file__).resolve().parent))
import render_manual

ROOT = Path(__file__).resolve().parents[1]
HERE = ROOT / 'scripts/release'
EDITOR = ROOT / 'editor/DoomSNESed'
VERSION = 'V1.0'
TOOLS = ('DoomSNESconv', 'DoomSNESed')
TARGETS = {
    'win64': 'Windows-x64',
    'win32': 'Windows-x86',
    'arm64': 'macOS-Apple-Silicon-arm64',
    'intel': 'macOS-Intel-x64',
    'linux': 'Linux-x64',
}
DATA = ('AudioEffects', 'FloorList', 'objects', 'PcActions', 'sections', 'SpriteNames', 'TextureList')
NOTICES = ('7.css.txt', '98.css.txt', 'DoomFX-GPL-3.0.txt', 'Geometry-GPL-3.0.txt',
           'SNESRecomp-PolyForm-Noncommercial.txt', 'SNESRecomp-THIRD-PARTY-ATTRIBUTION.md', 'XP.css.txt')
DESKTOP = """Pick Classic green, Light (black on white) or Dark (white on black).
Windows Media Player Visualizer adds an animated header with RGB controls. The portable editions use
standard desktop window borders. The movement preview opens in a separate
window. Keep your ROMs, projects and output files outside the installation.
"""
LINUX = """Extract the archive completely and open DoomSNESconv or DoomSNESed.
In a terminal, run ./DoomSNESconv or ./DoomSNESed from this directory.
Use a 64-bit x86 desktop with X11 or XWayland. The user interface runs
under Mono. The native tools, audio renderer and PreviewEngine are included.

For Debian 12 and compatible systems, install these packages first.

sudo apt install mono-runtime libmonosgen-2.0-1 libgdiplus fonts-dejavu-core
sudo apt install libmono-system-windows-forms4.0-cil libmono-i18n-west4.0-cil
sudo apt install libmono-system-web-extensions4.0-cil
sudo apt install libmono-system-io-compression-filesystem4.0-cil
sudo apt install libx11-6 libxrender1 libxext6 libxi6 libxfixes3 libxrandr2
sudo apt install libgl1 libxinerama1 libxcursor1 libxss1 libasound2

For source MIDI playback, install libfluidsynth3 and timgm6mb-soundfont.
To choose a different GM SoundFont, set DOOMSNESTOOLS_SF2 to its full path.
Install libmp3lame0 for MP3 export. WAV export and SPC rendering work
without either optional package. Use your distribution's equivalent
packages if the names differ. The SDL3 audio backend uses ALSA.
"""
MAC = """Open DoomSNESconv.app to convert levels and edit assets. Open
DoomSNESed.app to edit maps. Keep the two applications intact.
Use macOS 11 or later with the {cpu} versions of Mono and MacPorts.
The apps use XQuartz for the window system. Install MacPorts in /opt/local.

1. Install XQuartz from https://www.xquartz.org/ and sign out and back in.
2. Install MacPorts from https://www.macports.org/install.php.
3. In Terminal, run the following commands.

sudo port install mono xorg-libXinerama xorg-libXcursor xorg-libXext
sudo port install libgdiplus +x11

Use an X11-enabled build of libgdiplus. Check with port installed libgdiplus.
MP3 export also needs the optional lame port. WAV export works without it.
The source MIDI player uses the macOS system synthesizer.

These cross-compiled apps have local ad hoc signatures. They have not been
notarized by Apple. Your Mac may prevent them from opening. This build
still needs on-device verification. Keep macOS security protections enabled.
"""
WIN = """Extract the complete ZIP before running DoomSNESconv.exe or DoomSNESed.exe.
Use Windows 10 or later with .NET Framework 4.8 or newer. Keep the application files
and subdirectories together. Windows N editions may need the Media Feature
Pack for MP3 export. WAV export does not require the pack.
"""


def checksum(data):
    return hashlib.sha256(data).hexdigest()


def write(path, data):
    path.parent.mkdir(parents=True, exist_ok=True)
    if isinstance(data, str):
        path.write_text(data, encoding='utf-8', newline='\n')
    else:
        path.write_bytes(data)


def copy(src, dest):
    if not src.is_file() or src.is_symlink() or src.stat().st_size == 0:
        raise ValueError(f'Missing or invalid input {src}')
    write(dest, src.read_bytes())


def list_files(folder):
    return {f.relative_to(folder).as_posix(): f for f in sorted(folder.rglob('*')) if f.is_file()}


def label(key):
    return {'win64': 'Windows x64', 'win32': 'Windows x86 (32-bit)',
            'arm64': 'macOS Apple Silicon (arm64)', 'intel': 'macOS Intel (x64)',
            'linux': 'Linux x64'}[key]


def guide(key, folder):
    windows = key.startswith('win')
    is_mac = key in ('intel', 'arm64')
    title = 'DoomSNESTools ' + VERSION + ' for ' + label(key)
    install = WIN if windows else (MAC.format(cpu='Apple Silicon' if key == 'arm64' else 'Intel') if is_mac else LINUX)
    if not windows:
        install += '\n' + DESKTOP
    start = ('Supply your own 1995 Doom SNES USA ROM. Keep the original unchanged.\n'
             'Save a shared .sntproj before experimenting. Boot each new ROM from the\n'
             'start when testing changes. Old save states can retain earlier code.\n')
    end = ('Read DoomSNESTools-Manual.html, .pdf or .md for the full guide.\n'
           'Start PreviewEngine from the tools. See PREVIEW-README.txt.\n')
    write(folder/'START-HERE.txt', '\n\n'.join([title, install.strip(), start.strip(),
          (HERE/'start.txt').read_text(encoding='utf-8').strip(), end]))
    write(folder/'TOOLS-VERSION.txt', title+'\nDoomSNESconv V1.0 and DoomSNESed V1.0\n')
    copy(HERE/'preview.txt',folder/'PREVIEW-README.txt')
    manual = (ROOT/'docs/DoomSNESTools-Manual.md').read_text(encoding='utf-8-sig')
    manual = manual.replace('V1.0 for Windows x64','V1.0 for '+label(key))
    manual = re.sub(r'### Rollback for the visualizer and engine expansion.*?(?=### Compact PreviewEngine)', '', manual, flags=re.S)
    manual = re.sub(r'### PAL source inventory .*?(?=### Compact PreviewEngine)',
                    '### Region support\n\n'
                    'Use a 1995 Doom SNES USA ROM. V1.0 does not convert it to PAL. '
                    'Changing the region byte alone leaves timing, menu sequencing and '
                    'audio behavior unchanged. The original PAL build also changes memory '
                    'layout and gameplay timing.\n\n', manual, flags=re.S)
    manual = manual.replace('- [Documentation on GitHub](#documentation-on-github)\n','')
    manual = re.sub(r'## Documentation on GitHub.*?(?=## Troubleshooting)', '', manual, flags=re.S)
    manual = re.sub(r"^This manual documents the current candidate.*$", '', manual, flags=re.M)
    manual = re.sub(r'^Extract the entire Windows x64 bundle.*$', install.strip(), manual, flags=re.M)
    if not windows:
        manual = re.sub(r'\*\*Windows Media Player Visualizer\*\*.*?(?=### Native source-based authoring tools)',
                        'The visualizer animates the header. Pick the RGB color in the theme chooser. '
                        'The map canvas and working panels stay still.\n\n', manual, flags=re.S)
        command = './DoomSNESconv.app/Contents/MacOS/DoomSNESconv' if is_mac else './DoomSNESconv'
        manual = manual.replace('DoomSNESconv.exe', command).replace('DoomSNESed.exe', 'DoomSNESed')
        manual = manual.replace('Keep the preview-runtime folder with both applications.', 'Leave the included runtime in its original location.')
    render_manual.SOURCE = folder/'DoomSNESTools-Manual.md'
    render_manual.OUT = folder
    write(render_manual.SOURCE,manual.strip()+'\n')
    rows=render_manual.paragraphs()
    render_manual.pdf(rows)
    render_manual.website(rows)
    website=folder/'index.html'
    html=website.read_text(encoding='utf-8')
    html=html.replace('<a href="DoomSNESTools-Manual.docx">Word</a>','')
    write(folder/'DoomSNESTools-Manual.html',html)
    website.unlink()


def install_data(folder):
    for name in DATA:
        copy(EDITOR/(name+'.txt'),folder/'editor-data'/(name+'.txt'))
    copy(ROOT/'native/third_party/zdbsp/COPYING', folder/'tools/ZDBSP-COPYING.txt')
    copy(ROOT/'native/third_party/zdbsp/UPSTREAM.json',folder/'tools/ZDBSP-UPSTREAM.json')
    copy(ROOT/'licenses/SNESRecomp-PolyForm-Noncommercial.txt',folder/'preview-runtime/LICENSE.txt')


def licenses(opts, key, folder):
    copy(ROOT/'LICENSE', folder/'LICENSE')
    notice = (EDITOR/'NOTICE.txt').read_text(encoding='utf-8-sig')
    for name in NOTICES:
        copy(ROOT/'licenses'/name, folder/'licenses'/name)
    copy(opts.sdl/'LICENSE.txt', folder/'licenses/SDL3.txt')
    if key=='win32':
        copy(opts.llvm/'LICENSE.TXT', folder/'licenses/LLVM-MinGW.txt')
    if not key.startswith('win'):
        copy(opts.zig/'LICENSE',folder/'licenses/Zig.txt')
        for component in ('libcxx','libcxxabi','libunwind'):
            copy(opts.zig/'lib'/component/'LICENSE.TXT',folder/'licenses'/(component+'.txt'))
        notice += ('\nThe portable desktop host loads the installed Mono and X11 libraries.\n'
                   'It uses SDL3 for preview and sample playback. The Linux build uses\n'
                   'an optional system FluidSynth installation for MIDI audition. MP3\n'
                   'export uses the optional system LAME library. No General MIDI sound\n'
                   'bank is included. The macOS SDL3 library has a single architecture\n'
                   'and an adjusted installation path for use within the app bundle.\n')
    write(folder/'NOTICE.txt',notice)

def be32(n):
    return struct.pack('>I',n)


def png_chunk(tag, body):
    return be32(len(body))+tag+body+be32(zlib.crc32(tag+body))


def icons(ico):
    """Wrap the existing release icon's 32-bit DIB entries as PNG for ICNS."""
    raw=ico.read_bytes()
    chunks={}
    for i in range(struct.unpack_from('<H',raw,4)[0]):
        w,h,_,_,_,bits,size,offset=struct.unpack_from('<4BHHII',raw,6+16*i)
        w,h=w or 256,h or 256
        if w!=h or w not in (16,32,64,128,256): continue
        if bits!=32 or raw[offset:offset+4]!=b'(\0\0\0' or size<40+4*w*h:
            raise ValueError(f'Unsupported ICO format in {ico}')
        rgba=bytearray()
        for row in reversed(range(h)):
            start=offset+40+row*w*4
            dib=raw[start:start+4*w]
            pixels=bytearray(dib)
            pixels[0::4],pixels[2::4]=dib[2::4],dib[0::4]
            rgba+=b'\0'+pixels
        header=struct.pack('>2I5B',w,h,8,6,0,0,0)
        chunks[w]=b'\x89PNG\r\n\x1a\n'+png_chunk(b'IHDR',header)+png_chunk(b'IDAT',zlib.compress(rgba))+png_chunk(b'IEND',b'')
    data=b''
    for code,dim in [(b'icp4',16),(b'icp5',32),(b'icp6',64),(b'ic07',128),(b'ic08',256),
                     (b'ic11',32),(b'ic12',64),(b'ic13',256)]:
        data+=code+be32(8+len(chunks[dim]))+chunks[dim]
    return b'icns'+be32(8+len(data))+data,chunks[256]


def install_macho(src,dest,key):
    """Use a flat embedded dylib. Only change the SDL install name in Mach-O
    load commands, then let rcodesign rebuild every code signature."""
    data=bytearray(src.read_bytes())
    cpu=0x100000c if key=='arm64' else 0x1000007
    if struct.unpack_from('<II',data)!=(0xfeedfacf,cpu):
        raise ValueError('Wrong architecture '+str(src))
    off=32
    for _ in range(struct.unpack_from('<I',data,16)[0]):
        cmd,size=struct.unpack_from('<II',data,off)
        if cmd in (12,13):
            pos=off+struct.unpack_from('<I',data,off+8)[0]
            text=data[pos:data.index(0,pos)]
            if text==b'@rpath/SDL3.framework/Versions/A/SDL3':
                data[pos:pos+len(text)]=b'@rpath/libSDL3.dylib'.ljust(len(text),b'\0')
        off+=size
    write(dest,data)


def mac_app(opts, key, folder, app):
    native=opts.inputs/key
    bundle=folder/(app+'.app')
    contents=bundle/'Contents'
    res=contents/'Resources'
    info=dict(CFBundleName=app,CFBundleDisplayName=app,CFBundleExecutable=app,
              CFBundleIdentifier='org.doomsnestools.'+app.lower(),CFBundlePackageType='APPL',
              CFBundleInfoDictionaryVersion='6.0',CFBundleDevelopmentRegion='en',CFBundleVersion='1.0.0',
              CFBundleShortVersionString='1.0',CFBundleIconFile=app+'.icns',LSMinimumSystemVersion='11.0',
              LSApplicationCategoryType='public.app-category.developer-tools',NSHighResolutionCapable=True)
    write(contents/'Info.plist',plistlib.dumps(info))
    write(res/(app+'.icns'),icons(opts.icons/(app+'.ico'))[0])
    install_data(res)
    # The converter starts the editor inside its own bundle for an edit/return
    # session. It also works if the user moved just this app to Applications.
    for name in (TOOLS if app==TOOLS[0] else (app,)):
        install_macho(native/name,contents/'MacOS'/name,key)
        copy(opts.inputs/'managed'/(name+'.exe'),res/(name+'.exe'))
    for name in ['tools/zdbsp','preview-runtime/PreviewEngine']:
        install_macho(native/name,res/name,key)
    for name in ('libDoomSNESAudio.dylib','libDoomSNESMedia.dylib'):
        install_macho(native/name,contents/'Frameworks'/name,key)
    install_macho(native/'SDL3.framework/Versions/A/SDL3',contents/'Frameworks/libSDL3.dylib',key)
    def sign(path):
        subprocess.run([opts.signer,'sign',path],check=True)
    # Sign helper executables in Resources explicitly. Signing the bundle
    # then seals these exact bytes with the rest of the resources.
    for name in ['tools/zdbsp','preview-runtime/PreviewEngine']:
        sign(res/name)
    sign(bundle)


def install(opts, key, folder):
    if folder.exists():
        raise FileExistsError(folder)
    folder.mkdir(parents=True)
    native=opts.inputs/key
    licenses(opts,key,folder)
    guide(key,folder)
    if key.startswith('win'):
        install_data(folder)
        for name in ['DoomSNESAero.dll','DoomSNESAudio.dll','DoomSNESMp3.dll',
                     'DoomSNESconv.exe','DoomSNESed.exe','preview-runtime/PreviewEngine.exe',
                     'preview-runtime/DoomSNESAudio.dll','tools/zdbsp.exe']:
            copy(native/name,folder/name)
    elif key=='linux':
        lib=folder/'libexec'
        install_data(lib)
        for name in TOOLS:
            copy(native/name,folder/name)
            copy(opts.inputs/'managed'/(name+'.exe'),lib/(name+'.exe'))
            write(folder/'icons'/(name+'.png'),icons(opts.icons/(name+'.ico'))[1])
        for name in ['libDoomSNESAudio.so','libDoomSNESMedia.so','libSDL3.so.0',
                     'preview-runtime/PreviewEngine','tools/zdbsp']:
            copy(native/name,lib/name)
    else:
        for app in TOOLS:
            mac_app(opts,key,folder,app)

def validate_macho(file, data):
    """Check ad hoc CodeDirectory hashes and bundle seals off-device.
    This structural check cannot replace running codesign/Gatekeeper on macOS.
    An ad hoc signature has no certificate or CMS signature to verify.
    """
    contents = next(d for d in file.parents if d.name == 'Contents')
    rel=file.relative_to(contents).as_posix()
    main='MacOS/'+plistlib.loads((contents/'Info.plist').read_bytes())['CFBundleExecutable']
    resources=(contents/'_CodeSignature/CodeResources').read_bytes()
    off=32
    blobs={}
    for _ in range(struct.unpack_from('<I',data,16)[0]):
        command,size=struct.unpack_from('<II',data,off)
        if command==0x1d:
            start,total=struct.unpack_from('<II',data,off+8)
            superblob=data[start:start+total]
            magic,length,count=struct.unpack_from('>3I',superblob)
            if magic!=0xfade0cc0 or length>len(superblob):
                raise ValueError(f'Bad embedded signature in {file}')
            for i in range(count):
                slot,pos=struct.unpack_from('>2I',superblob,12+8*i)
                length=struct.unpack_from('>I',superblob,pos+4)[0]
                blobs[slot]=superblob[pos:pos+length]
        off+=size
    cd=blobs[0]
    magic,length,version,flags,offset,identifier,special,pages,limit,width,algorithm,platform,shift=struct.unpack_from('>9I4B',cd)
    if magic!=0xfade0c02 or flags&2==0 or (width,algorithm)!=(32,2) or limit!=start or shift not in (12,14):
        raise ValueError(f'Unexpected ad hoc signature type in {file}')
    stride=1<<shift
    if (limit+stride-1)//stride!=pages or offset+width*pages>len(cd):
        raise ValueError(f'Bad code slot count in {file}')
    for i in range(pages):
        block=data[i*stride:min(limit,(i+1)*stride)]
        if cd[offset+i*width:offset+(i+1)*width]!=hashlib.sha256(block).digest():
            raise ValueError(f'Code page {i} mismatch in {file}')
    if rel==main:
        if special<3: raise ValueError(f'Unsealed bundle {file}')
        blobs[1]=(contents/'Info.plist').read_bytes()
        blobs[3]=resources
    else:
        seal=plistlib.loads(resources)['files2'][rel]
        if 'cdhash' in seal and hashlib.sha256(cd).digest()[:20]!=seal['cdhash']:
            raise ValueError(f'Code directory seal mismatch in {rel}')
    for i in range(1,special+1):
        digest=hashlib.sha256(blobs[i]).digest() if i in blobs else bytes(width)
        if cd[offset-i*width:offset-(i-1)*width]!=digest:
            raise ValueError(f'Bundle signature slot {i} mismatch in {file}')


def validate(key, files):
    """Validate embedded machine types, managed PE flags and app resources."""
    windows=key.startswith('win')
    for name,p in files.items():
        data=p.read_bytes()
        if p.suffix.lower() in {'.doc','.docx','.docm','.wad','.sfc','.smc','.zip','.sntproj','.dse','.sned',
                                '.spc','.mid','.mus','.rmi','.cs','.ps1','.rsp','.o','.obj','.pdb','.log'}:
            raise ValueError(f'Unexpected file {name}')
        if not data:
            raise ValueError(f'Empty file {name}')
        if p.suffix.lower() in {'.md','.html','.txt','.json'}:
            if re.search(rb'\.docx?\b|ArchiveBKUP|[A-Za-z]:[\\/]projects[\\/]',data,re.I):
                raise ValueError(f'Development-only reference in {name}')
        if data.startswith((b'MZ', b'\x7fELF', b'\xcf\xfa\xed\xfe')):
            lower=data.lower()
            for value in ('c:\\projects\\','c:/projects/','c:\\users\\','c:/users/'):
                if value.encode() in lower or value.encode('utf-16le') in lower:
                    raise ValueError(f'Local build path in {name}')
        if data.startswith(b'MZ'):
            nt=struct.unpack_from('<I',data,60)[0]
            hdr=struct.unpack_from('<4sH',data,nt)
            if hdr!=(b'PE\0\0',0x8664 if key=='win64' else 0x14c):
                raise ValueError(f'Incorrect PE machine {name}')
            managed=p.stem in TOOLS
            if managed:
                if b'DoomSNESTools.LineTextScene' in data:
                    raise ValueError(f'Raw preview WAD embedded in {name}')
                opt=nt+24
                dirs=opt+(112 if key=='win64' else 96)
                cli=struct.unpack_from('<I',data,dirs+14*8)[0]
                sec=opt+struct.unpack_from('<H',data,nt+20)[0]
                flags=None
                for _ in range(struct.unpack_from('<H',data,nt+6)[0]):
                    vs,va,size,ptr=struct.unpack_from('<IIII',data,sec+8)
                    if va<=cli<va+size: flags=struct.unpack_from('<I',data,ptr+(cli-va)+16)[0]
                    sec+=40
                if flags is None or not(flags&1) or bool(flags&2)!=(key=='win32') or (flags & 0x20000):
                    raise ValueError(f'Incorrect CLR architecture {name}')
                if 'V1.0'.encode('utf-16le') not in data: raise ValueError(f'Version missing {name}')
            elif not windows: raise ValueError(f'Windows helper in {name}')
        elif data.startswith(b'\x7fELF'):
            if key!='linux' or data[4:6]!=b'\2\1' or struct.unpack_from('<H',data,18)[0]!=62:
                raise ValueError(f'Wrong ELF type {name}')
        elif data[:4]==b'\xcf\xfa\xed\xfe':
            if key not in ('arm64','intel') or struct.unpack_from('<I',data,4)[0]!=(0x100000c if key=='arm64' else 0x1000007):
                raise ValueError(f'Wrong Mach-O {name}')
            if b'@rpath/SDL3.framework/' in data: raise ValueError(f'Unresolved SDL3 path in {name}')
            validate_macho(p,data)
        elif p.name=='CodeResources':
            contents=p.parents[1]
            info=plistlib.loads(data)
            hashes=info['files2']
            for rel, item in hashes.items():
                if '\\' in rel or '..' in Path(rel).parts or not (contents/rel).is_file():
                    raise ValueError(f'Non-portable CodeResources entry {rel}')
                if 'hash2' in item and item['hash2']!=hashlib.sha256((contents/rel).read_bytes()).digest():
                    raise ValueError(f'Stale macOS signature entry {rel}')
            for res in list_files(contents/'Resources'):
                if 'Resources/'+res not in hashes: raise ValueError(f'Unsealed macOS resource {res}')
        elif p.suffix.lower() in ('.exe','.dll','.so','.dylib') or p.name in (*TOOLS,'zdbsp','PreviewEngine'):
            raise ValueError(f'Bad binary header {name}')


def manifests(folder):
    result=[]
    for name,p in sorted(list_files(folder).items()):
        result.append({'Path':name,'Bytes':p.stat().st_size,'SHA256':checksum(p.read_bytes()).upper()})
    write(folder/'BUILD-HASHES.json',json.dumps(result,indent=2)+'\n')
    write(folder/'SHA256SUMS.txt',''.join(checksum(p.read_bytes())+'  '+name+'\n' for name,p in sorted(list_files(folder).items())))


def mode(path):
    with path.open('rb') as f:header=f.read(4)
    return 0o755 if header in (b'\xcf\xfa\xed\xfe',b'\x7fELF') else 0o644


def pack(key, folder, out):
    files=list_files(folder)
    name=folder.name+('.tar.gz' if key=='linux' else '.zip')
    target=out/name
    if target.exists(): raise FileExistsError(target)
    root=folder.name+'/'
    if key=='linux':
        with tarfile.open(target,'x:gz',compresslevel=9,format=tarfile.PAX_FORMAT) as tar:
            for rel,p in sorted(files.items()):
                entry=tar.gettarinfo(str(p),arcname=root+rel)
                entry.mode=mode(p)
                entry.uid=entry.gid=0
                entry.uname=entry.gname=''
                with p.open('rb') as f:tar.addfile(entry,f)
        with tarfile.open(target,'r:gz') as tar:
            members=tar.getmembers()
            if len(members)!=len(files):raise ValueError('Bad Linux member count')
            for rel,p in files.items():
                m=tar.getmember(root+rel)
                if not m.isfile() or m.mode!=mode(p) or tar.extractfile(m).read()!=p.read_bytes():
                    raise ValueError(f'Linux archive mismatch {rel}')
    else:
        with zipfile.ZipFile(target,'x',zipfile.ZIP_DEFLATED,compresslevel=9) as arch:
            for rel,p in sorted(files.items()):
                entry=zipfile.ZipInfo.from_file(p,root+rel)
                entry.create_system=3
                entry.external_attr=(stat.S_IFREG|mode(p))<<16
                arch.writestr(entry,p.read_bytes(),zipfile.ZIP_DEFLATED,compresslevel=9)
        with zipfile.ZipFile(target) as arch:
            if arch.testzip() is not None or len(arch.infolist())!=len(files): raise ValueError('Bad ZIP members')
            for rel,p in files.items():
                entry=arch.getinfo(root+rel)
                if (entry.external_attr>>16)!=(stat.S_IFREG|mode(p)) or arch.read(entry)!=p.read_bytes():
                    raise ValueError(f'ZIP mismatch {rel}')
    return target


def main():
    ap=argparse.ArgumentParser(description=__doc__)
    for name in ['inputs','stage','out','icons','sdl','zig','llvm','signer']:
        ap.add_argument('--'+name,required=True,type=Path)
    ap.add_argument('--targets',nargs='+',choices=list(TARGETS),default=list(TARGETS))
    args=ap.parse_args()
    args.out.mkdir(exist_ok=False,parents=True)
    sums=[]
    for key in args.targets:
        folder=args.stage/('DoomSNESTools-'+VERSION+'-'+TARGETS[key])
        install(args,key,folder)
        validate(key,list_files(folder))
        manifests(folder)
        archive=pack(key,folder,args.out)
        digest=checksum(archive.read_bytes())
        sums.append(digest+'  '+archive.name+'\n')
        print(archive.name,archive.stat().st_size,digest,flush=True)
    write(args.out/'SHA256SUMS.txt',''.join(sums))


if __name__=='__main__':
    main()
