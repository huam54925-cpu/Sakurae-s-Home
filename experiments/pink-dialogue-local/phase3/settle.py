"""Resolve only documented, verifiable multi-draw alerts. Keep all other risks in the author queue."""
from batch3 import *
from copy import deepcopy
# Text tests describe a factual or intent constraint, not replacement speech.
EVIDENCE={
'010c':('不全.*透透气','承认有点懒，并解释给被子透气的理由。'),
'011c':('剥完.*给你','先剥完再分给朋友，先后顺序正确。'),
'012o':('蓝.*没.*干','点明蓝色色块尚未干，后续三支均复查。'),
'030c':('走得轻','听取轻声走路的提议，动作属于小粉。'),
'054a':('猜.*没','朋友猜中空罐，回答明确肯定。'),
'063o':('我.*画小鸟.*笔尖.*抬','画的是鸟，提起来的是笔。三支随开场复评。'),
'070b':('偷看.*瞎猜','否认偷看，没有把猜测说成已猜中。'),
'071c':('凭自己.*赢','拒绝让分，明确想凭实力取胜。'),
'088b':('一只.*鹅','说出自己的云朵联想，量词正确。'),
'089c':('凭实力赢','回绝放水，没有把让分误读成自己认输。'),
'090o':('陪我.*五分钟.*？','明确提出再陪五分钟的请求，使用问号。'),
'090b':('路上小心','接受朋友现在离开，未用压力挽留。'),
'093c':('现在.*秋天','没有虚构对方同意明春一定回访。'),
'108b':('不害怕.*奇怪','同时说明不害怕和觉得奇怪。'),
'111a':('不记得','不知道伞主人，没有编造归属。'),
'114b':('不记得多少','承认数乱了，不虚构具体数目。'),
'114c':('说说话','接住想聊天的提议，没有要求沉默。'),
'122c':('页.*没看完','明确当前阅读进度，没有添加书的内容。'),
'125a':('晚安','对朋友道晚安，主客体正确。')}
def settle(rt,source):
    from closeout import finish
    result=finish(rt,source,"frequency.tsv")
    for s in result:
        for i,x in enumerate(s['slots']):
            z=selected(x)
            if x['risks']!=['多轮补抽'] or z['score']['grade']!='S' or z['risk'] or z.get('exclude'):continue
            b=s['branches'][i-1] if i else None
            q=score(rt,'confirm-'+x['id'],s,b,s['slots'][0]['text'] if b else '',[z])[z['key']]
            test,reason=EVIDENCE.get(x['id'][4:].replace('_',''),('',''))
            approved=bool(test and re.search(test,x['text']) and not q['veto'] and q['grade']=='S' and
               q['tags'][0:2]==['切题','一致'] and q['tags'][3]=='自然' and not z['hard'] and not z['final_check']['hard'] and
               not z['final_check']['matches'] and not z['warnings'])
            x['extra_check']=dict(score=q,passed=approved,reason=reason if approved else '仍留在作者复核清单。')
            if approved:
                x['previous_alerts']=x['risks'];x['risks']=[];x['state']='auto_selected'
                x['reason']+='。单句独立复评与代理复查一致。'+reason
    return result
def main():
    with Runtime('verify') as rt:
        data=settle(rt,read(RUN/'after-sample.json'))
        save(RUN/'selected.json',data)
        print('pending',sum(x['state']=='pending' for s in data for x in s['slots']))
        print('resolved',[x['id'] for s in data for x in s['slots'] if x.get('previous_alerts')])
if __name__=='__main__':main()
