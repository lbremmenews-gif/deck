import re,sys,os,json
root=sys.argv[1]
def lits(src):
    i=0;n=len(src);out=[]
    while i<n:
        c=src[i]
        if src.startswith('//',i):
            j=src.find('\n',i); i=n if j<0 else j; continue
        if src.startswith('/*',i):
            j=src.find('*/',i); i=n if j<0 else j+2; continue
        if c=="'":
            # char literal
            j=i+1
            if j<n and src[j]=='\\': j+=2
            else: j+=1
            if j<n and src[j]=="'": i=j+1; continue
            i+=1; continue
        m=re.match(r'(\$@|@\$|\$|@)?"',src[i:i+3])
        if m:
            pre=m.group(1) or ''
            interp='$' in pre; verb='@' in pre
            j=i+len(m.group(0)); buf=[]; holes=0; depth=0
            while j<n:
                ch=src[j]
                if interp and ch=='{':
                    if src[j+1:j+2]=='{': buf.append('{'); j+=2; continue
                    # skip hole
                    d=1; j+=1
                    while j<n and d>0:
                        if src[j]=='{': d+=1
                        elif src[j]=='}': d-=1
                        elif src[j]=='"':
                            # nested string in hole
                            k=j+1
                            while k<n and src[k]!='"':
                                if src[k]=='\\': k+=1
                                k+=1
                            j=k
                        j+=1
                    buf.append('{%d}'%holes); holes+=1; continue
                if interp and ch=='}' and src[j+1:j+2]=='}': buf.append('}'); j+=2; continue
                if verb:
                    if ch=='"':
                        if src[j+1:j+2]=='"': buf.append('"'); j+=2; continue
                        j+=1; break
                    buf.append(ch); j+=1; continue
                if ch=='\\':
                    e=src[j+1]; buf.append({'n':'\n','t':'\t','"':'"','\\':'\\','r':''}.get(e,'\\'+e)); j+=2; continue
                if ch=='"': j+=1; break
                buf.append(ch); j+=1
            out.append((''.join(buf),interp)); i=j; continue
        i+=1
    return out
res={}
for dp,dn,fn in os.walk(root):
    for f in fn:
        if not f.endswith('.cs'): continue
        if 'Test' in f or 'Editor' in dp or f in('ViewBot.cs',): continue
        p=os.path.join(dp,f)
        for s,interp in lits(open(p,encoding='utf-8').read()):
            if not re.search(r'[A-Za-zÀ-ÿ]{2}',s): continue
            res.setdefault(s,set()).add(os.path.relpath(p,root))
json.dump({k:sorted(v) for k,v in res.items()},open(sys.argv[2],'w'),ensure_ascii=False,indent=0)
print(len(res), sum(len(k) for k in res))
