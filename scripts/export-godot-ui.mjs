// Copies the approved 0.22 interface assets into the Godot project: the building pictograms as SVG files,
// the material icon atlas and the OFL fonts. Run with Node from the repository root; outputs are committed.
import {readFile,writeFile,mkdir,copyFile} from 'node:fs/promises';
import {join} from 'node:path';
import {pathToFileURL} from 'node:url';

export const OUT='godot/ui';
// Pull the pictogram paths out of public/icons.js as text, so this script does not load the browser modules.
export function iconPaths(source){
 const block=source.slice(source.indexOf('const paths={'),source.indexOf('};',source.indexOf('const paths={')));
 return Object.fromEntries([...block.matchAll(/^\s*(\w+):'([^']+)'/gm)].map(m=>[m[1],m[2]]));
}
// White strokes, so Godot can tint each icon with the theme colour through `modulate`.
export const svg=d=>`<svg xmlns="http://www.w3.org/2000/svg" width="48" height="48" viewBox="0 0 24 24" fill="none" stroke="#ffffff" stroke-width="1.35" stroke-linecap="round" stroke-linejoin="round"><path d="${d}"/></svg>\n`;
// The OFL texts travel with the fonts (licence compliance, docs/LICENSING.md).
export const FONTS=['BigShouldersDisplay-Variable.woff2','IBMPlexSansCondensed-Regular.woff2','IBMPlexSansCondensed-Medium.woff2','IBMPlexSansCondensed-SemiBold.woff2','IBMPlexMono-Medium.woff2','IBMPlexMono-SemiBold.woff2','OFL-BigShoulders.txt','OFL-IBMPlex.txt'];

async function main(){
 const paths=iconPaths(await readFile('public/icons.js','utf8'));
 await mkdir(join(OUT,'icons'),{recursive:true});await mkdir(join(OUT,'fonts'),{recursive:true});
 for(const [name,d] of Object.entries(paths))await writeFile(join(OUT,'icons',name+'.svg'),svg(d));
 await copyFile('public/art/material-icons.webp',join(OUT,'material-icons.webp'));
 for(const font of FONTS)await copyFile(join('public/art/fonts',font),join(OUT,'fonts',font));
 console.log(`exported ${Object.keys(paths).length} icons, the material atlas and ${FONTS.length} fonts to ${OUT}`);
}
if(process.argv[1]&&import.meta.url===pathToFileURL(process.argv[1]).href)await main();
