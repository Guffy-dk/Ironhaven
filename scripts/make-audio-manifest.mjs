// One-off helper (beta plan B1, 2 Dec 2026): writes assets/audio-manifest.json from downloaded CC0 audio, pinning each
// file by URL, size and MD5, and the Kenney clips committed under godot/audio/kenney by size and MD5 (Kenney gives only
// expiring download links, so those few small files ship in the repository).
// Usage: node scripts/make-audio-manifest.mjs <folder with the downloaded OpenGameArt files>
import {createHash} from 'node:crypto';
import {readFile,readdir,writeFile} from 'node:fs/promises';
import {join} from 'node:path';

const md5=bytes=>createHash('md5').update(bytes).digest('hex');
const OGA='https://opengameart.org/sites/default/files/';
// id, page, author, role, files: local name -> remote file name
const oga=[
 ['music-exploration','exploration-theme','CleytonKauffman','calm build music',{'exploration_theme.ogg':'exploration_theme.ogg'}],
 ['music-heavenly-loop','heavenly-loop','isaiah658','calm build music',{'heavenly_loop.ogg':'Heavenly%20Loop.ogg'}],
 ['music-battle','battle-theme-0','Wolfgang_','swarm music',{'battle.mp3':'Battle.mp3'}],
 ['music-battle-a','battle-theme-a','cynicmusic','swarm music',{'battle_theme_a.mp3':'battleThemeA.mp3'}],
 ['ambience-waves','beach-ocean-waves','qubodup (recording by jasinski, freesound 18363)','shore ambience',{'waves.ogg':'jasinski-wave-prev.ogg'}],
 ['ambience-seagulls','solo-seagull-sound-effects','Rango Mango','gulls over the harbour',{'seagull_1.wav':'Seagull%20Ambient%201.wav','seagull_3.wav':'Seagull%20Ambient%203.wav','seagull_5.wav':'Seagull%20Ambient%205.wav'}],
 ['sfx-gunshots','gunshots','kurt','sentry and gun turret shots',{'black_powder.wav':'Black%20Powder.wav','magnum.wav':'22%20Magnum.wav'}],
 ['sfx-cannon-fire','cannon-fire','Thimras','mortar shot',{'cannon_fire.ogg':'cannon_fire.ogg'}],
 ['sfx-cannon-hit','cannon-hit','Thimras','a building falling',{'cannon_hit.ogg':'cannon_hit.ogg'}],
 ['sfx-horn','their-coming-generic-horn-sound','StumpyStrust','lighthouse horn when a swarm lands',{'horn.ogg':'theircoming.ogg'}],
];
const dir=process.argv[2];
const assets=[];
for(const [id,page,author,role,files] of oga){
 const entry={id,source:`https://opengameart.org/content/${page}`,license:'CC0-1.0',author,kind:'audio',role,files:{}};
 for(const [name,remote] of Object.entries(files)){const bytes=await readFile(join(dir,name));entry.files[name]={url:OGA+remote,size:bytes.length,md5:md5(bytes)};}
 assets.push(entry);
}
for(const pack of ['impact-sounds','interface-sounds']){
 const entry={id:`kenney-${pack}`,source:`https://kenney.nl/assets/${pack}`,license:'CC0-1.0',author:'Kenney (www.kenney.nl)',kind:'audio',role:pack==='impact-sounds'?'hits, deaths, building and belts':'interface clicks',files:{}};
 const licence=`godot/audio/kenney/LICENSE-${pack}.txt`;
 for(const name of (await readdir('godot/audio/kenney')).filter(n=>n.endsWith('.ogg')).sort()){
  const inPack=pack==='interface-sounds'?/^(click|error|confirmation|switch)_/.test(name):!/^(click|error|confirmation|switch)_/.test(name);
  if(!inPack)continue;
  const bytes=await readFile(join('godot/audio/kenney',name));entry.files[name]={bundled:`godot/audio/kenney/${name}`,size:bytes.length,md5:md5(bytes)};
 }
 entry.licenseFile=licence;assets.push(entry);
}
await writeFile('assets/audio-manifest.json',JSON.stringify({note:'CC0 audio (beta plan B1). OpenGameArt files are fetched by scripts/fetch-assets.mjs into assets-cache/audio and copied into the Godot build; Kenney clips ship in godot/audio/kenney (Kenney gives only expiring download links). Every file is pinned by size and MD5.',assets},null,1)+'\n');
console.log(`audio manifest: ${assets.length} sources, ${assets.reduce((n,a)=>n+Object.keys(a.files).length,0)} files`);
