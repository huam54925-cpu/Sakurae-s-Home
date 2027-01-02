from design import *
def html():
    data=read(RUN/'review.json')
    need(digest(data['stories'])==data['fingerprint'],'review payload changed')
    template=(ROOT/'reader.in.html').read_text('utf-8-sig')
    need(template.count('__DATA__')==1,'wrong template')
    payload=json.dumps(data,ensure_ascii=False,separators=(',',':')).replace('<','\\u003c')
    return template.replace('__DATA__',payload).encode('utf8')
if __name__=='__main__':(RUN/'reader.html').write_bytes(html())
