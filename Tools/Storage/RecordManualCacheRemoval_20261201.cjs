const fs = require('node:fs');
const stats = fs.statfsSync('.');
fs.writeFileSync('Docs/DevelopmentRoadmap/SpaceRecovery_20261201_01/ManualCacheRemoval.json', JSON.stringify({
  utc: new Date().toISOString(),
  authority: 'User confirms permanent deletion of only Library/PlayerDataCache',
  absent: !fs.existsSync('Library/PlayerDataCache'),
  freeBytes: stats.bavail * stats.bsize,
  automaticRemoval: 'Rejected by automatic review before execution; not retried via alternative tools',
  buildVerification: 'BuildCompression/Verification.json: 10195 hashes unchanged',
  protected: 'Assets, Packages, ProjectSettings, backups, existing builds and other Recycle Bin entries preserved'
}, null, 2), { flag: 'wx' });
