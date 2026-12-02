// Beta plan B1 (2 Dec 2026): recorded CC0 sound and music replace the synthesised placeholders.
import test from 'node:test';
import assert from 'node:assert/strict';
import {createHash} from 'node:crypto';
import {readFileSync,existsSync} from 'node:fs';

const manifest=JSON.parse(readFileSync('assets/audio-manifest.json','utf8'));
const sound=readFileSync('godot/scripts/Sound.cs','utf8');

test('every audio source is CC0 with a source page and author',()=>{
 assert.ok(manifest.assets.length>=12);
 for(const a of manifest.assets){assert.equal(a.license,'CC0-1.0',a.id);assert.match(a.source,/^https:\/\/(opengameart\.org|kenney\.nl)\//,a.id);assert.ok(a.author,a.id);assert.equal(a.kind,'audio');}
});

test('bundled Kenney clips match their pinned size and MD5 and carry the CC0 licence',()=>{
 for(const a of manifest.assets.filter(a=>a.licenseFile)){
  assert.match(readFileSync(a.licenseFile,'utf8'),/CC0|Creative Commons Zero/i,a.licenseFile);
  for(const f of Object.values(a.files)){const b=readFileSync(f.bundled);assert.equal(b.length,f.size);assert.equal(createHash('md5').update(b).digest('hex'),f.md5);}
 }
});

test('every recorded file Sound.cs loads is in the audio manifest',()=>{
 const known=new Set(manifest.assets.flatMap(a=>Object.entries(a.files).map(([n,f])=>f.bundled?f.bundled.replace(/^godot\//,''):`assets/audio/${a.id}/${n}`)));
 const used=[...sound.matchAll(/(Kenney|Oga) \+ "([^"]+)"/g)].map(([,root,p])=>(root==='Kenney'?'audio/kenney/':'assets/audio/')+p);
 assert.ok(used.length>=20);
 for(const p of used)assert.ok(known.has(p),p);
});

test('music, ambience and effects have their own buses and volume settings, and a missing file falls back to the synthesised sound',()=>{
 for(const bus of ['Effects','UI','Music','Ambience'])assert.ok(sound.includes(`Bus("${bus}")`),bus);
 assert.match(sound,/SoundSynth\.Render\(name\)/);
 const view=readFileSync('godot/scripts/SimView.cs','utf8');
 for(const key of ['effects','music','ambience'])assert.ok(view.includes(`cfg.SetValue("audio", "${key}"`),key);
 assert.ok(existsSync('scripts/make-audio-manifest.mjs'));
 assert.match(readFileSync('scripts/build-godot-preview.sh','utf8'),/assets-cache\/audio/);
 assert.match(readFileSync('docs/LICENSING.md','utf8'),/assets\/audio-manifest\.json/);
});
