'use strict';
const fs = require('node:fs');
const path = require('node:path');
const { execFileSync } = require('node:child_process');
const { createHash } = require('node:crypto');

const version = '1.0.3405.78';
const sha256 = 'd035807b2aaba871e8c014759626f566e96934e6ce6f0587056ee81d5228c373';
const url =
  'https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/' +
  version +
  '/microsoft.web.webview2.' +
  version +
  '.nupkg';

function powershell(command, env) {
  execFileSync(
    'powershell.exe',
    [
      '-NoProfile',
      '-NonInteractive',
      '-Command',
      "$ErrorActionPreference='Stop'; $ProgressPreference='SilentlyContinue'; " + command,
    ],
    { stdio: 'inherit', env: { ...process.env, ...env } }
  );
}
function webViewSdk() {
  const vendor = path.resolve('vendor');
  const sdk = path.join(vendor, 'webview2-' + version);
  const core = 'lib/net462/Microsoft.Web.WebView2.Core.dll';
  if (fs.existsSync(path.join(sdk, core))) return sdk;
  fs.mkdirSync(vendor, { recursive: true });
  const downloaded = path.join(vendor, 'wv.zip');
  const valid = (file) =>
    fs.existsSync(file) && createHash('sha256').update(fs.readFileSync(file)).digest('hex') === sha256;
  const cache = path.join(vendor, 'webview2-' + version + '.nupkg');
  const archive = valid(downloaded) ? downloaded : cache;
  if (!valid(archive)) {
    powershell(
      'Invoke-WebRequest -UseBasicParsing -Uri $env:SDK_URL -OutFile $env:SDK_ARCHIVE -TimeoutSec 120',
      { SDK_URL: url, SDK_ARCHIVE: archive }
    );
    if (!valid(archive)) throw Error('WebView2 SDK checksum mismatch');
  }
  // Windows PowerShell 5.1 and newer shells can use different versions of Expand-Archive.
  const stage = fs.mkdtempSync(path.join(vendor, 'wv-stage-'));
  powershell(
    'Add-Type -AssemblyName System.IO.Compression.FileSystem; [IO.Compression.ZipFile]::ExtractToDirectory($env:SDK_ARCHIVE,$env:SDK_DEST)',
    { SDK_ARCHIVE: archive, SDK_DEST: stage }
  );
  fs.accessSync(path.join(stage, core));
  fs.renameSync(stage, sdk);
  return sdk;
}
module.exports = { webViewSdk };
