'use strict';
const fs = require('node:fs'),
  path = require('node:path'),
  { execFileSync } = require('node:child_process');
const { Resvg } = require('@resvg/resvg-js');
const out = path.resolve(process.env.VELLNIB_OUT || 'bin'),
  work = path.join(out, 'checks');
const sdk = process.env.MAKEAPPX || path.join(work, 'sdk/bin/10.0.26100.0/x64/makeappx.exe');
const version = require('../../build/version.cjs');
const identity = process.env.STORE_IDENTITY || 'Vellnib.Community';
const publisher = process.env.STORE_PUBLISHER || 'CN=VellnibCommunity';
const display = process.env.STORE_DISPLAY || 'Vellnib Community';
const publisherName = process.env.STORE_PUBLISHER_DISPLAY || 'Vellnib 开发者';
function xml(s) {
  return s
    .replaceAll('&', '&amp;')
    .replaceAll('<', '&lt;')
    .replaceAll('"', '&quot;')
    .replaceAll('>', '&gt;');
}
const dest = fs.mkdtempSync(path.join(work, 'msix-'));
fs.cpSync(path.join(work, 'store-app'), dest, { recursive: true });
if (fs.existsSync(path.join(dest, 'Uninstall.exe')) || fs.existsSync(path.join(dest, 'ui/smoke.js')))
  throw Error('Invalid staging folder');
fs.mkdirSync(path.join(dest, 'Assets'));
for (const px of [44, 50, 150, 310]) {
  const png = new Resvg(fs.readFileSync('src/ui/assets/mark.svg'), { fitTo: { mode: 'width', value: px } })
    .render()
    .asPng();
  fs.writeFileSync(path.join(dest, 'Assets', 'Ink' + px + '.png'), png);
}
const wide = fs
  .readFileSync('src/ui/assets/mark.svg', 'utf8')
  .replace('viewBox="0 0 64 64"', 'width="310" height="150" viewBox="-54.8 -10 173.6 84"');
fs.writeFileSync(path.join(dest, 'Assets', 'Wide.png'), new Resvg(wide).render().asPng());
const manifest = fs
  .readFileSync(path.join(__dirname, 'StoreManifest.xml'), 'utf8')
  .replaceAll('@VERSION@', version)
  .replaceAll('@PACKAGE@', xml(identity))
  .replaceAll('@PUBLISHER@', xml(publisher))
  .replaceAll('@NAME@', xml(display))
  .replaceAll('@DEVELOPER@', xml(publisherName));
fs.writeFileSync(path.join(dest, 'AppxManifest.xml'), manifest);
const pkg = path.join(out, 'Vellnib-Community-' + version + '-x64-unsigned.msix');
execFileSync(sdk, ['pack', '/o', '/d', dest, '/p', pkg], { stdio: 'inherit' });
console.log(pkg);
