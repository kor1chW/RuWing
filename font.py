# RuWing Mono. Supply BrassMono-Regular.ttf from Brass Mono v1.101 as argument.
# Requirements: fonttools, skia-pathops. The generated typeface is under SIL OFL 1.1.
from fontTools.ttLib import TTFont
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.pens.cu2quPen import Cu2QuPen
from pathlib import Path
import pathops,sys
f=TTFont(sys.argv[1])
del f['DSIG']
for k in ('vhea','vmtx'): del f[k]
def mapchar(c,name):
    for table in f['cmap'].tables:
        if table.isUnicode(): table.cmap[ord(c)]=name
def latin(s):return f.getBestCmap()[ord(s)]
for c,a in zip('АВЕКМНОРСТХаеорсух','ABEKMHOPCTXaeopcyx'):
    mapchar(c,latin(a))
def glyph(c,*lines,weight=70,base=None):
    p=pathops.Path()
    for seq in lines:
        p.moveTo(*seq[:2])
        i=2
        while i<len(seq):
            if isinstance(seq[i],tuple):
                p.quadTo(*seq[i]);i+=1
            else:
                p.lineTo(*seq[i:i+2]);i+=2
    p.stroke(weight,pathops.LineCap.ROUND_CAP,pathops.LineJoin.ROUND_JOIN,4)
    p.convertConicsToQuads(.15)
    p=pathops.simplify(p,clockwise=True)
    if base:
        q=pathops.Path()
        f.getGlyphSet()[latin(base)].draw(q.getPen())
        p=pathops.op(q,p,pathops.PathOp.UNION,clockwise=True)
    pen=TTGlyphPen(None)
    p.draw(Cu2QuPen(pen,0.6,reverse_direction=False))
    g=pen.glyph()
    name='uni%04X'%ord(c)
    f['glyf'][name]=g
    g.recalcBounds(f['glyf'])
    f['hmtx'][name]=(560,g.xMin)
    mapchar(c,name)
for lower in [False, True]:
    h=427 if lower else 604
    m=round((h+32)/2)
    l=110 if lower else 94
    r=560-l
    def add(c,*ls,**kw): glyph(c.lower() if lower else c,*ls,**kw)
    add('Ё',(195,h+106,195,h+113),(365,h+106,365,h+113),base='e' if lower else 'E')
    add('Г',(l,32,l,h,r,h))
    add('Д',(60,-62,60,32,500,32,500,-62),(95,32,(171,105,182,h),424,h,424,32))
    add('Ж',(280,32,280,h),(68,h,255,m,63,32),(492,h,305,m,497,32),(240,m,320,m),weight=64)
    add('З',(l,h-45,(152,h+1,275,h+1),(r,h+1,r,h-(h-m)*.47),(r,m,263,m),211,m),
        (259,m,(r+10,m,r+10,(m+32)/2),(r+10,32,265,32),(143,32,l-10,93)))
    for c in 'ИЙ':
        add(c,(l,h,l,32,r,h,r,32),*([(177,h+117,(280,h-4,383,h+117))] if c=='Й' else []))
    add('Л',(65,32,(160,32,168,h),r,h,r,32))
    add('П',(l,32,l,h,r,h,r,32))
    add('Ф',(280,-109 if lower else 22,280,610 if lower else 621),
        (280,h if lower else 543,(68,h if lower else 543,68,m),(68,32 if lower else 95,280,32 if lower else 95),
        (492,32 if lower else 95,492,m),(492,h if lower else 543,280,h if lower else 543)))
    add('Ц',(l-10,h,l-10,32,490,32,490,-64),(r-32,h,r-32,32))
    add('Ч',(l,h,l,m+100,(l,m-8,238,m-8),(343,m-8,r,m+44)),(r,h,r,32))
    add('Ш',(72,h,72,32,488,32,488,h),(280,h,280,32),weight=65)
    add('Щ',(63,h,63,32,498,32,498,-62),(264,h,264,32),(454,h,454,32),weight=64)
    for c,x,y in [('Ъ',186,472),('Ь',l,r),('Ы',74,339),('Б',l,r)]:
        v=m+12 if not lower else m-10
        end=x+(y-x)*.47
        lines=[(x,h,x,32,end,32,(y,32,y,(v+32)/2),(y,v,end,v),x,v)]
        if c=='Б':
            if lower:continue
            lines.append((x,h,r-19,h))
        if c=='Ъ':lines.append((63,h,x,h))
        if c=='Ы':lines.append((480,h,480,32))
        add(c,*lines)
    add('Э',(l,h-60,(152,h+2,259,h+2),(r+4,h+2,r+4,m),(r+4,32,259,32),(154,32,l,98)),(193,m,r,m))
    add('Ю',(60,32,60,h),(60,m,211,m),(354,h,(210,h,210,m),(210,32,354,32),(498,32,498,m),(498,h,354,h)),weight=65)
    add('Я',(r,32,r,h,282,h,(l,h,l,(h+m)/2),(l,m,282,m),r,m),(264,m,l-10,32))
glyph('У',(83,605,286,218),(477,605,240,136,(184,21,91,36)))
glyph('б',(120,229,(108,496,222,548),(265,568,426,610)),base='o')
glyph('в',(116,427,278,427,(435,427,435,333),(435,242,282,242),116,242,116,427),
      (116,242,116,32,294,32,(456,32,456,137),(456,242,292,242),116,242))
glyph('к',(126,427,126,32),(444,427,157,230,252,230,449,32),(128,230,184,230))
glyph('м',(85,32,85,427,280,146,475,427,475,32))
glyph('н',(115,427,115,32),(445,427,445,32),(115,228,445,228))
glyph('т',(85,427,475,427),(280,427,280,32))
for c,x in [('–',100),('—',36),('−',95)]:glyph(c,(x,257,560-x,257))
glyph('№',(55,32,55,604,301,32,301,604),(382,242,510,242),(449,523,(387,523,387,429),(387,335,449,335),(511,335,511,429),(511,523,449,523)),weight=54)
for rec in f['name'].names:
    if rec.nameID in (1,2,3,4,5,6,16,17):
        rec.string={1:'RuWing Mono',2:'Regular',3:'RuWingMono-1.000',4:'RuWing Mono Regular',5:'Version 1.000',6:'RuWingMono-Regular',16:'RuWing Mono',17:'Regular'}[rec.nameID].encode(rec.getEncoding())
f['OS/2'].recalcUnicodeRanges(f)
f['OS/2'].usWinAscent=max(780,f['OS/2'].usWinAscent)
assert all(ord(c) in f.getBestCmap() for c in 'Ёё'+''.join(map(chr,range(1040,1104))))
f.save(Path(__file__).parent/'Fonts'/'RuWingMono-Regular.ttf')

