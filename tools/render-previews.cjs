// Render the real HTML widget with invented, deterministic media data.
// Requires Node.js 22+ and Microsoft Edge (or EDGE_PATH pointing to Chromium).
// FFMPEG_PATH is optional; when provided, it also builds the animated GIF.
const fs = require('node:fs/promises');
const path = require('node:path');
const { spawn, execFileSync } = require('node:child_process');
const { pathToFileURL } = require('node:url');
const assert = require('node:assert/strict');

const root = path.resolve(__dirname, '..');
const work = path.join(root, 'dist', 'preview');
const assets = path.join(root, 'docs', 'media');
const edge = process.env.EDGE_PATH ||
  path.join(process.env['ProgramFiles(x86)'] || 'C:\\Program Files (x86)', 'Microsoft', 'Edge', 'Application', 'msedge.exe');

const mock = `<script>
const handlers={};
window.phonebox={
  on(key,fn){handlers[key]=fn},
  run(){},goto(){}
};
function artwork(scene){
  const c=document.createElement('canvas');
  c.width=['Firefox','Edge','Plex'].includes(scene)?960:640;c.height=640;
  const g=c.getContext('2d');
  const palettes={
    Spotify:['#06242a','#166b65','#efb568'],
    Stremio:['#130e32','#514a8c','#ffc58d'],
    Firefox:['#203744','#527886','#f7a44d'],
    'Apple Music':['#361029','#903950','#ff9f91'],
    'YouTube Music':['#39151b','#833137','#ff9a76'],
    Edge:['#102d44','#197b82','#9ee4b6'],
    VLC:['#432615','#9c4d2a','#ffb963'],
    Plex:['#202639','#566579','#ffd891']
  };
  const [a,b,d]=palettes[scene];
  const gradient=g.createLinearGradient(0,0,c.width,c.height);
  gradient.addColorStop(0,a);gradient.addColorStop(1,b);
  g.fillStyle=gradient;g.fillRect(0,0,c.width,c.height);
  const moonX=c.width*.64,moonY=c.height*.31;
  g.fillStyle=d;g.beginPath();g.arc(moonX,moonY,c.height*.16,0,Math.PI*2);g.fill();
  for(let ridge=0;ridge<4;ridge++){
    g.fillStyle=[a,b,a,'#111a2b'][ridge];
    g.beginPath();g.moveTo(0,c.height);
    for(let i=0;i<=12;i++){
      const x=c.width*i/12;
      const y=c.height*(.43+.105*ridge+.08*Math.sin(i*1.7+ridge)+.045*Math.cos(i*.83+ridge));
      g.lineTo(x,y);
    }
    g.lineTo(c.width,c.height);g.closePath();g.fill();
  }
  g.font='bold 34px Segoe UI';g.fillStyle='#f8f6ed';
  const captions={Spotify:'NIGHT DRIVE',Stremio:'NORTHERN HORIZON',Firefox:'THE OBSERVATORY',
    'Apple Music':'SOFT SIGNALS','YouTube Music':'AFTER THE RAIN',Edge:'RIVER CURRENTS',VLC:'LAST LIGHT',Plex:'WINTER RIDGELINE'};
  g.fillText(captions[scene],32,c.height-56);
  g.font='18px Segoe UI';g.fillText('DEMO ARTWORK',34,c.height-27);
  return c.toDataURL('image/jpeg',.92)
}
window.demoArt=artwork;
window.demo=(scene,progress)=>{
  const source={
    Spotify:{title:'Night Drive',artist:'Example Artist',album:'After Dark',durMs:231000},
    Stremio:{title:'Stremio',artist:'',album:'',durMs:7550000},
    Firefox:{title:'Building a tiny observatory from scratch – the next stage of the project',artist:'Example workshop',album:'',durMs:1052000},
    'Apple Music':{title:'Soft Signals',artist:'Mira North',album:'Quiet Rooms',durMs:278000},
    'YouTube Music':{title:'After the Rain',artist:'Juniper Coast',album:'Evening Walks',durMs:218000},
    Edge:{title:'River currents in slow motion',artist:'Example field notes',album:'',durMs:423000},
    VLC:{title:'Last Light — Chapter Three',artist:'',album:'',durMs:6830000},
    Plex:{title:'Winter Ridgeline — The first ascent',artist:'Example studio',album:'',durMs:5352000}
  }[scene];
  handlers.state({media:{...source,app:scene,artId:1,playing:scene!=='Stremio',
    posMs:Math.round(source.durMs*progress),canSeek:true,ageMs:0,playbackRate:1}});
  handlers.push({pbcover:{data:{id:'1',app:scene,src:artwork(scene),track:source.title,artist:source.artist,
    custom:scene==='Stremio'?'Northern Horizon: A journey through the stars':''}}});
};
</script>`;

async function waitForFile(file) {
  for (let count = 0; count < 100; count++) {
    try { return await fs.readFile(file, 'utf8'); }
    catch { await new Promise(resolve => setTimeout(resolve, 100)); }
  }
  throw new Error('Chromium debugging endpoint did not become ready.');
}

