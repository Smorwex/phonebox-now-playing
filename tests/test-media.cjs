const fs=require('fs'),assert=require('assert'),vm=require('vm');
const dom={},events={},calls=[];
const context={document:{getElementById:id=>dom[id]??={style:{},setAttribute(k,v){this[k]=v},removeAttribute(k){delete this[k]}}},phonebox:{on:(n,f)=>events[n]=f,run:(...args)=>calls.push(args)},setInterval(){},performance};
const html=fs.readFileSync(require('path').join(__dirname,'../widget/now-playing.html'),'utf8');
const css=html.split('<style>')[1].split('</style>')[0];
assert(!/[;{]\s*(?:inset(?:-[\w-]+)?|(?:row-|column-)?gap)\s*:/.test(css),'Unsupported legacy WebView CSS');
vm.runInNewContext(html.split('<script>')[1].split('</script>')[0],context);
const track=app=>events.state({media:{app,title:'Original '+app,playing:true,artId:21,durMs:100000,posMs:65000}});
const send=app=>events.push({pbcover:{data:{id:'21',app,src:'data:image/jpeg;base64,'+app,custom:app==='Stremio'?'Własny tytuł':''}}});
track('Stremio');send('Stremio');assert.equal(dom.title.textContent,'Własny tytuł');assert.equal(dom.app.style.color,'#ae85ff');assert.equal(dom.art.style.objectFit,'cover');dom.app.onclick();
track('Spotify');assert.equal(dom.title.textContent,'Original Spotify');assert.equal(dom.app.style.color,'#1ed760');assert(dom.art.hidden);dom.app.onclick();
send('Spotify');assert(dom.art.src.endsWith('Spotify'));assert(!dom.art.hidden);assert.equal(dom.remaining.textContent,'-0:35');
track('Mozilla Firefox');send('Stremio');assert(dom.art.hidden);assert.equal(dom.app.style.color,'#ff8b21');assert.equal(dom.title.textContent,'Original Mozilla Firefox');
const fox=(title,id)=>events.state({media:{app:'Firefox',title,artist:'Channel',artId:id}});
fox('Film',0);
events.push({pbcover:{data:{app:'Firefox',track:'Film',artist:'Channel',src:'data:image/jpeg;base64,foo',id:'0'}}});
assert(!dom.art.hidden);assert.equal(dom.art.style.objectFit,'contain');
fox('Another',0);assert(dom.art.hidden);
fox('Film',8);assert(dom.art.hidden);
events.push({pbcover:{data:{app:'Firefox',track:'Film',artist:'Channel',src:'data:image/jpeg;base64,foo',id:'8'}}});
assert(!dom.art.hidden);fox('Film',0);assert(!dom.art.hidden);fox('Another',8);assert(dom.art.hidden);
send('Stremio');
track('Stremio');assert.equal(dom.title.textContent,'Własny tytuł');assert(!dom.art.hidden);
events.state({media:{app:'Stremio',title:'Film',durMs:7550000,posMs:2444000}});
assert.equal(dom.dur.textContent,'02:05:50');assert.equal(dom.pos.textContent,'00:40:44');assert.equal(dom.remaining.textContent,'-01:25:06');
events.state({media:{app:'Stremio',title:'Film',durMs:3600000,posMs:15000}});
assert.equal(dom.dur.textContent,'01:00:00');assert.equal(dom.remaining.textContent,'-00:59:45');
events.state({media:{app:'Firefox',title:'Live event',playing:true,durMs:0,posMs:65000,canSeek:false}});
assert.equal(dom.dur.textContent,'LIVE');assert.equal(dom.pos.textContent,'1:05');assert.equal(dom.bar['aria-disabled'],'true');
events.state({media:{app:'VLC',title:'Film',durMs:1000,posMs:1000,canSeek:true}});
assert.equal(dom.remaining.textContent,'0:00');assert.equal(dom.bar['aria-disabled'],'false');
events.state({media:{app:'Spotify',title:'Song',artist:'Artist',album:'New album',artId:21}});
events.push({pbcover:{data:{id:'21',app:'Spotify',track:'Song',artist:'Artist',album:'Previous album',src:'data:image/jpeg;base64,cover'}}});
assert(dom.art.hidden);
events.state({media:null});assert.equal(dom.title.textContent,'Nothing playing');assert(dom.art.hidden);
track('VLC');assert.equal(dom.title.textContent,'Original VLC');assert(dom.art.hidden);
for(const [app,label,color] of [
 ['Microsoft Edge','Edge','#39d5c9'],['Google Chrome','Chrome','#7aafff'],
 ['YouTube Music','YouTube Music','#ff5e65'],['Apple Music','Apple Music','#ff6680'],
 ['Deezer','Deezer','#ad7bff'],['VLC','VLC','#ffab51'],
 ['stremio-shell-ng','Stremio','#ae85ff'],['Unknown player','Unknown player','#e7e8ee']
]){
 track(app);assert.equal(dom.app.textContent,label);assert.equal(dom.app.style.color,color);
}
dom.prev.onclick();dom.playpause.onclick();dom.next.onclick();
assert.deepEqual(calls,[['pbnp-editor'],['pbnp-prev'],['pbnp-playpause'],['pbnp-next']]);console.log('PASS player switching, stale images, idle, actions, time')
