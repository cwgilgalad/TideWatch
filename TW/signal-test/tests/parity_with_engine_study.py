# usage: python tests/parity_with_engine_study.py path/to/TW/smoke/engine_study.py   (needs Node)
# engine_study.py section 5 vs this kit, on the same synthetic tapes, per-tape grid as the repo does it
import sys,re,json,subprocess,random,math,datetime as dt
import pathlib,tempfile;ROOT=pathlib.Path(__file__).resolve().parent.parent;TMP=tempfile.mkdtemp();sys.path.insert(0,str(ROOT/'tool')); import runner,freeze
src=open(sys.argv[1],encoding='utf-8').read(); study=re.search(r'STUDY = r"""(.*?)"""',src,re.S).group(1)
rnd=random.Random(1); tapes={}; d0=dt.date(2021,11,1); days=[]
while len(days)<1250:
    if d0.weekday()<5: days.append(d0.isoformat())
    d0+=dt.timedelta(1)
for k in range(24):
    p=50;s=[.01,.015,.025,.035][k%4];q=[]
    for d in days: p*=math.exp(s*rnd.gauss(.02,1)); q.append({'price':round(p,4),'date':d})
    tapes['S%02d'%k]=q
json.dump(tapes,open(TMP+'/par.json','w'))
js="const fs=require('fs');const window={};new Function('window',fs.readFileSync(process.argv[2],'utf8'))(window);const f="+study.strip()+";const r=f({tapes:JSON.parse(fs.readFileSync(process.argv[3])),win:240,step:5,walks:10,seed:1});console.log(JSON.stringify(r.cal));"
open(TMP+'/st.js','w').write(js.replace("const f=(","const f=(",1))
_,m=freeze.load_frozen(); ref=json.loads(subprocess.run(['node',TMP+'/st.js',str(freeze.ENGINE_DIR/m['file']),TMP+'/par.json'],capture_output=True,text=True,check=True).stdout)
jobs=[{'tape':{'sym':s,'dates':[x['date'] for x in t],'p':[x['price'] for x in t],'ended':False},'at':[i-1 for i in range(260,1250-40+1,5)],'opts':{**runner.OPTS,'floor':0}} for s,t in tapes.items()]
import time;t0=time.time(); res=runner.run(jobs); T=time.time()-t0
cal={'base':[0]*4,'setups':{k:[0]*4 for k in ref['setups']}}
N=0
for r in res:
    for x in r['rows']:
        N+=1;h=0 if x[0]<'2024-01-01' else 2
        cal['base'][h]+=1;cal['base'][h+1]+=x[3]
        if x[1]: c=cal['setups'][x[1]];c[h]+=1;c[h+1]+=x[3] if x[1].endswith('long') else x[4]
print('identical to engine_study.py:',cal==ref,N,'samples',round(T,1),'s'); print(ref['base'],ref['setups']['abc long'])
if cal!=ref: print(cal)
