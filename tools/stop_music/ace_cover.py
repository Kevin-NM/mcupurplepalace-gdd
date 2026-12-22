# one ACE-Step job: python ace.py <name> <task> <src or -> <strength> <seconds> <seed> "<caption>" ; writes <name>.wav next to this file
import sys, json, time, urllib.request, subprocess, os
U='http://127.0.0.1:8001'; name,task,src,st,sec,seed,cap=sys.argv[1:8]
for i in range(100):
    try: urllib.request.urlopen(U+'/health',timeout=3).read(); break
    except Exception: time.sleep(2)
f=['-F','task_type='+task,'-F','prompt='+cap,'-F','lyrics=[Instrumental]','-F','bpm=120','-F','time_signature=4','-F','key_scale=C major','-F','audio_duration='+sec,'-F','audio_format=wav','-F','use_random_seed=false','-F','seed='+seed,'-F','batch_size=1','-F','thinking=false','-F','inference_steps=8']
if src!='-': f+=['-F','src_audio=@'+src,'-F','audio_cover_strength='+st]
r=json.loads(subprocess.run(['curl','-s','-X','POST',U+'/release_task']+f,capture_output=True).stdout); d=r.get('data') or r; t=d.get('task_id'); print(name,'task',t, '' if t else r); t0=time.time()
while time.time()-t0<900 and t:
    q=urllib.request.Request(U+'/query_result',data=json.dumps({'task_id_list':[t]}).encode(),headers={'Content-Type':'application/json'}); a=json.loads(urllib.request.urlopen(q,timeout=30).read())['data'][0]
    if a['status']==1:
        o=json.loads(a['result'])[0]; urllib.request.urlretrieve(U+o['file'],name+'.wav'); print(name,'done',round(time.time()-t0),'s'); break
    if a['status']==2: print('FAILED',str(a)[:600]); break
    time.sleep(3)
