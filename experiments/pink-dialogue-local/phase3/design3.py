"""Parse original premises & game buttons. Only Gemma supplies speech."""
from common import *
import re,collections
THEMES=['屋里的小时光','沿湖散步','偏不告诉你','我们之间','夜里的想象']
CATEGORIES=['日常','散步','玩笑','默契','夜话']
LOCATIONS={
'桌':'粉色房间的书桌|午后|书桌|安静 规律轻响|小钟在安静的书桌旁轻响',
'床':'粉色卧室床边|清晨|床边|晨光|刚到清晨',
'毯':'卧室圆地毯旁|黄昏|地毯|雨后 斜照天光 地毯或摆件|雨后天光斜照圆地毯',
'灯':'粉色房间的台灯旁|夜间|台灯旁|单盏暖灯 玻璃或釉面|只亮着玻璃罩的小暖灯',
'台':'粉色房间的小桌前|白天|矮桌|白天|两人在小桌前',
'晨':'粉色卧室镜前|清晨|镜前|早起|早起整理东西',
'窗':'粉色房间窗边|午后|窗边|白天|两人在窗边',
'茶':'卧室窗边小桌|午后|窗边桌|热饮 斜射日光 暗背景|日光斜照着深色窗框前的热茶',
'夜桌':'粉色房间小桌旁|夜间|桌面|热饮 浅色或透明杯 台灯直射|台灯照着浅色的温水杯',
'早茶':'粉色房间矮桌旁|早晨|矮桌|早晨|早饭时间',
'夜床':'粉色卧室床边|夜间|床边|夜晚|睡前还没有关灯',
'桥':'湖边小木桥|清晨|小木桥|跨水木桥 可见落叶或水纹|桥下水纹清晰',
'湖':'湖岸草坡|午后|湖岸草坡|湖面开阔 微风 水面反光|开阔的湖面有微风和反光',
'椅':'湖滨步道歇脚处|傍晚|湖滨歇脚位|可见空木椅 慢走|两人在空木椅旁慢走',
'栈':'湖边木栈道|黄昏|栈道|木板|两人在木栈道上',
'樱':'樱树下的湖畔小径|午后|水岸小径|春 樱花季 花枝或落瓣 远水|春天樱花开了，远处是湖',
'门':'鸟居外侧的石阶|白天|鸟居外石阶|鸟居 石阶 外侧停步|两人停在鸟居外的石阶上',
'园':'小公园步道|日落|小公园步道|天色渐暗 低路灯已亮 风凉|低路灯已亮，晚风有点凉',
'花':'小公园花架下|清晨|花架|早晨|两人在花架下',
'径':'湖畔小径|午后|水岸小径|远水|散步时停在湖边小径上',
'夜窗':'粉色卧室窗边|夜间|窗边|夜晚|两人在屋里，窗外天黑了',
'雨':'粉色房间窗边|夜间|窗边|雨夜 室内暖|夜里正在下雨，两人在室内',
'梦':'粉色卧室床沿|夜间|床边|梦醒|小粉刚醒，以下奇事只在梦中发生，朋友在旁',
'静':'粉色房间地毯上|夜间|地毯|安静|小粉本来独处，现在朋友已经来了',
'玩':'粉色房间的地毯上|午后|地毯|玩耍|两人坐在地毯上',
}
def plan(reserve=False):
    scenes=[];batch=0
    extras={int(line.split('|')[0]):line.split('|',1)[1] for line in (ROOT/'reserve.txt').read_text('utf8').splitlines() if line and not line.startswith('#')} if reserve else {}
    for line in (ROOT/'plan.txt').read_text('utf8').splitlines():
        if re.fullmatch(r'# 0[1-5]',line):batch=int(line[-1])
        if not line or line.startswith('#'):continue
        i=len(scenes)+1
        if i in extras:line=extras[i]
        title,loc,facts,want,keys,*rest=line.split('|')
        need(len(rest) in (3,4),title)
        code,_,season=loc.partition('@')
        place,when,location,tags,beat=LOCATIONS[code].split('|')
        sid=('ph3_r%03d' if i in extras else 'ph3_%03d')%i
        branches=[]
        for letter,v in zip('abc',rest[:3],strict=True):
            label,intent,guide=v.split('/')
            need(0<len(label)<=8 and guide and intent,title+' '+label)
            branches.append(dict(id=sid+'_'+letter,label=label,player=label if label[-1] in '？！。' else label+'。',intent=intent,guide=guide))
        need(len({b['label'] for b in branches})==3 and batch==len(scenes)//25+1,sid)
        tone='play' if batch==3 else 'near' if batch==4 else 'image' if batch==5 else 'share'
        scenes.append(dict(id=sid,theme=batch,title=title,category=CATEGORIES[batch-1],place=place,
            time=when,season=season or ('春' if code=='樱' else '不限'),location=location,state=tags.split(),beat=beat,
            facts=facts+'。',want=want+'。',cue=want,tone=tone,anchors=keys.split(','),branches=branches,
            memory=rest[3] if len(rest)==4 else None))
    for key in ('title','facts','cue','id'):need(len({s[key] for s in scenes})==len(scenes),key)
    return scenes

SCOPE=dict(old.SCOPE,batch='phase3-local-only',allow_training=False,permanent_rag=False)
need(old.SCOPE==read(P2/'run/scope.json'),'RAG scope changed')
def make(s,b,n,opening=None,repair=''):
    # Keep reviewed retrieval, roles, seed independence and one-story context.
    j=old.make(s,b,n,opening,repair=repair)
    trace=j['retrieval']
    need(trace['source']=='kept' and len({old.REV[k]['group_id'] for k,_ in trace['dialogue']})==len(trace['dialogue'])<=2,j['key'])
    need(all(k in old.EXAMPLES for k,_ in trace['dialogue']),j['key'])
    trace['scope']=SCOPE['batch']
    msg=j['messages'][-1]
    extra='\n现场中的小粉就是你本人。自然短句，用中文标点，不加引号。'
    if s['season']!='不限':extra+='当前季节是'+s['season']+'季。'
    if b:
        extra+='只接眼前这个选择，别重复自己开场的话。'+b['guide']+'。'
    else:
        extra+='让朋友一听就知道你指什么。明确说到'+ '或'.join(s['anchors'])+'。'
        if s['location']=='床边' and '梦醒' in s['state']:extra+='说清楚是在做梦。'
    if s['id'].startswith('ph3_r'):
        extra+='请直接切入要点。禁用好像、仿佛。不要用那、好吧、好呀、嗯、是吗、你看起头。疑问句用问号，陈述句用句号。'
        if b:extra+='开口就是你的回答。'+b['guide']+'。'
    msg['content']+=extra
    j.update(kind='raw',seed=seed(j['key']),params=ENGINE['params'])
    if '本稿只准用问号结尾' in repair or '请使用句号结尾' in repair:
        end='？' if '本稿只准用问号结尾' in repair else '。'
        j['params']=dict(ENGINE['params'],grammar='root ::= [一-龥，]{5,26} "'+end+'"\n')
    return j
