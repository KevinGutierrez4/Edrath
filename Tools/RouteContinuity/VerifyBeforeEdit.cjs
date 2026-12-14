const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),hash=require('../EnvironmentPolish/Hash.cjs');
const root=path.resolve(__dirname,'../..'),backup='.phase-backups/RouteContinuityBefore_20261201_01';
for(const f of JSON.parse(fs.readFileSync(path.join(root,backup,'Manifest.json'))).files)assert.equal(hash(path.join(root,f.path)),f.sha256,'File changed since backup: '+f.path);
console.log('All 17 selected files still match the backup; no intervening source edits detected.');
