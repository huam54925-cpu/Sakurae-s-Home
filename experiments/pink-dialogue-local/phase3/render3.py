"""Build a standalone offline file with no network dependencies or private prompts."""
from common import *
def render(data,target=ROOT/'reader.html'):
    html=(ROOT/'reader.in.html').read_text('utf8')
    need(html.count('@@DATA@@')==1,'reader marker')
    blob=json.dumps(data,ensure_ascii=False,separators=(',',':')).replace('<','\\u003c').replace('>','\\u003e').replace('&','\\u0026')
    write_text(target,html.replace('@@DATA@@',blob))
if __name__=='__main__':render(read(RUN/'reader.json'))
