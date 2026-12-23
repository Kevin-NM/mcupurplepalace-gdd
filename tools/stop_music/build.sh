#!/bin/bash
# 重產第 15 關的音樂：bash tools/stop_music/build.sh  （需要 python 的 numpy、scipy、soundfile，以及 ffmpeg）
# 伴奏 -> LocalMusic/Stop.ogg（不進 Git）；譜面與練習循環 -> Starter/Assets/LibraryHall/Resources（進 Git，缺伴奏時也能玩）
# 遊戲裡的提示音與音效不在這裡：tools/sound/stop/make.py 產生、check.py 檢查。compose.py 合成的提示音只拿來做示範演奏
set -e; cd "$(dirname "$0")"; ROOT=$(cd ../.. && pwd -W 2>/dev/null || (cd ../.. && pwd)); D=$ROOT/local_test/StopAudio; RES=$ROOT/Starter/Assets/LibraryHall/Resources
python compose.py $D; python chart.py $D/StopChart.json
enc(){ ffmpeg -y -v error -i "$1" -map_metadata -1 -c:a libvorbis -b:a 192k "$2"; }
enc $D/Stop.wav $D/Stop.ogg; enc $D/StopDemo.wav $D/Stop_示範演奏.ogg
python measure.py $D $D/Stop.ogg "$@"
[ -n "$DRY" ] && exit 0
mkdir -p $ROOT/LocalMusic; cp $D/Stop.ogg $ROOT/LocalMusic/Stop.ogg; cp $D/StopVamp.wav $D/StopDrums.wav $D/StopChart.json $RES/
python ../sound/stop/check.py
