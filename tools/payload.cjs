// Optional: copy the build's existing embedded installer payload to a fresh file.
// Run inspect.cjs first. Does not execute Windows binaries.
'use strict';
const {fs,sha,need,u}=require('./archives.cjs');
const [file,out,digest]=process.argv.slice(2);
need(file&&out&&/^[a-f0-9]{64}$/.test(digest),'Usage: node tools/payload.cjs setup.exe new.bin expectedPayloadSHA256');
need(fs.statSync(file).size<=128*1024*1024,'Size / Tamaño');
const bytes=fs.readFileSync(file);
const mark=Buffer.from('ECPC296\n'),i=bytes.indexOf(mark);
need(i>=4&&bytes.indexOf(mark,i+1)<0,'Package / Paquete');
const n=u(bytes,i-4);
need(n>12&&i+n<=bytes.length,'Length / Longitud');
const b=bytes.subarray(i,i+n);
need(sha(b)===digest,'SHA-256');
fs.writeFileSync(out,b,{flag:'wx'});
console.log('Verified / Verificado: '+sha(b));
