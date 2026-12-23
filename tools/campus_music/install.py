"""依 pick.py 的分數替每一首選一個版本，放進遊戲。
python tools/campus_music/install.py [曲名=代號 ...]      沒指定的自動挑分數最高的演奏版；沒有一個合格就用程式演奏的 0。選好的記在 picks.json，之後指定過的不會被自動改掉。"""
import glob, json, os, sys, shutil, subprocess
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(HERE + '/../..'); D = ROOT + '/local_test/BGM/'; OUT = ROOT + '/Starter/Assets/StreamingAssets/Music/'; P = HERE + '/picks.json'
SONGS = 'CampusTitle CampusWalk SoccerCup GymRelay LibraryNight CustomsDesk MagnetLab FiberRush ExamLoop DormNight MovingDay SeasonGarden FoldStreet FinalExam FinalExam2 FinalExam3'.split()
rep = {os.path.basename(p)[:-5]: json.load(open(p, encoding='utf8')) for p in glob.glob(D + 'report/*.json')}; picks = json.load(open(P, encoding='utf8')) if os.path.exists(P) else {}
for a in sys.argv[1:]: s, c = a.split('='); picks[s] = dict(take=c, by='hand')
for s in SONGS:
    good = sorted((k for k, r in rep.items() if r['song'] == s and r['score'] > 1.35), key=lambda k: -rep[k]['score'])
    if picks.get(s, {}).get('by') != 'hand': picks[s] = dict(take=good[0][-1] if good else '0', by='score')
    src = f"{D}loop/{s}_{picks[s]['take']}.ogg"
    if not os.path.exists(src): subprocess.run(['ffmpeg', '-y', '-v', 'error', '-i', f'{D}draft/{s}.wav', '-map_metadata', '-1', '-c:a', 'libvorbis', '-b:a', '160k', src], check=True)
    shutil.copy(src, OUT + s + '.ogg'); print(f"{s:13s} {picks[s]['take']}　{picks[s]['by']}　可用的候選 {len(good)}")
json.dump(picks, open(P, 'w', encoding='utf8', newline='\n'), ensure_ascii=False, indent=1)
