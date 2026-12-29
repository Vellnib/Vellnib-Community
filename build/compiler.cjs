'use strict';
const fs = require('node:fs'),
  path = require('node:path'),
  { execFileSync } = require('node:child_process');

function sources(root) {
  return fs
    .readdirSync(root, { recursive: true })
    .filter((n) => n.endsWith('.cs'))
    .sort()
    .map((n) => path.join(root, n));
}
const compression = ['/r:System.IO.Compression.dll', '/r:System.IO.Compression.FileSystem.dll'];
function compile(icon, name, args) {
  const csc = path.join(process.env.WINDIR, 'Microsoft.NET/Framework64/v4.0.30319/csc.exe');
  execFileSync(
    csc,
    [
      '/nologo',
      '/target:winexe',
      '/platform:x64',
      '/optimize+',
      '/codepage:65001',
      '/win32icon:' + icon,
      '/win32manifest:' + path.resolve('packaging/windows/windows.manifest'),
      '/out:' + name,
      'src/shared/Version.cs',
      ...args,
    ].map((arg) => (arg.endsWith('.cs') ? path.resolve(arg) : arg)),
    { stdio: 'inherit' }
  );
}
function compileDesktop({ icon, dest, test, pilot, motion }) {
  const refs = ['Core', 'WinForms'].map(
    (x) => '/r:' + path.join(dest, 'Microsoft.Web.WebView2.' + x + '.dll')
  );
  const app = path.join(dest, pilot ? 'VellnibPilot.exe' : test ? 'VellnibChecks.exe' : 'VellnibCommunity.exe');
  const web = '/r:System.Web.Extensions.dll';
  const desktop = sources('src/desktop');
  const motionRefs = motion
    ? [
        '/define:MOTION',
        ...sources('tests/motion'),
        '/r:System.Runtime.InteropServices.WindowsRuntime.dll',
        '/r:System.Runtime.WindowsRuntime.dll',
        '/r:System.Runtime.dll',
        ...['Foundation', 'Graphics', 'Storage', 'System'].map(
          (n) => '/r:' + path.join(process.env.WINDIR, 'System32/WinMetadata/Windows.' + n + '.winmd')
        ),
      ]
    : [];
  compile(icon, app, [
    ...(pilot ? ['/define:PILOT'] : []),
    ...motionRefs,
    ...refs,
    web,
    '/r:System.Security.dll',
    '/r:Microsoft.VisualBasic.dll',
    ...desktop,
    ...(test ? ['/define:SMOKE', ...sources('tests/desktop')] : []),
  ]);
  return app;
}
function compilePortable(icon, dest, out) {
  const powershell = (code) =>
    execFileSync(
      'powershell.exe',
      [
        '-NoProfile',
        '-Command',
        "$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue';" + code,
      ],
      { stdio: 'inherit', env: { ...process.env, DEST: dest, OUT: out } }
    );
  powershell(
    "Add-Type -AssemblyName System.IO.Compression.FileSystem; $z=Join-Path $env:OUT 'checks/app.zip';if(Test-Path -LiteralPath $z){Remove-Item -LiteralPath $z};[IO.Compression.ZipFile]::CreateFromDirectory($env:DEST,$z)"
  );
  compile(icon, path.join(out, 'Vellnib-Community-' + require('./version.cjs') + '-Portable-x64.exe'), [
    '/r:System.IO.Compression.dll',
    '/r:System.IO.Compression.FileSystem.dll',
    '/resource:' + path.join(out, 'checks/app.zip') + ',app.zip',
    'src/launcher/Portable.cs',
  ]);
}
module.exports = { compileDesktop, compilePortable };
