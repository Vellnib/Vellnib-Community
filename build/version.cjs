'use strict';
const fs = require('node:fs');
const path = require('node:path');
const source = fs.readFileSync(path.join(__dirname, '../src/shared/Version.cs'), 'utf8');
const version = source.match(/AssemblyInformationalVersion\("(\d+\.\d+\.\d+)"\)/)?.[1];
if (!version || !['AssemblyVersion', 'AssemblyFileVersion'].every(
  (attr) => source.includes(attr + '("' + version + '.0")')
)) throw Error('Inconsistent release versions in src/shared/Version.cs');
module.exports = version;
