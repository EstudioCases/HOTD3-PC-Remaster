// Build a recipe of numeric DDS locations. The recipe never contains pixel data.
'use strict';
const {fs,path,z,read,u,w,need,member,zip,extract}=require('./archives.cjs');
const [build,output]=process.argv.slice(2);
need(build&&output,'Usage: node tools/recipe.cjs <reference-build> <new recipe>');
const out=[],M=read(build,'fs/MDL.AFS'),H=read(build,'scenery.hdt');
const banks={20:"stt",22:"stg1",52:"stg4_2",56:"stg4_4",58:"stg4_5",72:"stg5_bs",74:"end",76:"ho2",78:"stg7",2:"game"};
let count=[0,0,0];
function record(type,file,base,bank,bytes,r,key,mode,limit=15){
  const b=extract(bytes,r),width=u(b,16),height=u(b,12);
  need([0,0x31545844,0x33545844].includes(u(b,84))&&width*height<=1024*1024,'Format '+r.name);
  need(r.name.toLowerCase().endsWith('.dds'),'Name');
  out.push([type,file,base+r.data,r.size,r.raw,r.method,r.crc,bank,r.off+4,key,mode,width,height,limit].join('\t'));
  count[type]++;
}
const cache=new Map();
function source(i){
  if(!cache.has(i)){
    const file=banks[i]?'fs2/tex_'+banks[i]+'.zip':'fs/MDL.AFS';
    const b=banks[i]?read(build,file):member(M,i);
    cache.set(i,{file,b,base:banks[i]?0:u(M,8+8*i),list:zip(b),crc:z.crc32(b)});
  }
  return cache.get(i);
}
const dir=u(H,H.length-8),entries=u(H,H.length-12);
need(dir+32*entries+16===H.length && z.crc32(H.subarray(dir,H.length-16))===u(H,H.length-4),'HDT directory');
for(let j=0;j<entries;j++){
  const q=dir+32*j,i=u(H,q),loc=u(H,q+4),{file,b,base,list,crc}=source(i);
  const r=list.find(x=>x.off+4===loc);
  need(r&&r.size===u(H,q+8)&&crc===u(H,q+12),'HDT source');
  record(0,file,base,i,b,r,crc,u(H,q+28)&0x300,u(H,q+28)&255);
}
const ui=new Map();
for(const part of fs.readdirSync(path.join(build,'fs2')).filter(f=>/^spr_.*\.zip$/i.test(f)).sort()){
  const file='fs2/'+part,b=read(build,file);
  for(const r of zip(b)){
    const name=r.crc.toString(16).padStart(8,'0')+'.dds';
    if(fs.existsSync(path.join(build,'remaster/ui4k',name)))ui.set(name,{file,b,r});
  }
}
for(const [name,{file,b,r}] of [...ui].sort(([a],[b])=>a<b?-1:1))record(1,file,0,0,b,r,'remaster/ui4k/'+name,0);
for(const [i,name] of Object.entries({2:'game',156:'px00',214:'gun_pf01',216:'gun_pm01',218:'gun_pm02',220:'gun_pm03',222:'gun_pm04'})){
  const rel='weapon_hd/runtime/fs2/tex_'+name+'.zip/',{file,b,base,list}=source(+i);
  for(const fn of fs.readdirSync(path.join(build,rel)).sort()){
    need(/^[\w.-]+\.dds$/.test(fn),'Filename');
    const r=list.find(x=>x.name.toLowerCase()===fn.toLowerCase());
    need(r,'DDS '+fn);
    record(2,file,base,+i,b,r,rel+fn,0);
  }
}
need(count.join(',')==='1527,228,29','Unexpected counts: '+count);
console.log('Scenery, UI, weapon: '+count.join(', '));
fs.writeFileSync(output,out.join('\n')+'\n',{flag:'wx'});