async function main() {
  await fs.mkdir(work, { recursive: true });
  await fs.mkdir(assets, { recursive: true });
  const html = await fs.readFile(path.join(root, 'widget', 'now-playing.html'), 'utf8');
  const fixture = path.join(work, 'fixture.html');
  await fs.writeFile(fixture, '<!doctype html><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">' +
    '<style>html,body{margin:0;height:100%;width:100%;font-family:Segoe UI,sans-serif;overflow:hidden;color-scheme:dark}</style>' +
    mock + html);
  const profile = await fs.mkdtemp(path.join(work, 'edge-'));
  const browser = spawn(edge, [
    '--headless=new', '--disable-gpu', '--no-first-run', '--no-default-browser-check',
    '--disable-background-networking', '--remote-debugging-port=0',
    '--user-data-dir=' + profile, 'about:blank'
  ], { windowsHide: true, stdio: 'ignore' });
  let socket;
  try {
    const port = (await waitForFile(path.join(profile, 'DevToolsActivePort'))).split(/\r?\n/)[0];
    const tabs = await (await fetch('http://127.0.0.1:' + port + '/json/list')).json();
    const tab = tabs.find(item => item.type === 'page');
    assert(tab);
    socket = new WebSocket(tab.webSocketDebuggerUrl);
    await new Promise((resolve, reject) => {
      socket.addEventListener('open', resolve, { once: true });
      socket.addEventListener('error', reject, { once: true });
    });
    let sequence = 0;
    const pending = new Map();
    socket.addEventListener('message', event => {
      const result = JSON.parse(event.data);
      if (!pending.has(result.id)) return;
      const { resolve, reject } = pending.get(result.id);
      pending.delete(result.id);
      if (result.error) reject(new Error(result.error.message));
      else resolve(result.result);
    });
    function cdp(method, params = {}) {
      const id = ++sequence;
      return new Promise((resolve, reject) => {
        pending.set(id, { resolve, reject });
        socket.send(JSON.stringify({ id, method, params }));
      });
    }
    await cdp('Page.enable');
    await cdp('Runtime.enable');
    await cdp('Emulation.setDeviceMetricsOverride', {
      width: 920, height: 500, deviceScaleFactor: 1, mobile: false
    });
    await cdp('Page.navigate', { url: pathToFileURL(fixture).href });
    for (let i = 0; i < 50; i++) {
      const ready = await cdp('Runtime.evaluate', { expression: "typeof window.demo==='function' && document.getElementById('title')!==null", returnByValue: true });
      if (ready.result.value) break;
      await new Promise(resolve => setTimeout(resolve, 100));
    }
    async function frame(scene, progress, destination) {
      const result = await cdp('Runtime.evaluate', {
        expression: `window.demo(${JSON.stringify(scene)},${progress}); Promise.all([...document.images].filter(i=>i.src).map(i=>i.decode().catch(()=>{})))`,
        awaitPromise: true
      });
      if (result.exceptionDetails) throw new Error('Preview widget did not render.');
      const image = await cdp('Page.captureScreenshot', { format: 'png', fromSurface: true });
      await fs.writeFile(destination, Buffer.from(image.data, 'base64'));
    }
    await frame('Spotify', .36, path.join(assets, 'now-playing.png'));
    await frame('Stremio', .32, path.join(assets, 'stremio-widget.png'));
    await cdp('Emulation.setDeviceMetricsOverride', { width: 800, height: 350, deviceScaleFactor: 1, mobile: false });
    await frame('Firefox', .58, path.join(assets, 'compact-widget.png'));
    const art = await cdp('Runtime.evaluate', { expression: "window.demoArt('Stremio')", returnByValue: true });
    await fs.writeFile(path.join(work, 'demo-cover.jpg'), Buffer.from(art.result.value.split(',')[1], 'base64'));
    await cdp('Emulation.setDeviceMetricsOverride', { width: 920, height: 500, deviceScaleFactor: 1, mobile: false });
    for (const [scene, filename, progress] of [
      ['Apple Music', 'apple-music', .47],
      ['YouTube Music', 'youtube-music', .68],
      ['Edge', 'edge-video', .21],
      ['VLC', 'vlc-film', .16],
      ['Plex', 'plex-video', .54]
    ]) {
      await frame(scene, progress, path.join(assets, filename + '.png'));
    }
    if (process.env.FFMPEG_PATH) {
      const scenes = ['Spotify', 'Stremio', 'Firefox'];
      for (let i = 0; i < 30; i++) {
        await frame(scenes[Math.floor(i / 10)], .24 + (i % 10)*.055,
          path.join(work, 'frame-' + String(i).padStart(3, '0') + '.png'));
      }
      execFileSync(process.env.FFMPEG_PATH, ['-y', '-hide_banner', '-loglevel', 'error',
        '-framerate', '6', '-i', path.join(work, 'frame-%03d.png'),
        '-vf', 'scale=720:-1:flags=lanczos,split[a][b];[a]palettegen=max_colors=128[p];[b][p]paletteuse=dither=bayer:bayer_scale=3',
        '-loop', '0', path.join(assets, 'now-playing.gif')], { windowsHide: true });
    }
    await cdp('Browser.close').catch(() => {});
  } finally {
    if (socket) socket.close();
    if (browser.exitCode === null) browser.kill();
  }
  console.log('Rendered previews with fictional media and original demo artwork.');
}
main().catch(error => { console.error(error.message); process.exitCode = 1; });
