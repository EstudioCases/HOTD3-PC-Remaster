// Read-only audit for an ECPC296 Windows installer. No assembly loading or execution.
// node tools/inspect.cjs <setup.exe> [--files | --pc]
'use strict';
const {fs,z,sha,need,u,w}=require('./archives.cjs');
const [file,flag]=process.argv.slice(2);
need(file&&(!flag||['--files','--pc'].includes(flag)),'Usage: node tools/inspect.cjs <setup.exe> [--files | --pc]');
need(fs.statSync(file).size<=128*1024*1024,'Size / Tamaño');
const exe=fs.readFileSync(file),pe=u(exe,60);
need(w(exe,0)===23117&&u(exe,pe)===17744&&w(exe,pe+4)===0x8664&&w(exe,pe+24)===523,'Expected PE32+ AMD64');
const mark=Buffer.from('ECPC296\n'),at=exe.indexOf(mark);
need(at>=4 && exe.indexOf(mark,at+1)<0,'Package signature / Firma del paquete');
const size=u(exe,at-4),end=at+size,n=u(exe,at+8);
need(n>0&&n<=131072&&end<=exe.length&&size>12+n,'Embedded package / Paquete interno');
const lines=exe.toString('utf8',at+12,at+12+n).trimEnd().split('\n');
const names=new Set();
let pc,recipe,outputs,delta=0,mod=0,pos=at+12+n,bytes=0;
for(const line of lines){
  const [key,len,packed,hash]=line.split('\t');
  need(/^[A-Za-z0-9._/-]+$/.test(key)&&!key.startsWith('/')&&!key.includes('..')&&!names.has(key.toLowerCase()),'Entry / Entrada');
  names.add(key.toLowerCase());
  need(+len>0&&+len<=41943040&&+packed>0&&pos+(+packed)<=end&&(bytes+=Number(len))<=167772160,'Bounds / Tamaño');
  const data=z.inflateRawSync(exe.subarray(pos,pos+(+packed)),{maxOutputLength:+len});
  need(data.length===+len&&sha(data)===hash,'Checksum / Suma: '+key);
  pos+=Number(packed);
  if(flag==='--files')console.log(hash+'  '+key+'  '+len);
  if(key==='pc.tsv')pc=data.toString().trimEnd().split('\n');
  else if(key==='hd.tsv')recipe=data.toString().trimEnd().split('\n');
  else if(key==='output.tsv')outputs=data.toString().trimEnd().split('\n');
  else if(key.startsWith('mod/')){
    need(!/^(?:mod\/)(?:fs2?|mvi|media|profile|weapon_hd|remaster\/ui4k)\//i.test(key) &&
      !/(\.afs|\.sfd|\.aif|\.dds|\.hdt|\/hod3pc\.exe|\/alta\.json|\/settings\.ini)$/i.test(key),'Unexpected game data: '+key);
    mod++;
  }
  else if(/^data\/(arcade_logo\.zip|title_hd\.zip|\d+)\.delta$/.test(key))delta++;
  else need(key==='config'||key==='visual.tsv','Unknown item: '+key);
}
need(pos===end&&pc.length===624&&outputs.length===258&&delta===9&&recipe.length===1784,'Counts / Recuento');
const changed=pc.filter(row=>row.split('\t').length===6);
need(changed.length===7 && changed.every(row=>/^fs\/SPR\.AFS\t|^fs2\/tex_.*\.zip\t/.test(row)),'Unexpected PC changes');
for(const row of pc){
  const [p,finalSize,finalHash,baseSize,baseHash,diff]=row.split('\t');
  need(/^(fs|fs2|media|mvi)\/[\w .-]+$/.test(p)&&!p.includes('..'),'Path');
  need(diff?names.has(diff):finalSize===baseSize&&finalHash===baseHash,'Change: '+p);
  if(flag==='--pc')console.log(baseHash+'  '+p+'  '+baseSize);
}
console.log('Installer SHA-256:',sha(exe));
console.log('Payload SHA-256:  ',sha(exe.subarray(at,end)));
console.log('AMD64 | PC: %d | Changes / Cambios: %d + 2 | Mod: %d | HD: %d',pc.length,changed.length,mod,recipe.length);
console.log('OK: embedded index and checksums / índice y sumas internas.');
