# Reencode-Png.py <in.png> <out.png> [OptimalDeflate.exe]: lossless PNG re-encode (same IHDR and ancillary chunks), best row filters, proves
# pixel equality. With the third argument (csc -optimize+ -platform:x64 OptimalDeflate.cs) the best streams are packed by that encoder.
import os,struct,subprocess,sys,tempfile,zlib
def chunks(b):
    i=8
    while i<len(b):
        n=struct.unpack('>I',b[i:i+4])[0]; yield b[i+4:i+8],b[i+8:i+8+n]; i+=12+n
def paeth(a,b,c):
    p=a+b-c; pa=abs(p-a); pb=abs(p-b); pc=abs(p-c)
    return a if pa<=pb and pa<=pc else (b if pb<=pc else c)
def decode(b):
    cs=list(chunks(b)); w,h,bd,ct,cm,fm,il=struct.unpack('>IIBBBBB',cs[0][1]); assert bd==8 and il==0
    bpp={2:3,6:4,0:1,4:2}[ct]; st=w*bpp
    raw=zlib.decompress(b''.join(d for t,d in cs if t==b'IDAT')); prev=bytearray(st); rows=[]
    for r in range(h):
        f=raw[r*(st+1)]; x=bytearray(raw[r*(st+1)+1:(r+1)*(st+1)])
        if f==1:
            for i in range(bpp,st): x[i]=(x[i]+x[i-bpp])&255
        elif f==2:
            for i in range(st): x[i]=(x[i]+prev[i])&255
        elif f==3:
            for i in range(st): x[i]=(x[i]+(((x[i-bpp] if i>=bpp else 0)+prev[i])>>1))&255
        elif f==4:
            for i in range(st): x[i]=(x[i]+paeth(x[i-bpp] if i>=bpp else 0,prev[i],prev[i-bpp] if i>=bpp else 0))&255
        rows.append(bytes(x)); prev=x
    return cs,rows,bpp
def filt(x,prev,bpp):
    st=len(x); L=bytes(bpp)+x[:-bpp]; U=prev; C=bytes(bpp)+prev[:-bpp]
    return [x, bytes((a-b)&255 for a,b in zip(x,L)), bytes((a-b)&255 for a,b in zip(x,U)),
            bytes((a-((b+c)>>1))&255 for a,b,c in zip(x,L,U)), bytes((a-paeth(b,c,d))&255 for a,b,c,d in zip(x,L,U,C))]
import math
def ent(f):
    n=len(f); c=[0]*256
    for v in f: c[v]+=1
    return -sum(k*math.log2(k/n) for k in c if k)
# Each row's filter by what it adds to a deflate stream that has just seen the rows before it.
def brute(F,strat):
    out=b''
    for f in F:
        best=None
        for k in range(5):
            c=zlib.compressobj(9,zlib.DEFLATED,-15,9,strat,out[-32768:]) if out else zlib.compressobj(9,zlib.DEFLATED,-15,9,strat)
            r=bytes([k])+f[k]; n=len(c.compress(r)+c.flush())
            if best is None or n<best[0]: best=(n,r)
        out+=best[1]
    return out
def optimal(exe,d):
    with tempfile.TemporaryDirectory() as t:
        open(os.path.join(t,'a'),'wb').write(d); subprocess.run([exe,os.path.join(t,'a'),os.path.join(t,'b'),'8192','30'],check=True); z=open(os.path.join(t,'b'),'rb').read()
    assert zlib.decompress(z)==d; return z
def main(i,o,exe=None):
    b=open(i,'rb').read(); cs,rows,bpp=decode(b); prev=bytes(len(rows[0])); F=[]
    for x in rows: F.append(filt(x,prev,bpp)); prev=x
    cand={}
    for k in range(5): cand['fixed%d'%k]=b''.join(bytes([k])+f[k] for f in F)
    s=lambda f: sum(v if v<128 else 256-v for v in f)
    m=[min(range(5),key=lambda k:s(f[k])) for f in F]; cand['mad']=b''.join(bytes([k])+f[k] for k,f in zip(m,F))
    m=[min(range(5),key=lambda k:ent(f[k])) for f in F]; cand['ent']=b''.join(bytes([k])+f[k] for k,f in zip(m,F))
    cand['now']=zlib.decompress(b''.join(d for t,d in cs if t==b'IDAT'))
    if exe: cand['brute']=brute(F,zlib.Z_DEFAULT_STRATEGY); cand['bruteF']=brute(F,zlib.Z_FILTERED)
    best=None; sizes={}
    for n,d in cand.items():
        for strat in (zlib.Z_DEFAULT_STRATEGY,zlib.Z_FILTERED,zlib.Z_HUFFMAN_ONLY,zlib.Z_RLE):
            for mem in (8,9):
                c=zlib.compressobj(9,zlib.DEFLATED,15,mem,strat); z=c.compress(d)+c.flush()
                sizes[n]=min(sizes.get(n,len(z)),len(z))
                if best is None or len(z)<len(best[0]): best=(z,n,strat,mem)
    if exe:
        for n in sorted(sizes,key=sizes.get)[:4]:
            z=optimal(exe,cand[n])
            if len(z)<len(best[0]): best=(z,n,'optimal','parse')
    out=b[:8]; done=False
    for t,d in cs:
        if t==b'IDAT':
            if done: continue
            d=best[0]; done=True
        out+=struct.pack('>I',len(d))+t+d+struct.pack('>I',zlib.crc32(t+d))
    cs2,rows2,_=decode(out); assert rows2==rows and cs2[0]==cs[0] and [c for c in cs2 if c[0]!=b'IDAT']==[c for c in cs if c[0]!=b'IDAT']
    open(o,'wb').write(out); a=set(x[3::4] for x in rows) if bpp==4 else None
    print(i.split('/')[-1],len(b),'->',len(out),best[1:],'opaque' if a and all(set(v)=={255} for v in a) else 'alpha varies')
main(*sys.argv[1:4])
