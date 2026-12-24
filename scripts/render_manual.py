"""Render the single manual source as DOCX and PDF, using Python's standard library."""
from pathlib import Path
import re
import zipfile
import zlib
import html
from xml.sax.saxutils import escape

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / 'docs/DoomSNESTools-Manual.md'
OUT = SOURCE.parent

def paragraphs():
    result=[]
    for block in re.split(r'\n\s*\n', SOURCE.read_text(encoding='utf-8').strip()):
        lines=block.splitlines()
        chunks=lines if all(line.startswith('- ') for line in lines) else [' '.join(line.strip() for line in lines)]
        for text in chunks:
            level=len(text)-len(text.lstrip('#')) if text.startswith('#') else 0
            if level:text=text[level:].strip()
            text=re.sub(r'\[([^\]]+)\]\([^)]+\)',r'\1',text)
            result.append((level,text.replace('**','').replace('`','')))
    return result

def website(rows):
    def slug(text):return re.sub(r'[^a-z0-9 -]','',text.lower()).replace(' ','-')
    chapters=[(slug(text),text) for level,text in rows if level==2 and text!='Contents']
    toc=''.join('<li><a href="#'+key+'">'+html.escape(title)+'</a></li>' for key,title in chapters)
    content=[]
    for level,text in rows:
        if text.startswith('- ') and text[2:] in [title for _,title in chapters]:continue
        if level==2 and text=='Contents':continue
        if level:content.append('<h'+str(level)+' id="'+slug(text)+'">'+html.escape(text)+'</h'+str(level)+'>')
        else:content.append('<p'+(' class="notice"' if text.startswith('ROM space warning:') else '')+'>'+html.escape(text)+'</p>')
    css='''*{box-sizing:border-box}html{scroll-behavior:smooth;scroll-padding-top:5rem}body{margin:0;background:#f5f8f6;color:#172e25;font:17px/1.7 system-ui,sans-serif}header{background:#10291e;color:#edf6ed;padding:1rem 2rem;position:sticky;top:0;z-index:2;display:flex;flex-wrap:wrap;justify-content:space-between;gap:1rem}header a{color:#d8f6b8;margin-right:1rem}a{color:#235e43;text-decoration-thickness:1px;text-underline-offset:3px}aside{width:18rem;position:fixed;top:5rem;bottom:0;overflow:auto;padding:1rem 1.5rem;font-size:14px}aside ul{padding-left:1rem}aside li{margin:.5rem 0}main{max-width:70rem;margin-left:19rem;padding:2rem 3rem 5rem;background:white}h1,h2,h3{line-height:1.3;color:#173f35}h1{font-size:2.4rem}h2{font-size:1.65rem;margin-top:3rem;padding-top:1rem;border-top:1px solid #cbd9ce}h3{font-size:1.15rem;margin-top:2rem}p{max-width:76ch}p:first-of-type{color:#55645c}.downloads{font-size:14px}@media(max-width:900px){aside{position:static;width:auto;max-height:18rem;background:#e8f0ea}main{margin:0;padding:1.5rem}header{position:static;padding:1rem}h1{font-size:2rem}}@media print{header,aside{display:none}main{margin:0;padding:0;max-width:none}h2,h3{break-after:avoid}a{color:inherit;text-decoration:none}}'''
    css+='.notice{padding:1rem 1.25rem;border-left:5px solid #ad6d10;background:#fff2d6;color:#4c3511;font-weight:600}'
    page='<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><meta name="description" content="DoomSNESTools user manual: map conversion, graphics, music, sound and Reality Engine editing."><title>DoomSNESTools manual</title><style>'+css+'</style></head><body><header><strong>DoomSNESTools manual</strong><nav aria-label="Manual downloads" class="downloads"><a href="DoomSNESTools-Manual.md">Markdown</a><a href="DoomSNESTools-Manual.pdf">PDF</a><a href="DoomSNESTools-Manual.docx">Word</a></nav></header><aside aria-label="Chapter navigation"><strong>Contents</strong><ul>'+toc+'</ul></aside><main>'+''.join(content)+'</main></body></html>'
    (OUT/'index.html').write_text(page,encoding='utf-8')

