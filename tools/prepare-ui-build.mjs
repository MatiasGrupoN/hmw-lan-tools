import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import {fileURLToPath} from 'node:url';
const args=Object.fromEntries(process.argv.slice(2).reduce((pairs,x,i,all)=>i%2===0?[...pairs,[x,all[i+1]]]:pairs,[]));
if(!args['--dump']||!args['--workspace'])throw Error('Usage: node tools/prepare-ui-build.mjs --dump <dump/hmw_pre_gfx> --workspace <ZoneTool workspace>');
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..');
const dump=path.resolve(args['--dump']),workspace=path.resolve(args['--workspace']);
const project=path.join(workspace,'zonetool','hmw_pre_gfx'),csv=path.join(workspace,'zone_source','hmw_pre_gfx.csv');
if(fs.existsSync(project)||fs.existsSync(csv))throw Error('Stage already exists. Use a fresh workspace or move its project/CSV aside first.');
const source=path.join(root,'ui_scripts','lan_admin','__init__.lua'),ui='ui_scripts/lan_admin/__init__.lua';
const hash=f=>crypto.createHash('sha256').update(fs.readFileSync(f)).digest('hex');
const manifest=fs.readFileSync(path.join(dump,'hmw_pre_gfx.csv'),'utf8');
const entries=[];
for(const line of manifest.split(/\r?\n/).filter(x=>x.trim()&&!x.trim().startsWith('//'))){
 const split=line.indexOf(',');if(split<0)throw Error('Invalid manifest row');
 const type=line.slice(0,split),file=line.slice(split+1).replace(/^"|"$/g,'').replaceAll('\\','/');
 if(file===ui)continue;
 if(!['rawfile','stringtable'].includes(type)||file.split('/').includes('..')||path.isAbsolute(file)||file.includes(':'))throw Error('Unexpected asset '+line);
 const original=path.join(dump,file);if(!fs.statSync(original).isFile())throw Error('Missing asset '+file);
 entries.push({type,file,sha256:hash(original)});
}
if(!entries.length)throw Error('Empty asset manifest');
for(const e of entries){const target=path.join(project,e.file);fs.mkdirSync(path.dirname(target),{recursive:true});fs.copyFileSync(path.join(dump,e.file),target);}
for(const file of ['mp/rankicontable.csv','mp/callingcards.csv','mp/emblemsorbackings.csv','mp/omnvars.csv']){
 const target=path.join(project,file);if(!fs.existsSync(target))continue;
 const text=fs.readFileSync(target,'utf8'),nl=text.includes('\r\n')?'\r\n':'\n';
 fs.writeFileSync(target,text.split(/\r?\n/).map(line=>line.length?line+',':line).join(nl));
}
fs.mkdirSync(path.dirname(path.join(project,ui)),{recursive:true});fs.copyFileSync(source,path.join(project,ui));
fs.mkdirSync(path.dirname(csv),{recursive:true});fs.writeFileSync(csv,entries.map(e=>e.type+','+e.file).join('\n')+'\nrawfile,'+ui+'\n');
fs.writeFileSync(path.join(workspace,'hmw-lan-build-manifest.json'),JSON.stringify({original:entries,ui:{file:ui,sha256:hash(source)}},null,2));
console.log('Prepared '+entries.length+' original assets + custom Lua; original hashes recorded.');
