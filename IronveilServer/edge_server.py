"""Private playtest server. Run python edge_server.py --help for options."""
import argparse
import asyncio
from contextlib import suppress
from itertools import count
import json
from pathlib import Path
import secrets
from aiohttp import web, WSMsgType
from duel import Room, Player, STEP, CAST, RULES

def appearance(value,default=0):
    return value if type(value) is int and 0<=value<12 else default

class Server:
    def __init__(self,seconds=45):
        self.rooms={}
        self.clients={}
        self.echoes={}
        self.ids=count(1)
        self.seconds=seconds
    async def handler(self,req):
        if len(self.clients)>=48:
            raise web.HTTPServiceUnavailable()
        sock=web.WebSocketResponse(heartbeat=15,max_msg_size=2048)
        await sock.prepare(req)
        pid=next(self.ids)
        room=None
        try:
            hello=json.loads(await sock.receive_str(timeout=8))
            if not isinstance(hello,dict) or hello.get('v')!=RULES:
                raise ValueError("Version mismatch. Update to v1.9.")
            code=str(hello.get('room','')).upper().strip()
            mode=hello.get('mode','room')
            if mode not in ('shared','party','bot','story','room','join','quick'):
                raise ValueError('Unknown mode')
            if mode=='join' and not code:raise ValueError('Enter a room code')
            if code and mode not in ('room','join'):raise ValueError('Unexpected room code')
            if mode=='quick':
                code=next((c for c,r in self.rooms.items() if r.quick and r.phase=='lobby' and len(r.players)==1),'')
            if code:
                if code not in self.rooms:
                    raise ValueError('Unknown room code')
                room=self.rooms[code]
                if room.quick != (mode=='quick') or room.kind!='room':raise ValueError('Private session')
            else:
                if len(self.rooms)>=8:
                    raise ValueError('Server busy')
                while True:
                    code=''.join(secrets.choice('ACDEFGHJKMNPQRTUVWXYZ2346789') for _ in range(5))
                    if code not in self.rooms:
                        break
                room=self.rooms[code]=Room(code,self.seconds,vitality=True)
                room.quick=mode=='quick'
            player=Player(pid,hello.get('name','Guest'))
            player.look=appearance(hello.get('look'))

            room.join(player)
            self.clients[pid]=sock
            if room.owner==pid and mode in ('bot','shared','party','story'):
                room.story=mode=='story'
                room.coach=mode=='bot' and hello.get('coach') is True
                if mode=='party':room.target=1
                shared=mode in ('shared','party')
                room.local('shared' if shared else 'bot','easy' if room.coach else hello.get('difficulty','easy'))
                peer=room.players[-1]
                peer.look=appearance(hello.get('other'),(player.look+1)%4)
                peer.name=Player(-1,hello.get('guest','Player 2')).name if shared else CAST[peer.look%4]
            if room.quick and len(room.players)==2:room.start()
            now=asyncio.get_running_loop().time
            window=now()
            n=0
            async for msg in sock:
                if msg.type!=WSMsgType.TEXT:
                    break
                if now()-window>=1:
                    n=0
                    window=now()
                n+=1
                if n>100:
                    break
                cmd=json.loads(msg.data)
                if not isinstance(cmd,dict):
                    break
                probe=cmd.get('probe')
                if type(probe) is int and 0<probe<=2147483647:
                    self.echoes[pid]=probe
                    if len(cmd)==1:
                        continue
                if cmd.get('start') is True:
                    room.request(pid)
                elif room.phase=='fight':
                    player.accept(cmd,room.tick)
                    if room.kind=='shared':room.players[-1].accept(cmd.get('second'),room.tick)
        except (ValueError,TypeError,asyncio.TimeoutError,RecursionError) as error:
            if not sock.closed:
                await sock.send_json({'error':str(error)[:100] or 'Invalid request'})
        finally:
            self.clients.pop(pid,None)
            self.echoes.pop(pid,None)
            if room and pid in room.players:
                room.leave(pid)
                if not room.owner:
                    self.rooms.pop(room.code,None)
            await sock.close()
        return sock
    async def send(self,pid,ws,data):
        try:
            await asyncio.wait_for(ws.send_str('{"me":'+str(pid)+',"echo":'+str(self.echoes.get(pid,0))+','+data[1:]),timeout=.2)
        except (asyncio.TimeoutError,ConnectionError,RuntimeError):
            await ws.close()
    async def loop(self):
        clock=asyncio.get_running_loop().time
        due=clock()
        frame=0
        while True:
            frame+=1
            sends=[]
            for room in list(self.rooms.values()):
                room.step()
                if frame%2==0:
                    data=json.dumps(room.state(),separators=(',',':'))
                    for pid in room.players:
                        if pid in self.clients:
                            sends.append(self.send(pid,self.clients[pid],data))
            if sends:
                await asyncio.gather(*sends,return_exceptions=True)
            due=max(due+STEP,clock()-.15)
            await asyncio.sleep(max(0,due-clock()))
    async def lifecycle(self,app):
        task=asyncio.create_task(self.loop())
        yield
        task.cancel()
        with suppress(asyncio.CancelledError):
            await task
    async def shutdown(self,app):
        await asyncio.gather(*(s.close() for s in list(self.clients.values())),return_exceptions=True)
    def app(self,folder=None):
        app=web.Application()
        app.cleanup_ctx.append(self.lifecycle)
        app.on_shutdown.append(self.shutdown)
        app.router.add_get('/ws',self.handler)
        async def health(req):
            return web.json_response(dict(game='Ironveil - The Four Paths',version='1.9',rules=RULES,rooms=len(self.rooms),online=len(self.clients)))
        app.router.add_get('/health',health)
        if folder:
            folder=Path(folder).resolve()
            if not (folder/'index.html').is_file() or not (folder/'Build').is_dir():
                raise ValueError('Choose the Unity Web output folder with index.html and Build/')
            async def index(req):
                return web.FileResponse(folder/'index.html')
            app.router.add_get('/',index)
            app.router.add_static('/',folder,show_index=False)
        return app

if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('--host',default='127.0.0.1')
    parser.add_argument('--port',type=int,default=8777)
    parser.add_argument('--seconds',type=int,choices=range(15,121),metavar='15..120',default=45)
    parser.add_argument('--web',help='Dedicated, uncompressed Unity Web build output directory')
    args=parser.parse_args()
    web.run_app(Server(args.seconds).app(args.web),host=args.host,port=args.port)
