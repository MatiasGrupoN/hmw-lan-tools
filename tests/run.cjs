const fs=require('fs'),path=require('path');
const parser=require('luaparse');
const {lua,lauxlib,lualib,to_luastring,to_jsstring}=require('fengari');
const root=path.resolve(__dirname,'..');
const source=fs.readFileSync(path.join(root,'ui_scripts/lan_admin/__init__.lua'),'utf8');
parser.parse(source,{luaVersion:'5.1'});
const test=fs.readFileSync(path.join(__dirname,'panel.lua'),'utf8').replace('-- MODULE_UNDER_TEST',source);
const state=lauxlib.luaL_newstate();lualib.luaL_openlibs(state);
const status=lauxlib.luaL_dostring(state,to_luastring(test));
if(status!==lua.LUA_OK){console.error(to_jsstring(lua.lua_tostring(state,-1)));process.exitCode=1;}
lua.lua_close(state);
