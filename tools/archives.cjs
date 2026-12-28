// Node.js 22.15+ / 24+. Publisher tools only. No private directory is traversed.
'use strict';
const fs=require('node:fs'),path=require('node:path'),z=require('node:zlib'),crypto=require('node:crypto');
const read=(base,file)=>fs.readFileSync(path.join(base,file));
const sha=bytes=>crypto.createHash('sha256').update(bytes).digest('hex');
const u=(b,o)=>b.readUInt32LE(o), w=(b,o)=>b.readUInt16LE(o);
function need(ok,msg){ if(!ok) throw Error(msg); }
function member(afs,i){
  need(u(afs,0)===0x00534641 && i>=0 && i<u(afs,4),'AFS entry '+i);
  const pos=u(afs,8+8*i),size=u(afs,12+8*i);
  need(pos+size<=afs.length,'AFS size');
  return afs.subarray(pos,pos+size);
}
// The PC archives can have gaps between local entries, so use the central directory.
function zip(bytes){
  const end=bytes.lastIndexOf(Buffer.from([80,75,5,6]));
  need(end>=0,'ZIP directory');
  const files=[];
  let at=u(bytes,end+16);
  for(let i=0;i<w(bytes,end+10);i++){
    need(u(bytes,at)===0x02014b50,'ZIP entry');
    const off=u(bytes,at+42),n=w(bytes,at+28),name=bytes.toString('latin1',at+46,at+46+n);
    const data=off+30+w(bytes,off+26)+w(bytes,off+28),size=u(bytes,at+20),raw=u(bytes,at+24);
    const method=w(bytes,at+10),crc=u(bytes,at+16);
    need(u(bytes,off)===0x04034b50 && !(w(bytes,at+8)&1) && (method===8||method===0) && data+size<=bytes.length,'ZIP payload');
    files.push({name,off,data,size,raw,method,crc});
    at+=46+n+w(bytes,at+30)+w(bytes,at+32);
  }
  return files;
}
function extract(bytes,r){
  const b=bytes.subarray(r.data,r.data+r.size),out=r.method?z.inflateRawSync(b):b;
  need(z.crc32(out)===r.crc && out.length===r.raw && u(out,0)===0x20534444,'DDS '+r.name);
  return out;
}
module.exports={fs,path,z,read,sha,u,w,need,member,zip,extract};
