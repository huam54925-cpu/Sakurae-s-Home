"""Deterministic filters shared by selection, cold replay and feedback checks."""
from common import *
import re, collections, unicodedata, difflib
from functools import lru_cache
LAB=Path(os.getenv('PINK_LAB',ROOT.parents[4]/'PinkDialogueLab'))
GAME=Path(os.getenv('PINK_GAME',ROOT.parents[3]/'Sakurae-s-Home'))
ASSETS=GAME/'Assets'
BUILTIN=ASSETS/'Resources/Words/First.json'
FONTS=[ASSETS/'Resources/Typography/SerifSC.ttf',ASSETS/'Fonts/NotoSansSC.ttf']
BANNED=re.compile(r'邻[居里]|隔壁|小区|居民|居委|街道办|物业|快递|驿站|外卖|网购|群聊|社区|客服|老板|同学|老师|妈妈|爸爸|爸妈|奶奶|爷爷|姐姐|哥哥|妹妹|弟弟|同事|大家|人群|游客|路人|店员|客人|神社|祭祀|参拜|许愿|平台|下单|优惠|直播|网友|打卡|点赞|关注我|热搜|粉丝|手机|微信|[他她]们|小粉|玩家|旁白|人工智能|模型|您|为你服务|很高兴为')
FORMAT=re.compile(r'^[\u3400-\u9fff，、。？！…～—]+[。？！…～]$')
MOODS=('樱花','微风','月光','温柔','轻轻','仿佛','暖暖','悄悄','好像','似的','安慰','时光','幸福','永远')
SKEPTICAL=('含糊','牵强','漏答','套话','啰嗦','矛盾','错位','偏题','别扭','越界')
def compact(t):return re.sub(r'[\W_]+','',unicodedata.normalize('NFKC',t)).lower()
def grams(t):return set(zip(t,t[1:]))
def filehash(p):return hashlib.sha256(p.read_bytes()).hexdigest()
@lru_cache(maxsize=1)
def charset():
    from fontTools.ttLib import TTFont
    maps=[]
    for path in FONTS:
        with TTFont(path,lazy=True) as font:maps.append(set(map(chr,font.getBestCmap())))
    return set.intersection(*maps)
def glyphs(t):return ''.join(sorted(set(t)-charset()))
@lru_cache(maxsize=1)
def history():
    source={};rows=[];topics=[]
    def add(name,key,t):
        rows.append((name+'/'+key,t))
    paths={'builtin':BUILTIN,'first':LAB/'pack.json','letters2':LAB/'runs/letters2/release/pack.json',
           'letters3':LAB/'runs/letters3/release/pack.json','gemma101':BASE/'gemma-pilot/pink-gemma-1.0.1.json'}
    for name,p in paths.items():
        source[name]=filehash(p)
        for s in read(p)['scenes']:
            topics.append((name+'/'+s['id'],s['title']))
            for i,x in enumerate([s]+s['choices']):add(name,s['id']+'_'+str(i),''.join(x['lines']))
    p=LAB/'corpus/metadata.jsonl';source['original']=filehash(p)
    for x in old.lines(p):add('original',x['id'],x['target'])
    p=P2/'author/selected.json';source['phase2']=filehash(p)
    for s in read(p)['scenes']:
        topics.append(('phase2/'+s['id'],s['title']))
        for x in [s['opening']]+s['branches']:add('phase2',x['id'],x['text'])
    source['fonts']={f.name:filehash(f) for f in FONTS}
    source.update(rows=len(rows),unique=len(set(compact(t) for k,t in rows)))
    return rows,topics,source