def docx(rows):
    ns='http://schemas.openxmlformats.org/wordprocessingml/2006/main'
    body=[]
    for level,text in rows:
        style='Title' if level==1 else 'Heading'+str(level-1) if level else 'Normal'
        body.append('<w:p><w:pPr><w:pStyle w:val="'+style+'"/></w:pPr><w:r><w:t xml:space="preserve">'+escape(text)+'</w:t></w:r></w:p>')
    document='<?xml version="1.0" encoding="UTF-8" standalone="yes"?><w:document xmlns:w="'+ns+'" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><w:body>'+''.join(body)+'<w:sectPr><w:footerReference w:type="default" r:id="rId2"/><w:pgSz w:w="11906" w:h="16838"/><w:pgMar w:top="1134" w:right="1134" w:bottom="1134" w:left="1134"/></w:sectPr></w:body></w:document>'
    styles='<?xml version="1.0" encoding="UTF-8"?><w:styles xmlns:w="'+ns+'"><w:docDefaults><w:rPrDefault><w:rPr><w:rFonts w:ascii="Calibri" w:hAnsi="Calibri"/><w:sz w:val="22"/></w:rPr></w:rPrDefault><w:pPrDefault><w:pPr><w:spacing w:after="140"/></w:pPr></w:pPrDefault></w:docDefaults><w:style w:type="paragraph" w:default="1" w:styleId="Normal"><w:name w:val="Normal"/></w:style>'
    for key,name,size,color,outline in [('Title','Title',40,'173F35',0),('Heading1','heading 1',30,'173F35',0),('Heading2','heading 2',25,'245F50',1)]:
        styles+='<w:style w:type="paragraph" w:styleId="'+key+'"><w:name w:val="'+name+'"/><w:basedOn w:val="Normal"/><w:next w:val="Normal"/><w:pPr><w:keepNext/><w:spacing w:before="240" w:after="140"/><w:outlineLvl w:val="'+str(outline)+'"/></w:pPr><w:rPr><w:b/><w:color w:val="'+color+'"/><w:sz w:val="'+str(size)+'"/></w:rPr></w:style>'
    styles+='</w:styles>'
    footer='<?xml version="1.0" encoding="UTF-8"?><w:ftr xmlns:w="'+ns+'"><w:p><w:pPr><w:jc w:val="center"/></w:pPr><w:r><w:t>DoomSNESTools manual - </w:t></w:r><w:fldSimple w:instr="PAGE"/></w:p></w:ftr>'
    relns='http://schemas.openxmlformats.org/package/2006/relationships'
    types='<?xml version="1.0" encoding="UTF-8"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/><Override PartName="/word/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml"/><Override PartName="/word/footer1.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.footer+xml"/></Types>'
    with zipfile.ZipFile(OUT/'DoomSNESTools-Manual.docx','w',zipfile.ZIP_DEFLATED) as z:
        z.writestr('[Content_Types].xml',types)
        z.writestr('_rels/.rels','<Relationships xmlns="'+relns+'"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/></Relationships>')
        z.writestr('word/document.xml',document)
        z.writestr('word/styles.xml',styles)
        z.writestr('word/footer1.xml',footer)
        z.writestr('word/_rels/document.xml.rels','<Relationships xmlns="'+relns+'"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/><Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/footer" Target="footer1.xml"/></Relationships>')

def width(text,size,bold=False):
    # Conservative Helvetica widths; enough margin for both built-in fonts.
    total=0
    for ch in text:
        if ch==' ':v=278
        elif ch in "il.,:;!'|":v=278
        elif ch in 'frt()[]':v=360
        elif ch in 'mwMW@':v=1000
        elif ch.isupper():v=750
        else:v=600
        total+=v
    return total*size/1000

def wrap(text,size,bold):
    lines=[];line=''
    for word in text.split():
        trial=line+' '+word if line else word
        if line and width(trial,size,bold)>475:lines.append(line);line=word
        else:line=trial
    if line:lines.append(line)
    return lines

def pdf(rows):
    pages=[];commands=[];y=785
    def literal(text):return text.replace('\\','\\\\').replace('(','\\(').replace(')','\\)')
    def draw(text,x,at,size,font='F1',color='0.1 0.1 0.1'):
        return f'BT /{font} {size} Tf {color} rg 1 0 0 1 {x} {at:.2f} Tm ({literal(text)}) Tj ET\n'
    def finish():
        nonlocal commands,y
        commands.append(draw('DoomSNESTools user manual',55,30,8))
        commands.append(draw(str(len(pages)+1),525,30,8))
        pages.append(''.join(commands).encode('cp1252'));commands=[];y=785
    for index,(level,text) in enumerate(rows):
        size=20 if level==1 else 15 if level==2 else 12 if level else 10.5
        lineheight=size*1.35;lines=wrap(text,size,level>0)
        if level:y-=8
        need=lineheight*len(lines)+8
        if level and index+1<len(rows):
            nextlevel,nexttext=rows[index+1]
            nextsize=15 if nextlevel==2 else 12 if nextlevel else 10.5
            need+=min(180,len(wrap(nexttext,nextsize,nextlevel>0))*nextsize*1.35+16)
        if y-need<60:finish()
        for line in lines:
            if y-lineheight<55:finish()
            commands.append(draw(line,55,y,size,'F2' if level else 'F1','0.09 0.25 0.21' if level else '0.1 0.1 0.1'))
            y-=lineheight
        y-=8 if not level else 5
    if commands:finish()
    objs=[None,b'<< /Type /Catalog /Pages 2 0 R >>',None,b'<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>',b'<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>']
    kids=[]
    for content in pages:
        p=len(objs);c=p+1;kids.append(f'{p} 0 R')
        objs.append(f'<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595.28 841.89] /Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents {c} 0 R >>'.encode())
        data=zlib.compress(content)
        objs.append(f'<< /Length {len(data)} /Filter /FlateDecode >>\nstream\n'.encode()+data+b'\nendstream')
    objs[2]=f'<< /Type /Pages /Count {len(pages)} /Kids [{" ".join(kids)}] >>'.encode()
    result=bytearray(b'%PDF-1.4\n%\xe2\xe3\xcf\xd3\n');offsets=[0]
    for i,obj in enumerate(objs[1:],1):
        offsets.append(len(result));result+=f'{i} 0 obj\n'.encode()+obj+b'\nendobj\n'
    start=len(result);result+=f'xref\n0 {len(objs)}\n0000000000 65535 f \n'.encode()
    for at in offsets[1:]:result+=f'{at:010d} 00000 n \n'.encode()
    result+=f'trailer\n<< /Size {len(objs)} /Root 1 0 R >>\nstartxref\n{start}\n%%EOF\n'.encode()
    (OUT/'DoomSNESTools-Manual.pdf').write_bytes(result)
    return len(pages)

if __name__=='__main__':
    rows=paragraphs();docx(rows);count=pdf(rows);website(rows)
    print(f'Manual rendered: {len(rows)} paragraphs; {count} PDF pages; DOCX, PDF and responsive HTML from {SOURCE.name}')
