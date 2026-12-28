// Produce data differences only. Copy the remaining resources at install time.
'use strict';
const {fs,path,z,read,u,sha,need}=require('./archives.cjs');
const [build,original,output]=process.argv.slice(2);
need(build&&original&&output,'Usage: node tools/data.cjs <reference-build> <original-pc-data> <new directory>');
fs.mkdirSync(output);
const header=n=>{const x=Buffer.alloc(4);x.writeUInt32LE(n);return x;};
const files=[],patches=[];
function patch(source,target){
  const blocks=[];
  // AFS archives contain sector aligned members. Copy whole identical members at their new offsets.
  const append=(a,b)=>{
    if(!b.length)return;
    const diff=Buffer.alloc(b.length);
    for(let i=0;i<b.length;i++)diff[i]=(b[i]-source[(a+i)%source.length]+256)&255;
    blocks.push(header(a),header(b.length),diff);
  };
  if(u(source,0)===0x00534641 && u(target,0)===0x00534641){
    const count=u(target,4);
    need(count===u(source,4),'AFS count');
    append(0,target.subarray(0,u(target,8)));
    for(let i=0;i<count;i++){
      const origin=u(source,8+8*i),at=u(target,8+8*i),next=u(target,16+8*i);
      need(at<=next && next<=target.length,'AFS offset');
      append(origin,target.subarray(at,next));
    }
    append(u(source,8+8*count),target.subarray(u(target,8+8*count)));
  }else append(0,target);
  return Buffer.concat(blocks);
}
for(const [dir,allowed,num] of [['fs',/^[A-Z_0-9]+\.(AFS|BIN)$/i,19],['fs2',/^[a-z0-9_]+\.zip$/i,22],['media',/^[\w. -]+\.aif$/i,576],['mvi',/^[\w]+\.sfd$/i,7]]){
  const filenames=fs.readdirSync(path.join(build,dir)).filter(x=>allowed.test(x)).sort();
  need(filenames.length===num,dir+' count '+filenames.length);
  for(const name of filenames){
    const f=dir+'/'+name,b=read(build,f),dst=sha(b);
    let baseFile=path.join(original,f);
    if(!fs.existsSync(baseFile))throw Error('Missing source file: '+f);
    const a=read(original,f),baseHash=sha(a);
    const entry=[f,b.length,dst,a.length,baseHash];
    if(baseHash!==dst){
      need(/^fs2\/tex_(end|stg1|stg4_[245]|stt)\.zip$|^fs\/SPR\.AFS$/.test(f),'Non-graphics change: '+f);
      const data=patch(a,b);
      const p='data/'+patches.length+'.delta';
      fs.mkdirSync(path.join(output,'data'),{recursive:true});
      fs.writeFileSync(path.join(output,p),data,{flag:'wx'});
      const compressed=z.deflateRawSync(data).length;
      need(compressed<a.length/2,'Unexpected patch size: '+f);
      patches.push([f,p,compressed]);entry.push(p);
    }
    files.push(entry.join('\t'));
  }
}
need(files.length===624&&patches.length===7,'Expected EU PC data');
fs.writeFileSync(path.join(output,'pc.tsv'),files.join('\n')+'\n',{flag:'wx'});
console.log('PC records',files.length,'deltas',patches);
