"""把 compose.py 的譜交給本機 ACE-Step 重新演奏：旋律、和聲、速度都來自我們自己的譜，描述只寫曲風、樂器與情緒。
python tools/campus_music/cover.py [曲名 ...]      -> local_test/BGM/take/<曲名>_<代號>.wav。已經有的不重做。
顯示卡是大家共用的：每一批先拿 .window-lock，最多 4 分半就放掉，等別人用完再排下一批。只停自己開的伺服器。"""
import sys, os, json, time, subprocess, urllib.request, shutil
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(HERE + '/../..'); D = ROOT + '/local_test/BGM/'; ACE = 'D:/AI/ACE-Step-1.5'; U = 'http://127.0.0.1:8001'
LOCK = os.environ.get('WINDOW_LOCK', 'D:/Claude/Unity/MCUPurplePalace-GDD/local_test/.window-lock'); ME = 'level-10 music'
KIT = 'marimba, pizzicato strings and felt piano, warm handmade storybook feel, clean retro video game soundtrack, instrumental, no vocals'
SAY = dict(
    CampusTitle='Hopeful early morning overture, music box and harp opening, strings slowly rising, soft french horn, gentle and expectant', CampusWalk='Easygoing campus stroll, light ukulele, soft whistle, brushed drums, plenty of space, calm and sunny, unobtrusive',
    SoccerCup='Upbeat street football tournament, samba percussion, claps, bright brass riffs, funky electric bass, playful and competitive', GymRelay='Bouncy platforming adventure, slap bass, electric piano stabs, playful brass, tight drums, energetic running and jumping',
    LibraryNight='Quiet library at night, celesta and vibraphone, soft sustained strings, mysterious but cozy, very sparse and gentle', CustomsDesk='Light travel theme at a tiny airport desk, accordion, ukulele, shaker and hand drums, breezy and curious',
    MagnetLab='Toy robot laboratory, chiptune lead, rubbery synth bass, metallic percussion, mechanical groove with pull and tension, playful', FiberRush='High speed electronic racing, sparkling synth arpeggios, driving four on the floor drums, soaring lead, exhilarating',
    ExamLoop='Uneasy sunny afternoon classroom, repeating marimba figure, ticking clock, muted clarinet, slightly off and dreamlike, restrained', DormNight='Sparse night watch ambience, low sustained strings, single distant celesta notes, long silences, uneasy and still',
    MovingDay='Relaxed sunny moving day, acoustic guitar, whistle, upright bass, brushes, unhurried puzzle mood, warm', SeasonGarden='Tranquil paper garden through four seasons, plucked zither, wooden flute, soft strings, celesta, delicate and spacious',
    FoldStreet='Cheeky pop-up book street, clarinet, plucked upright bass, brushes, woodblocks, swinging and mischievous', FinalExam='Tense showdown, driving string ostinato, timpani, french horns, determined and dramatic, orchestral',
    FinalExam2='Heroic counterattack, driving string ostinato, bold brass melody, punchy drums, electric bass, rising determination', FinalExam3='Triumphant final battle, full orchestra with rock drums and electric bass, soaring brass theme, everyone together, exhilarating')
KEYS = dict(CampusTitle='G major', CampusWalk='G major', SoccerCup='D major', GymRelay='C major', LibraryNight='A minor', CustomsDesk='D major', MagnetLab='C major', FiberRush='A minor', ExamLoop='E minor', DormNight='D minor', MovingDay='G major', SeasonGarden='G minor', FoldStreet='G major', FinalExam='D minor', FinalExam2='F major', FinalExam3='F major')
TAKES = (('a', .55, 11), ('b', .75, 22), ('d', .9, 44), ('e', .8, 55))      # 代號、跟譜跟得多緊、亂數種子。試過更自由的 .35，常常連拍子都離開了
say = lambda *a: print(time.strftime('%H:%M:%S'), *a, flush=True)
def up():
    try: urllib.request.urlopen(U + '/health', timeout=3).read(); return True
    except Exception: return False
def owner():
    try: return open(LOCK + '/owner', encoding='utf8', errors='ignore').read()
    except OSError: return ''
def take(note):
    while True:
        try: os.mkdir(LOCK); break
        except FileExistsError: time.sleep(4)
    open(LOCK + '/owner', 'w', encoding='utf8').write(f'{ME} {note} {time.ctime()}\n')
def give():
    if ME in owner(): os.remove(LOCK + '/owner'); os.rmdir(LOCK)
