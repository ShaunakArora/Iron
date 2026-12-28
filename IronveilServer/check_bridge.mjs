// Optional integration check. Node 22+ uses its built-in WebSocket implementation.
// Simulate the Emscripten string helpers, while using the real .jslib and TCP connection.
import vm from 'node:vm';
import fs from 'node:fs';
import assert from 'node:assert/strict';
import { setTimeout as sleep } from 'node:timers/promises';
const bridge=fs.readFileSync(new URL('../Assets/Ironveil/Plugins/WebGL/EdgeSocket.jslib',import.meta.url),'utf8');
const url=process.argv[2]||'ws://127.0.0.1:8777/ws';
function client(name,room='',more={}){
  const lib={};
  const ctx={LibraryManager:{library:lib},Module:{},WebSocket,mergeInto:Object.assign,
    UTF8ToString:x=>x,lengthBytesUTF8:s=>Buffer.byteLength(s),_malloc:n=>Buffer.alloc(n),
    stringToUTF8:(s,buf)=>buf.write(s)};
  vm.runInNewContext(bridge,ctx);
  lib.EdgeOpen(url,JSON.stringify({v:7,name,room,look:room?11:6,...more}));
  return {
    send:o=>lib.EdgeSend(JSON.stringify(o)),
    async waitFor(fn){
      for(let i=0;i<500;i++){
        let packet=lib.EdgePoll();
        if(packet){let d=JSON.parse(packet.toString('utf8',0,packet.length-1));assert.ok(!d.error,d.error);if(fn(d))return d;}
        await sleep(10);
      }
      throw new Error('No matching frame');
    },
    close:()=>lib.EdgeClose()
  };
}
const a=client('One');
let b;
try {
  const lobby=await a.waitFor(d=>d.phase==='lobby');
  a.send({probe:255});
  assert.equal((await a.waitFor(d=>d.echo===255)).phase,'lobby');
  console.log('PASS: socket probe echo through the WebGL bridge.');
  b=client('Two',lobby.code);
  const peer=await b.waitFor(d=>d.players.length===2);
  assert.notEqual(lobby.me,peer.me);
  assert.equal(peer.rules,7);
  assert.equal(peer.coach,false);
  assert.equal(peer.vitality,true);assert.equal(peer.players[0].hp,120);
  assert.equal(peer.players[0].opening,0);
  assert.deepEqual(peer.players.map(p=>p.look),[6,11]);
  a.send({start:true,bots:false});
  const initial=await b.waitFor(d=>d.phase==='fight');
  const x=initial.players.find(p=>p.id===peer.me).x;
  b.send({x:-1,z:0,move:'kick'});
  await a.waitFor(d=>d.players.some(p=>p.id===peer.me && p.x<x && p.action==='kick'));
  await a.waitFor(d=>d.players.some(p=>p.id===peer.me && p.action==='idle'));
  b.send({jump:true,x:-1});
  await a.waitFor(d=>d.players.some(p=>p.id===peer.me && p.y>0.2));
  await a.waitFor(d=>d.players.some(p=>p.id===peer.me && p.y===0 && p.action==='idle'));
  b.send({move:'special'});
  await a.waitFor(d=>d.players.some(p=>p.id===peer.me && p.action==='sidekick'));
  await a.waitFor(d=>d.players[1].action==='idle');
  b.send({move:'dash',z:1});
  const dodge=await a.waitFor(d=>d.players[1].action==='dash');
  assert.ok(['drive','pull','slipL','slipR'].includes(dodge.players[1].evade));
  console.log('PASS: two sockets, lobby, peer movement, kick, jump, signature and directional dodge.');
} finally {a.close();b?.close();}


// Coach is an ordinary server match. Wait for a late, in-range kick, then answer.
// Allow several passes on a loaded desktop without changing the server tick rate.
const c=client('Coach test','',{mode:'bot',coach:true,other:2});
try {
  const ready=await c.waitFor(d=>d.phase==='fight');
  assert.ok(ready.coach);
  let replied=false, dodged=-999;
  await c.waitFor(d=>{
    const [me,bot]=d.players;
    if(bot.action==='kick' && bot.frames<=4 && bot.frames>=2 && d.tick-dodged>45 && me.dash===0){
      c.send({move:'dash'});dodged=d.tick;
    }
    if(me.opening>0 && !replied){assert.ok(me.slips>0);c.send({move:'jab'});replied=true;}
    return me.returns>0 && d.cue==='riposte';
  });
  console.log('PASS: real-time coach kick, perfect dodge, return cross and replicated score.');
} finally {c.close();}

const quickA=client('A','',{mode:'quick',look:0});
let quickB;
try {
  const lobby=await quickA.waitFor(s=>s.quick && s.phase==='lobby');
  quickB=client('B','',{mode:'quick',look:1});
  const a=await quickA.waitFor(s=>s.phase==='fight');
  const b=await quickB.waitFor(s=>s.phase==='fight');
  assert.equal(a.code,lobby.code);assert.equal(b.code,a.code);
  assert.notEqual(a.me,b.me);assert.equal(a.players.length,2);
  assert.equal(a.players[0].focus,25);
  quickA.send({x:1});quickB.send({x:-1});
  // As in the game, keep steering live while closing. The server drops stale axes.
  await quickA.waitFor(s=>{
    if(Math.abs(s.players[1].x-s.players[0].x)<1.35)return true;
    quickA.send({x:1});quickB.send({x:-1});return false;
  });
  quickB.send({x:0});
  for(let i=0;i<2;i++){
    quickA.send({x:0,move:'jab'});
    const contact=await quickA.waitFor(s=>s.players[0].focus>=25+(i+1)*14);
    assert.ok(contact.players[1].hp<120);
    await quickA.waitFor(s=>s.players[0].action==='idle');
  }
  quickA.send({move:'weapon',hp:1000});
  const art=await quickB.waitFor(s=>s.players[0].action==='tidecut');
  assert.equal(art.players[0].focus,3);assert.equal(art.players[0].hp,120);
  const hit=await quickB.waitFor(s=>s.cue==='tidecut');
  assert.equal(hit.players[1].hp,art.players[1].hp-27);
  console.log('PASS: automatic Quick Match, replicated health, focus spend and real-time River blade hit.');
}finally{quickA.close();quickB?.close();}
