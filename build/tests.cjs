'use strict';
const fs = require('node:fs'),
  path = require('node:path'),
  { execFileSync } = require('node:child_process');

const suites = {
  '--test': { dest: 'test', log: 'result', phases: ['crash', 'restart'] },
  '--test-tabs': { dest: 'tabtest', log: 'tabs', phases: ['tabs'] },
  '--test-details': { dest: 'detailtest', log: 'details', phases: ['details'] },
  '--test-storage': {
    dest: 'storagetest',
    log: 'storage',
    phases: ['storage1', 'storage2', 'storage3', 'storage4', 'storage5'],
  },
  '--test-motion': { dest: 'motiontest', log: 'motion', phases: ['motion'] },
};

function runSuite(app, out, suite) {
  const profile = require('node:crypto').randomUUID();
  const report = path.join(
    out,
    'checks',
    suite.log === 'result' ? 'result.txt' : suite.log + '-result.txt'
  );
  fs.writeFileSync(report, 'Test run pending');
  console.log('Running', suite.log, report);
  for (const phase of suite.phases) {
    execFileSync(app, [], {
      timeout: 120000,
      windowsHide: true,
      env: { ...process.env, VELLNIB_TEST_PROFILE: profile, VELLNIB_PHASE: phase },
    });
  }
  const result = fs.readFileSync(report, 'utf8');
  const ok =
    suite.log === 'result'
      ? /OK \d+$/.test(result) && result.includes('relaunchVerified')
      : result.includes(suite.log.toUpperCase() + ' OK');
  if (!ok) throw Error('Incomplete run. See ' + report);
  console.log('PASS', suite.log);
}
module.exports = { suites, runSuite };