def roomy(mine=None):
    """顯示記憶體夠不夠：別人的測試佔滿時，解碼會退到 CPU，一首要好幾分鐘。自己的伺服器開著時量不準，改看有幾個別人的程式在跑"""
    if mine: return subprocess.run(['tasklist'], capture_output=True, text=True, errors='ignore').stdout.count('Probe.exe') < 2
    try: return int(subprocess.run(['nvidia-smi', '--query-gpu=memory.free', '--format=csv,noheader,nounits'], capture_output=True, text=True).stdout.split()[0]) > 4500
    except Exception: return True
def quiet(stop, server, limit=1500):
    """等到有空位。等超過二十秒就先把自己的伺服器關掉，不要佔著記憶體排隊"""
    t0 = time.time(); n = 0
    while n < 2 and time.time() - t0 < limit:
        n = n + 1 if roomy(server()) else 0; time.sleep(4)
        if not n and time.time() - t0 > 20: stop()
def job(song, code, strength, seed, since):
    j = json.load(open(f'{D}draft/{song}.json')); sec = (j['bars'] + j['pre'] + j['post']) * j['bar'] / 48000; t0 = time.time()
    f = dict(task_type='cover', prompt=SAY[song] + ', ' + KIT, lyrics='[Instrumental]', bpm=round(j['bpm']), time_signature=4, key_scale=KEYS[song], audio_duration=f'{sec:.2f}', audio_format='wav', use_random_seed='false', seed=seed, batch_size=1, thinking='false', inference_steps=8, audio_cover_strength=strength)
    a = [x for k, v in f.items() for x in ('--form-string', f'{k}={v}')] + ['-F', f'src_audio=@{D}draft/{song}_src.wav']
    r = json.loads(subprocess.run(['curl', '-s', '-X', 'POST', U + '/release_task'] + a, capture_output=True).stdout or b'{}'); i = (r.get('data') or r).get('task_id')
    if not i: say(song, code, 'refused', str(r)[:200]); return False
    while time.time() - t0 < 1500:
        if time.time() - since > 280 and ME in owner(): give(); say('lock released while the CPU finishes decoding')      # 別人的程式佔著顯示記憶體時，解碼會改用 CPU，很慢但不需要鎖
        q = urllib.request.Request(U + '/query_result', data=json.dumps({'task_id_list': [i]}).encode(), headers={'Content-Type': 'application/json'}); z = json.loads(urllib.request.urlopen(q, timeout=60).read())['data'][0]
        if z['status'] == 1: urllib.request.urlretrieve(U + json.loads(z['result'])[0]['file'], f'{D}take/{song}_{code}.wav'); say(song, code, f'{sec:.0f} 秒的曲子，花 {time.time() - t0:.0f} 秒'); return True
        if z['status'] == 2: say(song, code, 'failed', str(z)[:300]); return False
        time.sleep(1.5)
    say(song, code, 'too slow'); return False
def main():
    os.makedirs(D + 'take', exist_ok=True); songs = sys.argv[1:] or list(SAY); todo = [(s, *t) for t in TAKES for s in songs if not os.path.exists(f'{D}take/{s}_{t[0]}.wav')]; say(len(todo), 'jobs'); mine = None
    if up(): sys.exit('有人在用 ACE-Step，先不動')
    def stop():
        nonlocal mine
        if mine: subprocess.run(['taskkill', '/PID', str(mine.pid), '/T', '/F'], capture_output=True); mine = None; say('server stopped while others work')
    try:
        while todo:
            quiet(stop, lambda: mine); take('starting'); t0 = time.time()
            try:
                if not mine:
                    mine = subprocess.Popen([ACE + '/.venv/Scripts/python.exe', '-u', '-m', 'acestep.api_server', '--host', '127.0.0.1', '--port', '8001'], cwd=ACE, env={**os.environ, 'HF_HOME': 'D:/AI/huggingface-cache'}, stdout=open(D + 'server.log', 'w'), stderr=subprocess.STDOUT)
                    while not up() and time.time() - t0 < 120: time.sleep(1)
                last = 45
                while todo and time.time() - t0 + last * 1.2 < 265 and (last == 45 or ME in owner() and roomy(mine)):
                    s = todo.pop(0); a = time.time(); open(LOCK + '/owner', 'w', encoding='utf8').write(f'{ME} {s[0]} {s[1]} {time.ctime()}\n'); job(*s, t0); last = min(150, time.time() - a)
            finally: give()
            say('lock released', len(todo), 'left'); time.sleep(8)
    finally:
        stop(); give(); say('done')
if __name__ == '__main__': main()
