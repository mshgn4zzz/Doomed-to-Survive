from pathlib import Path
import sys, json, os, subprocess as sub, math, shlex, re
from xml.etree import ElementTree as ET
root=Path(__file__).resolve().parents[1]
def run(*cmd):
    sub.run([str(x) for x in cmd],check=True)
def command(*cmd):
    return sub.check_output([str(x) for x in cmd],text=True)
def probe(path):
    return json.loads(command('ffprobe','-v','error','-show_streams','-show_chapters','-of','json',path))
def escape(s):
    return re.sub(r'([=;#\\])',r'\\\1',s)
def master(name,title,parts):
    total=0
    chapters=[]
    sets=[]
    for part in parts:
        d=part.split(':')
        assert len(d)==3
        file=(root/d[0]/d[1])
        gain=float(d[2])
        tests=ET.parse(file.parent/'PlayMode.xml').getroot()
        assert tests.get("result")=="Passed" or os.environ.get("TEST_SINGLE")=='1'
        rows=file.with_suffix('.tsv').read_text().splitlines()
        stamps=file.with_suffix('.clock').read_text().splitlines()
        assert len(stamps)==len(rows)+1
        assert stamps[0].split()[:2]==['48000','Stereo']
        last=None
        drift=0
        for index,(line,timing) in enumerate(zip(rows,stamps[1:])):
            r=line.split('\t')
            c=timing.split('\t')
            assert r[:2]==c[:2]
            assert int(r[0])==index
            if index>0:
                assert int(r[1])==last+1
            last=int(r[1])
            drift=max(drift,abs((int(c[6])+int(c[5])) - 800*(index+1)))
            if index==0 or r[4]!=chapters[-1][1]:
                chapters.append((total+index,r[4]))
        assert drift<=260, f"audio not synced {drift}"
        n=len(rows)
        path=file.with_suffix('.mp4')
        if not path.exists():
            run(root/'Kit'/'restore',file.with_suffix('.tsv'),file.with_suffix('.mkv'),path)
        video=probe(path)['streams'][0]
        assert video['width']==1920 and video['height']==1080 and int(video['nb_frames'])==n
        assert video['avg_frame_rate']=='60/1'
        print(f'{file.name}: {n} frames, {n/60:.2f} s, peak mix clock gap {drift/48:.2f} ms')
        total+=n
        sets.append((path,file.with_suffix('.stereo'),gain,n))
    out=root/(name+'.mp4')
    meta=root/'Kit'/(name+'.ffmeta')
    lines=[';FFMETADATA1','title='+escape(title),'artist=Обречённые выживать','comment=Unity 6000.7.0f1 · Playground · игровой звук']
    for (start,label),(end,_) in zip(chapters,chapters[1:]+[(total,'')]):
        lines += ['[CHAPTER]', 'TIMEBASE=1/60',f'START={start}',f'END={end}','title='+escape(label)]
    meta.write_text('\n'.join(lines)+'\n')
    bundle=root/'Kit'/(name+'.list')
    bundle.write_text('ffconcat version 1.0\n'+''.join(f"file '{path}'\nduration {n/60:.9f}\n" for path,_,_,n in sets))
    args=['ffmpeg','-hide_banner','-v','error','-nostdin','-xerror','-y','-f','concat','-safe','0','-i',bundle,'-f','ffmetadata','-i',meta]
    filters=[]
    for i,(_,wav,gain,n) in enumerate(sets):
        args+=['-f','f32le','-ar','48000','-ac','2','-i',wav]
        chain=f'[{i+2}:a]volume={gain}dB,aresample=192000,alimiter=limit=0.776:attack=4:release=100:level=0:latency=1,aresample=48000,apad=whole_len={n*800},atrim=end_sample={n*800}'
        if len(sets)>1:
            chain+=f',afade=t=in:ns=864,afade=t=out:ss={n*800-1620}:ns=1620'
        filters.append(chain+f'[part{i}]')
    combine=''.join(f'[part{i}]' for i in range(len(sets)))+f'concat=n={len(sets)}:v=0:a=1[sound]'
    args+=['-filter_complex_threads','2','-filter_complex',';'.join(filters+[combine]),'-map','0:v:0','-map','[sound]','-map_metadata','1','-map_chapters','1','-c:v','copy','-video_track_timescale','60000','-c:a','aac','-b:a','256k','-ar','48000','-metadata:s:a:0','language=rus','-metadata:s:a:0','title=Стерео · звук игры','-movflags','+faststart',out]
    run(*args)
    result=probe(out)
    vid,aud=result['streams'][:2]
    assert len(result['chapters'])==len(chapters)
    assert int(vid['nb_frames'])==total
    assert abs(float(vid['duration'])-total/60)<.001
    assert abs(float(aud['duration'])-total/60)<.001
    assert aud['channels']==2 and aud['sample_rate']=='48000'
    print(f"{name} · {len(chapters)} chapters · {vid['duration']} sec · {vid['avg_frame_rate']} · {out.stat().st_size/1048576:.1f} MiB")
    index={'title':title,'file':out.name,'length':float(vid['duration']),'chapters':[{'label':label,'time':start/60} for start,label in chapters]}
    (root/'Kit'/(name+'.json')).write_text(json.dumps(index,ensure_ascii=False,indent=2))
if __name__=="__main__":
    master(sys.argv[1],sys.argv[2],sys.argv[3:])
