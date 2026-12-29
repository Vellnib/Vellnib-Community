'use strict';
const fs = require('node:fs');
const path = require('node:path');
const { createIcon, installAssets } = require('./build/assets.cjs');
const { buildUi } = require('./build/ui.cjs');
const { compileDesktop, compilePortable } = require('./build/compiler.cjs');
const { runSuite, suites } = require('./build/tests.cjs');
process.chdir(__dirname);

function build(mode) {
  const suite = suites[mode],
    store = mode === '--store',
    pilot = mode === '--pilot';
  const out = path.resolve(process.env.VELLNIB_OUT || 'bin');
  const dest = path.join(out, 'checks', suite?.dest ?? (store ? 'store-app' : pilot ? 'pilot' : 'app'));
  fs.mkdirSync(dest, { recursive: true });
  installAssets(dest);
  buildUi(dest, { test: !!suite });
  const icon = createIcon(out);
  const app = compileDesktop({
    dest,
    pilot,
    test: !!suite,
    motion: mode === '--test-motion',
    icon,
  });
  if (suite) runSuite(app, out, suite);
  if (mode === '--portable') compilePortable(icon, dest, out);
}
const args = process.argv.slice(2);
const mode = args[0] || '--desktop';
if (
  args.length > 1 ||
  ![...Object.keys(suites), '--test-all', '--desktop', '--store', '--pilot', '--portable'].includes(mode)
)
  throw Error('Select one build target. See docs/development.md');
if (mode === '--test-all') for (const suite of Object.keys(suites)) build(suite);
else build(mode);
