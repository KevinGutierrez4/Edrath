// Before editing historical hardlinked evidence, detach that path into an independent copy.
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..'),docs=path.join(root,'Docs'),p=path.resolve(root,process.argv[2]||'');
if(!p.toLowerCase().startsWith((docs+path.sep).toLowerCase())||fs.realpathSync(path.dirname(p)).toLowerCase()!==path.dirname(p).toLowerCase()||fs.lstatSync(p).isSymbolicLink())throw Error('Regular Docs path required');
const before=fs.statSync(p);if(before.nlink<2){console.log('Already an independent file');process.exit(0);}
const tmp=p+'.detach-'+process.pid+'.tmp';if(fs.existsSync(tmp))throw Error('Preserve existing temporary file');
const hash=f=>crypto.createHash('sha256').update(fs.readFileSync(f)).digest('hex'),expected=hash(p);
fs.copyFileSync(p,tmp,fs.constants.COPYFILE_EXCL);if(hash(tmp)!==expected){fs.unlinkSync(tmp);throw Error('Copy mismatch');}
fs.renameSync(tmp,p);fs.utimesSync(p,before.atime,before.mtime);if(fs.statSync(p).nlink!==1||hash(p)!==expected)throw Error('Detach verification failed');console.log('Detached without changing content: '+path.relative(root,p));
