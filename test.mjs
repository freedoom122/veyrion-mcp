// Run with node --test test.mjs. No real desktop access or model calls.
import test from 'node:test'
import assert from 'node:assert/strict'
import {once} from 'node:events'
import os from 'node:os'
import path from 'node:path'
import fs from 'node:fs'
import http from 'node:http'
import {spawnSync} from 'node:child_process'
import {fileURLToPath,pathToFileURL} from 'node:url'
import {setTimeout as delay} from 'node:timers/promises'

const tmp=fs.mkdtempSync(path.join(os.tmpdir(),'Veyrion tests '))
const script=path.join(tmp,'Veyrion.mjs')
fs.copyFileSync(fileURLToPath(new URL('./Veyrion.mjs',import.meta.url)),script)
process.env.OMNIROUTE_API_KEY='mock-only'
process.env.OMNIROUTE_MODEL='mock-model'
process.env.OMNIROUTE_MODEL_CODER='mock-coder'
process.env.LOCALAPPDATA=tmp
const api=await import(pathToFileURL(script))
const call=(name,args={})=>api.call(name,args,new AbortController())
test.after(()=>fs.rmSync(tmp,{recursive:true,force:true}))

test('stdio initialization, bad input, discovery and ping',()=>{
 const input=['{',...['initialize','tools/list','ping','unsupported'].map((method,id)=>JSON.stringify({jsonrpc:'2.0',id,method}))].join('\n')+'\n'
 const r=spawnSync(process.execPath,[script],{input,encoding:'utf8',timeout:15000})
 assert.equal(r.status,0,r.stderr)
 const [bad,init,list,ping,error]=r.stdout.trim().split('\n').map(l=>JSON.parse(l))
 assert.equal(bad.error.code,-32700)
 assert.equal(init.result.serverInfo.version,'4.0.0')
 assert.equal(list.result.tools.length,36)
 assert.equal(new Set(list.result.tools.map(t=>t.name)).size,36)
 assert.deepEqual(ping.result,{})
 assert.equal(error.error.code,-32601)
})
test('installer preflight, repeat install and customized server protection',()=>{
 api.selfTest()
 api.install()
 const target=path.join(tmp,'VeyrionMCP','server.mjs')
 assert.deepEqual(fs.readFileSync(target),fs.readFileSync(script))
 api.install()
 fs.writeFileSync(target,'local changes')
 assert.throws(()=>api.install(),/Unknown local version/)
 assert.equal(fs.readFileSync(target,'utf8'),'local changes')
})
test('reject invalid schemas, URL, paths and dimensions',async()=>{
 for(const [name,args] of [
  ['live_watch',{seconds:11}],['live_zoom',{x:-1,y:0,width:1,height:1}],
  ['read',{path:'relative'}],['read',{path:'C:\\nul'}],['browser',{url:'file:///c:/'}],
  ['browser',{url:'https://test:password@example.org/'}],['click',{x:0,y:0,foo:true}],
  ['swarm_start',{task:'hi',mode:'none'}],['software',{id:'-foo',action:'install'}],['constructor',{}]
 ])assert.throws(()=>api.validate(name,args))
 api.validate('read',{path:'C:\\Demo\\example.txt'})
 await assert.rejects(call('live_frame'),/live_open/)
})
test('file create, exclusive write, edit, tail, find and conflict',async()=>{
 const p=path.join(tmp,'hello.txt')
 const action=(n,args={})=>api.files(n,{path:p,...args},new AbortController().signal)
 await action('write',{text:'hello România\nline2\nline3'})
 await assert.rejects(action('write',{text:'duplicate'}),/EEXIST/)
 await action('edit',{before:'hello',after:'hi'})
 assert.equal(await action('read'),'hi România\nline2\nline3')
 await assert.rejects(action('edit',{before:'line',after:'new'}),/one match/)
 assert.equal(await action('tail',{lines:2}),'line2\nline3')
 assert.equal(await action('find_files',{path:tmp,query:'HELLO.TXT'}),p)
})
test('OmniRoute routing, progress, failure and cancellation',async t=>{
 let requests=0,active=0,peak=0,slow=false,failed=false
 const server=http.createServer(async(req,res)=>{
  assert.equal(req.headers.authorization,'Bearer mock-only')
  if(req.url==='/v1/models')return res.end('{"data":[]}')
  assert.equal(req.url,'/v1/chat/completions')
  let b=''
  for await(const part of req)b+=part
  const {messages,model}=JSON.parse(b)
  const role=messages[0].content.split('.')[0]
  if(role==='Coder')assert.equal(model,'mock-coder')
  if(role==='Manager')assert.match(messages[1].content,/Coder reply/)
  requests++
  peak=Math.max(peak,++active)
  await delay(slow?150:12);active--
  if(failed&&role==='Reviewer'){res.writeHead(429);res.end();return}
  res.end(JSON.stringify({choices:[{message:{content:role+' reply'}}]}))
 })
 server.listen(0,'127.0.0.1')
 await once(server,'listening')
 t.after(()=>{server.close();server.closeAllConnections()})
 process.env.OMNIROUTE_BASE_URL='https://example.invalid'
 assert.match(await api.probe(),/loopback/)
 process.env.OMNIROUTE_BASE_URL='http://127.0.0.1:'+server.address().port
 assert.match(await api.probe(),/reachable/)
 assert.equal(requests,0)
 const counts=[]
 for(const full of [false,true]){
  const result=await api.runSwarm('test',full,new AbortController(),n=>counts.push(n))
  assert.match(result,/Manager reply/)
 }
 assert.deepEqual(counts,[1,2,3,1,2,3,4,5,6])
 assert.equal(requests,9)
 assert.ok(peak<=2)
 failed=true
 await api.runSwarm('test',false,new AbortController())
 assert.equal(api.jobView().state,'partial')
 slow=true
 const ctrl=new AbortController()
 const work=api.runSwarm('test',true,ctrl)
 await assert.rejects(api.runSwarm('test',false,new AbortController()),/running/)
 ctrl.abort()
 await assert.rejects(work)
 assert.equal(api.jobView().state,'cancelled')
})
test('dashboard auth, source scope, frames, pending cancellation, lock and disconnect',{timeout:14000},async t=>{
 const url=new URL(await api.startPanel())
 const origin=url.origin
 const auth={Origin:origin,Authorization:'Bearer '+url.hash.slice(1)}
 const send=(route,body,headers=auth)=>fetch(origin+'/'+route,{method:'POST',headers,body:body?JSON.stringify(body):undefined})
 const root=await fetch(origin)
 assert.equal(root.headers.get('cache-control'),'no-store')
 const html=await root.text()
 assert(!html.includes(url.hash.slice(1)))
 assert.doesNotThrow(()=>new Function(html.split('<script>')[1].split('</script>')[0]))
 assert.equal((await send('feed',null,{})).status,403)
 assert.equal((await send('feed',null,{...auth,Origin:'https://other.invalid'})).status,403)
 const feed=await send('feed')
 assert.equal(feed.status,200)
 const reader=feed.body.pipeThrough(new TextDecoderStream()).getReader()
 t.after(async()=>{await reader.cancel();api.closePanel()})
 let rest=''
 async function nextCapture(){
  while(true){
   if(rest.includes('\n')){
    const i=rest.indexOf('\n'),msg=JSON.parse(rest.slice(0,i));rest=rest.slice(i+1)
    if(msg.type==='capture')return msg
   }else{
    const part=await reader.read()
    assert(!part.done)
    rest+=part.value
   }
  }
 }
 assert.equal((await send('share',{source:'monitor',minutes:100})).status,409)
 assert.equal((await send('share',{source:'window',minutes:5})).status,204)
 assert.equal((await call('live_status')).sharing,true)
 assert((await call('live_metrics')).rssMiB>0)
 const pending=call('live_zoom',{x:2,y:3,width:120,height:60})
 const msg=await nextCapture()
 assert.equal(msg.options.width,120)
 assert.equal((await send('frame',{id:'wrong'})).status,409)
 const data={id:msg.id,w:800,h:600,width:120,height:60,data:'/9j/2Q=='}
 assert.equal((await send('frame',data)).status,204)
 assert.deepEqual((await pending).info.returnedPixels,[120,60])
 assert.equal((await send('frame',data)).status,409)
 await delay(450)
 const work=assert.rejects(call('live_watch',{seconds:5}),/Sharing stopped/)
 await nextCapture()
 await send('lock')
 await work
 assert.equal((await call('live_status')).locked,true)
 await assert.rejects(call('live_frame'),/locked/)
 await send('resume')
 assert.equal((await call('live_status')).sharing,false)
 await send('share',{source:'monitor',minutes:5})
 await reader.cancel()
 for(let n=0;n<40&&(await call('live_status')).connected;n++)await delay(30)
 assert.equal((await call('live_status')).sharing,false)
})
test('batch text reads are concurrent, bounded and validated',async()=>{
 const paths=Array.from({length:6},(_,i)=>path.join(tmp,'batch'+i+'.txt'))
 for(const [i,p] of paths.entries())fs.writeFileSync(p,'File '+i)
 const files=await api.readMany(paths,new AbortController().signal)
 assert.deepEqual(files.map(f=>f.text),paths.map((_,i)=>'File '+i))
 fs.writeFileSync(paths[3],'x'.repeat(16385))
 await assert.rejects(api.readMany(paths,new AbortController().signal),/16 KiB/)
 api.validate('read_many',{paths:['C:\\Demo\\one.txt','C:\\Demo\\two.txt']})
 assert.throws(()=>api.validate('read_many',{paths:Array(7).fill('C:\\Demo\\one.txt')}))
 assert.throws(()=>api.validate('read_many',{paths:['relative']}))
})
test('desktop mode sends only user task text to a mock local gateway, without OmniRoute credentials',{timeout:15000},async t=>{
 const {spawn}=await import('node:child_process')
 const {createInterface}=await import('node:readline')
 const calls=[]
 const server=http.createServer(async(req,res)=>{
  assert(!req.headers.authorization)
  let raw=''
  for await(const part of req)raw+=part
  const body=JSON.parse(raw)
  assert.equal(body.model,'local-only')
  calls.push(body)
  res.end(JSON.stringify({choices:[{message:{content:'Approved test answer'}}]}))
 })
 server.listen(0,'127.0.0.1');await once(server,'listening')
 const c=spawn(process.execPath,[script,'--desktop'],{env:{...process.env,
  VEYRION_LOCAL:'1',OMNIROUTE_API_KEY:'fake-for-test',OMNIROUTE_MODEL:'local-only',OMNIROUTE_MODEL_CODER:'remote',
  OMNIROUTE_BASE_URL:'http://127.0.0.1:'+server.address().port}})
 t.after(()=>{c.kill();server.close();server.closeAllConnections()})
 const input=createInterface({input:c.stderr})[Symbol.asyncIterator]()
 const stdout=createInterface({input:c.stdout})[Symbol.asyncIterator]()
 async function until(type){
  for(;;){
   const next=await input.next();assert(!next.done)
   const m=JSON.parse(next.value)
   if(m.type===type)return m
   if(m.type==='notice')throw Error(m.text)
  }
 }
 await until('ready')
 const write=m=>c.stdin.write('@'+JSON.stringify(m)+'\n')
 write({op:'run',task:'local test',full:false})
 const result=await until('result')
 assert.match(result.text,/Approved test answer/)
 assert.equal(calls.length,3)
 c.stdin.write(JSON.stringify({jsonrpc:'2.0',id:101,method:'tools/call',params:{name:'swarm_job'}})+'\n')
 const msg=(await stdout.next()).value
 assert.doesNotMatch(msg,/Approved test answer/)
 assert.match(msg,/local job/)
 write({op:'lock'})
 assert((await until('state')).locked!==undefined)
 c.stdin.end()
})