class Index:
    def __init__(self):
        self.exact={};self.index=collections.defaultdict(list);self.pool={}
        self.starts=collections.Counter();self.ends=collections.Counter();self.images=collections.Counter()
        for k,t in history()[0]:self.add(k,t,prior=True)
    def add(self,key,text,prior=False):
        v=compact(text)
        if not prior:
            self.starts[v[:3]]+=1;self.ends[v[-3:]]+=1
            self.images.update(m for m in MOODS if m in text)
        if not v or v in self.exact:return
        self.exact[v]=key
        g=grams(v);self.pool[key]=(v,g)
        for w in g:self.index[w].append(key)
    def matches(self,text):
        a=compact(text);g=grams(a)
        if a in self.exact:return [('完全重复',self.exact[a],1)]
        hits=[]
        for k,n in collections.Counter(k for w in g for k in self.index[w]).items():
            b,h=self.pool[k];dice=2*n/(len(g)+len(h))
            ratio=0
            if n>=2 and len(a)+len(b)>=12 and 2*min(len(a),len(b))/(len(a)+len(b))>=.83:
                sm=difflib.SequenceMatcher(None,a,b,autojunk=False)
                if sm.quick_ratio()>=.83:ratio=sm.ratio()
            if dice>=.75 or ratio>=.86:hits.append(('近似重复',k,round(max(dice,ratio),4)))
            elif (dice>=.64 and min(len(a),len(b))>=6) or ratio>=.83:hits.append(('相似待核',k,round(max(dice,ratio),4)))
        return hits
    def check(self,s,b,text,opening=None):
        hard=[];warn=[];v=compact(text)
        if not 4<=len(v) or len(text)>32:hard.append('长度异常')
        if len(text)>27:warn.append('偏长')
        if not FORMAT.fullmatch(text) or re.search(r'^[，、。？！～]|[，、。？！～]{2}|(?<!…)…(?!…)|…{3}|。.+。.+。',text):hard.append('中文标点或格式')
        if re.search(r'(.{2,5})\1\1|(.)\2\2\2',text):hard.append('内部循环')
        if glyphs(text):hard.append('字库缺字'+glyphs(text))
        m=BANNED.search(text)
        if m:hard.append('世界观或称呼'+m.group())
        if not b and not any(a in text for a in s['anchors']):hard.append('开场缺少主题'+s['anchors'][0])
        if not b and '梦醒' in s['state'] and '梦' not in text:hard.append('没有交代梦境')
        if ('夜间'==s['time'] and re.search(r'朝阳|夕阳|午后阳光|太阳正|阳光照|大白天',text) or
            s['time'] in ('白天','早晨','清晨','午后') and re.search(r'夜深|月光照|天黑了|深夜',text)):hard.append('时段冲突')
        indoor='房间' in s['place'] or '卧室' in s['place']
        if ('梦醒' not in s['state'] and ((indoor and re.search(r'脚下的湖水|咱们在桥|这座鸟居',text)) or
              (not indoor and re.search(r'躺在床|这张床|屋里的灯|这盏台灯',text)))):hard.append('地点冲突')
        if not s['memory'] and '梦醒' not in s['state'] and re.search(r'上次|还记得|咱们以前|小时候|去年|当年|那一年|那天我们|你送我的|你上回',text):hard.append('未授权往事')
        if not b and any('你的'+x in text and ('自己的'+x in s['facts'] or '小粉的'+x in s['facts']) for x in s['anchors']):hard.append('物主反转')
        if b:
            if v==compact(b['player']):hard.append('照抄按钮')
            if opening and v==compact(opening):hard.append('照抄开场')
            if b['intent']=='decline' and re.match('好[的呀哇啊啦]|那就交给你|可以呀|行呀',text) and not re.search('不|自己|还是|别',text):hard.append('应当拒绝')
            if b['intent']=='quiet' and re.search('快点|赶紧|快说',text):hard.append('违背停止意愿')
            if b['intent']=='praise' and re.match('你也?真[棒厉]|你真好看',text):warn.append('夸奖归属')
            if b['intent'] in ('ask','recall','taste') and len(v)<6:warn.append('回答过短')
            if re.search('谢谢你帮我|谢谢你给我|被你弄|你已经|你刚才把',text) and '还没' in s['facts']:warn.append('检查动作是否已发生')
        hits=self.matches(text)
        for typ,k,similarity in hits:
            (warn if typ=='相似待核' else hard).append(typ+' '+k)
        if self.starts[v[:3]]>=5:hard.append('高频开头'+v[:3])
        if self.ends[v[-3:]]>=5:hard.append('高频结尾'+v[-3:])
        if self.starts[v[:3]]>=3:warn.append('相同开头')
        if self.ends[v[-3:]]>=3:warn.append('相同结尾')
        for m in MOODS:
            if m in v and self.images[m]>=9:hard.append('意象频繁'+m)
        if any(x in text for x in ('一切都会','只要有你','听你的就','人生','治愈','珍惜当下','陪伴是','像极了','有你真好','尽管吩咐')):warn.append('套话')
        return dict(hard=hard,warnings=warn,matches=hits)
def inspect_plan(scenes):
    topics=list(history()[1]);similar=[];ids=set()
    for s in scenes:
        fields=[s['title'],s['place'],s['time'],s['category'],s['season'],*[b['label'] for b in s['branches']]]
        need(not glyphs(''.join(fields)),s['id']+' metadata '+glyphs(''.join(fields)))
        need(s['season'] in ('不限','春','夏','秋','冬') and len(s['title'])<=16 and len(s['place'])<=20,s['id'])
        need(not BANNED.search((s['facts']+s['want']+''.join(fields)).replace('小粉','')),s['id']+' premise')
        for key in [s['id']]+[b['id'] for b in s['branches']]:
            need(key not in ids and re.fullmatch('[a-z0-9_]+',key),key);ids.add(key)
        a=grams(s['title'])
        for key,title in topics:
            g=grams(title)
            if s['title']==title or (a and 2*len(a&g)/(len(a)+len(g))>=.65):similar.append([s['id'],key,title])
        topics.append((s['id'],s['title']))
    return similar
