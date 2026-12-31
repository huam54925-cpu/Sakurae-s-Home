"""Build the local reader from Unity test captures, with original PNGs embedded."""
import base64
import html
import struct
from pathlib import Path

project = Path(__file__).resolve().parents[1]
audit = project / 'Audit'
views = audit / 'SeasonViews'
poems = sorted((audit/'Poems').glob('Xiaofen-*.png'))[-2:]
assert len(poems) == 2
panels = [
    ('Poem', '共写三行诗', '小粉写下第一行。你选「花瓣」「口袋」或「小路」，就能读到不同的结尾。', '言叶 / 拾遗册 / 共写一首'),
    ('Branch', '从上次那句话接着聊', '轻点台词看完这一句，长按把它收进拾遗册。下次从回忆里找到原来的选择，还能继续问下去。', '言叶 / 回忆 / 接着聊'),
    (views/'CarePhone.png', '小粉的手机', '从桌面点第二枚花朵图标，翻开言叶。轻点日记卡片，也可以直接读她最近写下的话。', '手机 / 言叶'),
    (views/'CareDiary.png', '在日记旁边', '日记会自动记录旅行和照顾的片段。你自己挑出的台词和诗句，另收在右上方的拾遗册里。', '手机 / 日记 / 拾遗册'),
    ('Trip', '记下沿途的小事', '给旅行留下一句手记。想把某一页带走，点「导出诗笺」就能存成图片。', '言叶 / 回忆 / 看旅行'),
    (poems[1], '一张旅行诗笺', '这是从游戏里导出的原图。左下角记着季节和目的地，右边留一张风景。', '旅行回忆 / 导出诗笺'),
    (poems[0], '把春天装进口袋', '诗句保留原来的停顿和换行。纸上印着收藏时间和当时的房间。', '拾遗册 / 导出诗笺'),
    (views/'CareTabs.png', '翻一页话题', '常聊、玩乐和故事各有一页。想一起做点什么，就点左下角的花。', '话题 / 一起'),
    ('Together', '今天一起做什么', '可以翻书、泡茶，或去湖边许个愿。左右划一下，切换摆件与光照。', '话题 / 一起 / 一起做'),
    ('Decor', '给小物件换个位置', '在阳光房拖一拖沙发上的毛球和明信片。点「摆回原处」，就能恢复这个房间的摆放。', '话题 / 一起 / 摆一摆'),
    ('Quiet', '安静待一会儿', '收起菜单，镜头仍能移动。陪伴期间暂停季节和照顾计时，想聊天时再回来。', '话题 / 一起 / 安静陪伴'),
    ('Packs', '带一本新的言叶回来', '初集已装好。新篇可以用系统文件选择器导入，支持 JSON、JSONL、JSONL.GZ 和 TXT。', '言叶 / 对话包 / 导入文件'),
]
slides = []
for i, (id_, title, text, route) in enumerate(panels):
    shot = id_ if isinstance(id_, Path) else views / ('CareWords' + id_ + '.png')
    png = shot.read_bytes()
    assert png.startswith(b'\x89PNG\r\n\x1a\n')
    w,h = struct.unpack('>II',png[16:24])
    assert (w,h) in ((720,1280),(1080,1600))
    data = base64.b64encode(png).decode('ascii')
    slides.append(f'''<article {"" if i==0 else "hidden"}><figure><img width="{w}" height="{h}" alt="{html.escape(title)}" src="data:image/png;base64,{data}"></figure>
    <section><small>小粉的家　/　1.2.0</small><h1>{title}</h1><p>{text}</p><div class="route">{route}</div></section></article>''')
page = '''<!doctype html><html lang="zh-Hans"><head><meta charset="UTF-8">
<meta name="viewport" content="width=device-width,initial-scale=1,viewport-fit=cover">
<meta http-equiv="Content-Security-Policy" content="default-src 'none'; img-src data:; style-src 'unsafe-inline'; script-src 'unsafe-inline'; base-uri 'none'">
<title>小粉的家 · 言叶与触感</title>
<style>
*{box-sizing:border-box}body{margin:0;background:#faf4ec;color:#482b39;font:16px/1.9 "PingFang SC","Microsoft YaHei",sans-serif}
main{margin:auto;max-width:1060px;padding:clamp(14px,4vh,54px) 5%}header,nav{display:flex;align-items:center;justify-content:space-between}
header{padding-bottom:14px;border-bottom:1px solid #eed5ce}b,small{color:#a33a5f;letter-spacing:.12em}header span{font-size:13px;color:#865f68}
article{display:grid;grid-template-columns:47% 1fr;gap:7%;align-items:center;padding:4vh 0}article[hidden]{display:none}
figure{margin:0;display:grid;place-items:center}img{display:block;width:auto;height:auto;max-height:69vh;max-width:100%;border-radius:18px;box-shadow:0 9px 36px #6b2d451f}
h1{margin:.55em 0 0;font:500 clamp(27px,3.1vw,44px)/1.4 "Songti SC","Noto Serif CJK SC","Source Han Serif SC","STSong","SimSun",serif}
p{max-width:23em;color:#704a56}.route{border-left:3px solid #d17f95;padding-left:13px;font-size:14px;color:#913858;margin-top:24px}
nav{justify-content:center;gap:22px}button{font:inherit;border:1px solid #d0a2ab;background:#fffcf9;color:#8d3352;cursor:pointer;border-radius:30px;min-width:106px;padding:5px 19px}button:last-child{color:white;background:#a33a5f;border-color:#a33a5f}
button:focus-visible{outline:3px solid #80536e;outline-offset:4px}output{font-variant-numeric:tabular-nums;color:#914358}
@media(max-width:650px){main{padding:14px 5%}article{display:flex;flex-direction:column;gap:8px;padding:14px 0 22px}img{max-height:53vh;border-radius:11px}section{width:100%}small{display:none}h1{margin:0;font-size:25px}p,.route{font-size:14px;margin:8px 0 0}nav{gap:15px}button{min-width:88px;padding:5px 11px}}
</style></head><body><main>
<header><b>言叶与触感</b><span>Unity 画面与诗笺原图</span></header>
''' + '\n'.join(slides) + '''
<nav aria-label="翻页"><button id="prev">上一页</button><output aria-live="polite"></output><button id="next">下一页</button></nav>
</main><script>
const pages=[...document.querySelectorAll("article")];let index=0;
function turn(d){index=(index+d+pages.length)%pages.length;pages.forEach((p,i)=>p.hidden=i!==index);document.querySelector("output").textContent=(index+1)+" / "+pages.length}
document.querySelector("#prev").onclick=()=>turn(-1);document.querySelector("#next").onclick=()=>turn(1);
addEventListener("keydown",e=>{if(e.key==="ArrowRight")turn(1);if(e.key==="ArrowLeft")turn(-1)});
let x=0,y=0;addEventListener("touchstart",e=>{x=e.touches[0].clientX;y=e.touches[0].clientY},{passive:true});
addEventListener("touchend",e=>{let t=e.changedTouches[0],dx=t.clientX-x;if(Math.abs(dx)>55&&Math.abs(dx)>1.6*Math.abs(t.clientY-y))turn(dx<0?1:-1)},{passive:true});turn(0);
</script></body></html>'''
file=project/'Builds'/'小粉的家-1.2.0-画面预览.html'
file.write_text(page,encoding='utf-8')
print(file.name, len(slides), file.stat().st_size)
