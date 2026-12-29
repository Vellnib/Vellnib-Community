const postTest = (text, op = 'test') => chrome.webview.postMessage({ op, text });
window.addEventListener('error', (e) =>
  postTest(e.message + ' at ' + e.filename + ':' + e.lineno + ' ' + e.error?.stack, 'failure')
);
window.onunhandledrejection = (e) => postTest(String(e.reason) + ' ' + e.reason?.stack, 'failure');
const pause = (ms) => new Promise((r) => setTimeout(r, ms));
const nextTest = () =>
  new Promise((r) => {
    const next = (e) => {
      if (e.data.type === 'continue') {
        chrome.webview.removeEventListener('message', next);
        r();
      }
    };
    chrome.webview.addEventListener('message', next);
  });
const assert = (ok, why) => {
  if (!ok) throw Error(why);
};
async function capture(label) {
  await pause(350);
  const p = nextTest();
  postTest(label);
  await p;
}
function key(code, key, shiftKey = false) {
  document.dispatchEvent(
    new KeyboardEvent('keydown', { key, code, shiftKey, ctrlKey: true, bubbles: true, cancelable: true })
  );
}
let phase;
chrome.webview.addEventListener('message', (e) => {
  if (e.data.type === 'testPhase') phase = e.data.phase;
});
async function testFlow() {
  while (!loaded) await pause(100);
  if (phase === 'child') return;
  if (phase?.startsWith('storage')) {
    postTest('startStorage');
    return;
  }
  if (phase === 'motion') {
    postTest('startMotion');
    return;
  }
  if (phase === 'details') {
    postTest('startDetails');
    return;
  }
  if (phase === 'tabs') {
    postTest('startTabs');
    return;
  }
  assert(!raw && !value(), 'not blank ' + value());
  assert(!homePage.hidden, 'home not visible');
  if (phase === 'crash') {
    enterWriter();
    setRich('# 未保存文稿\n\n跨进程恢复验证');
    update();
    await pause(1800);
    assert(draftReady, 'pre-crash backup failed');
    postTest('terminateTestSession');
    return;
  }
  await testRelaunch();
  await testTemplates();
  await testWideTables();
  await testPandocDetection();
  await testInputCommands();
  await testGuideModes();
  await testPreferences();
  await testWorkspaceSearch();
}
chrome.webview.addEventListener('message', async (e) => {
  if (e.data.type !== 'disk') return;
  await testHistory();
  await testPasteAndChart();
  await testExportFormats();
  await testLongDocument();
  await testRestoreAndPrint();
});
window.addEventListener('load', () => testFlow());
