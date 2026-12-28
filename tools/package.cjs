// Release build: explicit allow-list. Never pass game files to a recursive packer.
'use strict';
const {fs,path,z,read,u,w,sha,need}=require('./archives.cjs');
const [build,engine,delta,recipe,sample,output]=process.argv.slice(2);
need(build&&engine&&delta&&recipe&&sample&&output,'Usage: node tools/package.cjs build engine.exe deltaDir recipe.tsv bakedDir newPayload');
const root=path.join(__dirname,'..');
const files=new Map(),index=[],blocks=[];
const word=n=>{const b=Buffer.alloc(4);b.writeUInt32LE(n);return b;};
function add(key,b){
  need(!files.has(key)&&/^[A-Za-z0-9._/-]+$/.test(key)&&!key.includes('..'),'bad path: '+key);
  need(b.length>0&&b.length<40*1024*1024,'Size: '+key);
  if(!key.endsWith('.delta')){
    for(const encoding of ['latin1','utf16le']){
      const text=b.toString(encoding);
      need(!/\\Users\\|[a-z]:\\(?:Temp|Build|Dev)\\|-----BEGIN (RSA |EC |OPENSSH )?PRIVATE KEY-----\s+[a-z0-9+/]{30}|gh[pousr]_[a-z0-9]{30,}|github_pat_[A-Za-z0-9_]{40,}/i.test(text),'Review private data: '+key);
    }
  }
  if(/\.(dll|exe)$/i.test(key)){
    need(w(b,0)===23117&&u(b,u(b,60))===17744&&w(b,u(b,60)+4)===0x8664&&w(b,u(b,60)+24)===523,'Expected AMD64: '+key);
  }
  files.set(key,b);
}
function binary(name,digest){
  const b=read(build,name);need(sha(b)===digest,'Review changed binary '+name);add('mod/'+name,b);
}
binary('ec.dll','c0336356f0f34bd3201714225b213c54b867f66bc0e93b32fc59a0f5b6618f42');
binary('ec_guia.dll','8bd5690d2281a2d77d8049782db77ce96fc6bf78f7c21757e97393b6bd149253');
binary('ec_rtc_0250.dll','59fd2a1028b2f5841bf9a60031b9b9c52cba044ebeb1060bbdbac918d201c1ae');
binary('runtime/dxvk/hotd3_dxvk_321.dll','4dfa75535232d7197e20d03a04e4929883d0c8090338cd3d6a9d611d9bedb3db');
binary('ECPlay/hotd3_remaster-trofeos.json','f10bdd978c874afa2093a86740f54bb9545ed3b5dfb92251b8ce2ef9016e2a47');
binary('remaster/intro_studiocases_1080p60.mp4','f5a59921c0e978d25977852629165e0dc4ee0803d573688f91ea8f846c6efd69');
add('mod/HOTD3Native64.exe',fs.readFileSync(engine));
for(const file of ['cuenta.png','estudio.png','jsmn.h','jsmn.txt','libjuice.txt','LICENCIAS.md','MbedTLS.txt','MPL-2.0.txt','plog.txt','usrsctp.txt'])
  add('mod/ECPlay/'+file,read(build,'ECPlay/'+file));
for(const file of ['ABRIR_SELECTOR','AJUSTES_PC','ELEGIR_RUTA','GALERIA_FINALES','JUGAR_960x540','JUGAR_ARCADE','JUGAR_CAMPANA','JUGAR_CONTRARRELOJ','JUGAR_CONTRASTE_AJUSTADO','JUGAR_ESCOPETA_HD','JUGAR_HD_PANTALLA_COMPLETA','JUGAR_ONLINE','JUGAR_PC_MODESTO','JUGAR_SIN_BORDES','MENU_PRINCIPAL','OPCIONES','PRACTICAR_CAPITULO','TITULO_Y_DEMO'])
  add('mod/'+file+'.cmd',read(build,file+'.cmd'));
for(const file of ['crosshairs/USO.txt','DIRECTINPUT.md'])add('mod/'+file,read(build,file));
for(const fn of ['LICENSE-d3d8to9.md','LICENSE-hotd3-recomp.txt','LICENSE-DXVK.txt','LICENSE-FidelityFX-CAS.txt','LICENSE-libdeflate.txt','LICENSE-pl_mpeg.txt','LICENSE-SMAA.txt'])
  add('mod/notices/'+fn,read(root,'notices/'+fn));
for(const fn of ['ES.md','EN.md','NOTICES.md'])add('mod/'+fn,read(root,'docs/'+fn));
add('config',read(root,'src/defaults.ini'));
add('pc.tsv',read(delta,'pc.tsv'));
for(let i=0;i<7;i++)add('data/'+i+'.delta',read(delta,'data/'+i+'.delta'));
// Optional presentation patches are calculated against the validated retail archives.
const visuals=[];
for(const [orig,extra] of [['spr_logo.zip','arcade_logo.zip'],['spr_titleextras.zip','title_hd.zip']]){
  const a=read(build,'fs2/'+orig),b=read(build,'remaster/'+extra),diff=Buffer.alloc(b.length);
  for(let i=0;i<b.length;i++)diff[i]=(b[i]-a[i%a.length]+256)&255;
  add('data/'+extra+'.delta',Buffer.concat([word(0),word(b.length),diff]));
  visuals.push(['fs2/'+orig,'remaster/'+extra,b.length,sha(b),'data/'+extra+'.delta'].join('\t'));
}
add('visual.tsv',Buffer.from(visuals.join('\n')+'\n'));
const table=fs.readFileSync(recipe);
add('hd.tsv',table);
const outputs=['scenery.hdt',...table.toString().trimEnd().split('\n').filter(l=>l[0]!=='0').map(l=>l.split('\t')[9])];
need(outputs.length===258,'Expected 258 graphics outputs');
add('output.tsv',Buffer.from(outputs.map(file=>{
  const b=read(sample,file);
  return [file,b.length,sha(b)].join('\t');
}).join('\n')+'\n'));
for(const [key,data] of files){
  const packed=z.deflateRawSync(data,{level:9});
  blocks.push(packed);
  index.push([key,data.length,packed.length,sha(data)].join('\t'));
}
const header=Buffer.from(index.join('\n')+'\n'),bundle=Buffer.concat([Buffer.from('ECPC296\n'),word(header.length),header,...blocks]);
fs.writeFileSync(output,bundle,{flag:'wx'});
console.log('Bundle:',files.size,'entries,',bundle.length,'bytes, SHA-256:',sha(bundle));
