// Import settings for the scanned material textures (owner, 30 Nov 2026: "everything looks blurry, make it 100 times
// sharper"). The textures are loaded from code (SurfaceLibrary, terrain), so Godot never detects them as 3D textures
// and imported them lossless without mipmaps: distant surfaces shimmered into noise, which the FXAA then smeared.
// Every texture gets VRAM compression (BPTC, high quality) with mipmaps; normal maps are imported as normal maps.
// Godot keeps these [params] and fills in the rest on import. Run before `godot --import` (the build does).
import {readdir,readFile,writeFile} from 'node:fs/promises';
import {join} from 'node:path';
import {pathToFileURL} from 'node:url';

export function importFile(name,existing=''){
 const normal=/normal/i.test(name);
 const uid=existing.match(/^uid="[^"]+"$/m)?.[0];
 return ['[remap]','','importer="texture"','type="CompressedTexture2D"',...(uid?[uid]:[]),'','[params]','',
  'compress/mode=2','compress/high_quality=true',`compress/normal_map=${normal?1:2}`,'mipmaps/generate=true','mipmaps/limit=-1',
  'roughness/mode=0','process/fix_alpha_border=true','process/size_limit=0','detect_3d/compress_to=0',''].join('\n');
}

async function* images(dir){
 for(const e of await readdir(dir,{withFileTypes:true})){
  const p=join(dir,e.name);
  if(e.isDirectory())yield* images(p);else if(/\.(jpe?g|png|webp)$/i.test(e.name))yield p;
 }
}

export async function writeImports(root){
 let n=0;
 for await(const file of images(root)){
  let old='';try{old=await readFile(file+'.import','utf8');}catch{}
  const next=importFile(file,old);
  const want=['compress/mode=2','mipmaps/generate=true',`compress/normal_map=${/normal/i.test(file)?1:2}`];
  if(!want.every(w=>old.includes(w))){await writeFile(file+'.import',next);n++;}
 }
 return n;
}

if(import.meta.url===pathToFileURL(process.argv[1]).href){
 const n=await writeImports(process.argv[2]??'godot/assets/textures');
 console.log(`texture imports written: ${n}`);
}
