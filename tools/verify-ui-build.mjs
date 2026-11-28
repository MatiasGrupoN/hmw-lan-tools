import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
const [workspace]=process.argv.slice(2);if(!workspace)throw Error('Usage: node tools/verify-ui-build.mjs <workspace>');
const base=path.resolve(workspace),manifest=JSON.parse(fs.readFileSync(path.join(base,'hmw-lan-build-manifest.json')));
const dump=path.join(base,'dump','hmw_pre_gfx'),hash=f=>crypto.createHash('sha256').update(fs.readFileSync(f)).digest('hex');
for(const entry of [...manifest.original,manifest.ui])if(hash(path.join(dump,entry.file))!==entry.sha256)throw Error('Roundtrip changed '+entry.file);
console.log('PASS: '+manifest.original.length+' original assets unchanged; custom Lua exact.');
