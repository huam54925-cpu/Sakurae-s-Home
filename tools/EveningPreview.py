"""Bundle raw Unity screenshots and the three silent TV clips into a local review page."""
from pathlib import Path
from base64 import b64encode
from html import escape

root = Path(__file__).resolve().parents[1]
out = root / "Builds" / "小粉的家-1.4.0-画面预览.html"
def data(p, mime):
    return "data:" + mime + ";base64," + b64encode(p.read_bytes()).decode("ascii")

sections = [
    ("desk", "01", "卧室里的大屏幕", "粉色卧室　／　镜头　／　去书桌", [
        ("ComputerTall", "拉开转椅", "原来的显示器、键盘、鼠标和转椅。"),
        ("ClearTall", "留出画面", "点净屏收起操作，底部可以恢复。"),
        ("Rabbit", "玩一局", "小粉会在键盘和鼠标之间换手。")]),
    ("ticket", "02", "两张手绘车票", "客厅坐下聊天　／　卧室盖章　／　回沙发检票", [
        ("Sofa", "把沙发当车厢", "抱着枕头、披着毯子也能聊天。"),
        ("TicketTall", "挑一个印章", "阅读和选择时，活动进度暂停。"),
        ("TicketDeskTall", "亮着灯的家", "这次选了回家和花朵印章。")]),
    ("television", "03", "沙发上的电影时间", "休息　／　坐沙发　／　看电视　／　换节目", [
        ("RainyLastTrainTall", "雨夜末班车", "暖灯照着雨水里的倒影。"),
        ("BakeryMorningTall", "面包店的早班", "等一等，最小的那只也鼓起来了。"),
        ("MoonAquariumTall", "月光水族馆", "一前一后，向月光游去。")]),
    ("evening", "04", "灯还亮着", "观察模式　／　去今晚　／　晚点睡", [
        ("LampTall", "一盏台灯", "观察时可独立开关书桌灯。"),
        ("TVTall", "一起看电视", "节目和屏幕光随换台切换。"),
        ("FaceTV", "回头看看", "跟随模式可以在小粉和电视间切换视角。")])
]
header="""<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>小粉的家 · 灯还亮着</title>
<style>
*{box-sizing:border-box}body{margin:0;background:#fcf6ee;color:#412939;font:16px/1.65 "Microsoft YaHei",sans-serif}
main,nav div{width:min(1080px,91vw);margin:auto}header{padding:54px 0 30px}h1,h2,h3,p{margin:0}
h1,h2{font-family:"Noto Serif SC",serif;color:#792e50;line-height:1.35}h1{font-size:clamp(36px,5vw,66px);margin:10px 0}header p,section>p{color:#805b69}
b{font-size:13px;letter-spacing:.14em;color:#a83b65}nav{position:sticky;top:0;background:#fcf6eef5;border-block:1px solid #e2cec8;z-index:2}
nav div{display:flex;gap:26px;white-space:nowrap;overflow:auto}a{color:#77344d;text-decoration:none;padding:12px 0}a:hover{color:#cd3b76}
section{scroll-margin-top:54px;padding:48px 0 12px}h2{font-size:30px}h2 span{font:italic 24px Georgia;color:#c16184;margin-right:16px}
.grid{display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:20px;margin-top:22px}article{min-width:0}
button{cursor:zoom-in;border:0;background:none;padding:0;width:100%}img,video{width:100%;border-radius:19px;display:block;box-shadow:0 6px 14px #613d4410}
h3{font-size:18px;margin-top:10px;color:#663347}article p{font-size:14px;color:#785465}footer{font-size:13px;margin:48px 0;color:#876978}
dialog{border:0;background:transparent;padding:0;max-height:98vh}dialog img{max-height:94vh;width:auto;max-width:96vw;cursor:zoom-out}dialog::backdrop{background:#271520e6}
@media(max-width:680px){.grid{display:flex;overflow-x:auto;scroll-snap-type:x mandatory;gap:15px;padding-bottom:14px}article{flex:0 0 82%;scroll-snap-align:center}nav div{gap:20px}h2{font-size:25px}section{padding-top:32px}header{padding:32px 0 24px}}
</style><main><header><b>小粉的家　/　1.4.0</b><h1>灯还亮着</h1><p>给小粉选个终点站，陪她画完车票。等到晚上，再一起看一班车经过。</p></header></main>
<nav><div><a href="#desk">卧室</a><a href="#ticket">车票</a><a href="#television">沙发</a><a href="#evening">夜晚</a><a href="#films">播放短片</a></div></nav>
<main>"""
page=[header]
for anchor,num,title,desc,cards in sections:
    page.append(f'<section id="{anchor}"><h2><span>{num}</span>{title}</h2><p>{desc}</p><div class="grid">')
    for key,name,caption in cards:
        src=data(root/'Audit'/'SeasonViews'/('Care140'+key+'.png'),"image/png")
        page.append(f'<article><button title="放大查看"><img loading="lazy" src="{src}" alt="{escape(name)}"></button><h3>{name}</h3><p>{caption}</p></article>')
    page.append('</div></section>')
page.append('<section id="films"><h2><span>05</span>电视节目</h2><p>播放已接入游戏的静音循环短片。</p><div class="grid">')
for key,name,duration in zip(["RainyLastTrain","BakeryMorning","MoonAquarium"],["雨夜末班车","面包店的早班","月光水族馆"],["9.58","9.17","9.46"]):
    src=data(root/"Source"/(key+".mp4"),"video/mp4")
    page.append(f'<article><video controls muted loop playsinline preload="metadata" src="{src}"></video><h3>{name}</h3><p>720p　·　24 fps　·　{duration} 秒</p></article>')
page.append("""</div></section><footer>Unity 编辑器渲染预览　/　点图片可放大，手机左右滑动可切换同组画面。</footer></main>
<dialog id="zoom"><img alt=""></dialog><script>
const zoom=document.querySelector('dialog');document.querySelectorAll('button').forEach(b=>b.onclick=()=>{zoom.firstChild.src=b.firstChild.src;zoom.firstChild.alt=b.firstChild.alt;zoom.showModal()});
zoom.onclick=()=>zoom.close();document.querySelectorAll('video').forEach(v=>v.onplay=()=>document.querySelectorAll('video').forEach(w=>{if(w!==v)w.pause()}));
</script></html>""")
out.write_text(''.join(page),encoding="utf-8")
print(out,out.stat().st_size)
