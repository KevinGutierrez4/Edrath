// Bounded-memory hashing: verification must not buffer entire mesh/archive files.
const fs=require('node:fs'),crypto=require('node:crypto'),buffer=Buffer.allocUnsafe(1024*1024);
module.exports=function sha256(file){const hash=crypto.createHash('sha256'),fd=fs.openSync(file,'r');try{let n;while((n=fs.readSync(fd,buffer,0,buffer.length,null))>0)hash.update(buffer.subarray(0,n));return hash.digest('hex');}finally{fs.closeSync(fd);}};
