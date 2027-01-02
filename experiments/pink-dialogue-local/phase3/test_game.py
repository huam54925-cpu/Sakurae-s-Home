"""Compile the unedited game's WordPackCodec, Store and Checks with existing Unity serialization stubs."""
from rules import *
import shutil, subprocess
def run(smoke=False, *, packs=ROOT/'packs', report=RUN/'game-tests.json'):
    check=PRIVATE/'checker'
    check.mkdir(exist_ok=True,parents=True)
    ref=LAB/'runs/letters3/checker'
    copies=[ASSETS/'Scripts'/n for n in ['DialogueData.cs','WordPackCodec.cs','WordPackChecks.cs','WordPacks.cs']]
    copies.extend([BUILTIN,ROOT/'PackTest.cs',ref/'global.json',ref/'Stubs.cs',ref/'TestWords.csproj'])
    for p in copies:shutil.copyfile(p,check/p.name)
    write_text(check/'NuGet.Config','<configuration><packageSources><clear/></packageSources></configuration>')
    env=dict(os.environ,DOTNET_CLI_TELEMETRY_OPTOUT='1',DOTNET_NOLOGO='1')
    def command(*args):
        result=subprocess.run(['dotnet',*map(str,args)],cwd=check,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,env=env)
        print(result.stdout.decode('utf-8','replace'))
        result.check_returncode()
        return result.stdout.decode('utf-8','replace')
    command('build','-c','Release','--configfile','NuGet.Config')
    files=[BASE/'gemma-pilot/pink-gemma-1.0.1.json',packs/'phase3.json',
            *[packs/f'batch-{i:02}.json' for i in range(1,6)]]
    result=command('bin/Release/net9.0/TestWords.dll',*([] if smoke else files))
    if not smoke:
        need(result.count('reject-duplicate')==6 and result.count('original 1.0.1 unchanged')==2,'missing checks')
        save(report,dict(passed=True,harness='dotnet 9 + local Unity stubs',
            hashes={p.name:filehash(p) for p in copies+files},output=result))
if __name__=='__main__':run('--smoke' in sys.argv)
