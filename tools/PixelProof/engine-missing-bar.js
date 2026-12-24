// TESTING ONLY (never shipped). Arun's decision (22 Dec, option B): when the engine is missing on Windows or Linux,
// Chuvadi reads in the app and shows a bar once: "Chuvadi's protected reader is missing, so a damaged file could close
// Chuvadi. Reinstall to fix this." Hidden, it stays hidden for the run (a new window of the same app included).
// Usage: CHVD_PREVIEW_ENGINE=<an empty folder> CHVD_FF=<desktop|phone> dotnet ChuvadiReader.MobileUi.Preview.dll --urls http://127.0.0.1:<port>
//        node engine-missing-bar.js <port> <desktop|phone> [expect=bar|none|signed]
// signed: also CHVD_OPEN=<a signed PDF> (tests/ChuvadiReader.Tests/Fixtures/Signing/F08-signed-valid.pdf), so the signature
// banner shows too; the two stand in one column and never overlap, whatever height the first wraps to.
const { chromium } = require('playwright');
const [port, ff, expectArg] = process.argv.slice(2);
const expect = expectArg || 'bar';
const base = `http://127.0.0.1:${port}`;
const TEXT = "Chuvadi's protected reader is missing, so a damaged file could close Chuvadi. Reinstall to fix this.";
let fail = 0;
const check = (ok, what, extra = '') => { if (!ok) fail++; console.log(`${ok ? 'PASS' : 'FAIL'}  ${what}${extra ? '  ' + extra : ''}`); };
(async () => {
  const b = await chromium.launch();
  const phone = ff === 'phone';
  const open = async () => {
    const p = await b.newPage(phone ? { viewport: { width: 412, height: 915 }, hasTouch: true, isMobile: true } : { viewport: { width: 1280, height: 800 } });
    await p.goto(base + '/reader', { waitUntil: 'networkidle' });
    await p.waitForFunction(() => document.querySelectorAll('.rdesk .rpage svg').length > 0, null, { timeout: 30000 });
    await p.waitForTimeout(800);
    return p;
  };
  const bar = p => p.evaluate(() => {
    const e = document.querySelector('.rengine-missing');
    if (!e) return null;
    const r = e.getBoundingClientRect(), vw = innerWidth;
    return { text: e.querySelector('.rengine-missing-msg')?.textContent, role: e.getAttribute('role'), left: Math.round(r.left), right: Math.round(r.right), top: Math.round(r.top), vw };
  });
  let p = await open();
  const first = await bar(p);
  if (expect === 'signed') {
    const both = await p.evaluate(() => {
      const box = s => { const e = document.querySelector(s); if (!e) return null; const r = e.getBoundingClientRect(); return { top: Math.round(r.top), bottom: Math.round(r.bottom), left: Math.round(r.left), right: Math.round(r.right) }; };
      return { engine: box('.rengine-missing'), sig: box('.rsigbanner'), vw: innerWidth };
    });
    check(both.engine && both.sig, 'both bars show on a signed file', JSON.stringify(both));
    check(both.engine && both.sig && both.sig.top >= both.engine.bottom + 4, 'the signature banner sits below the missing-engine bar, not over it', JSON.stringify(both));
    check(both.sig && both.sig.left >= 0 && both.sig.right <= both.vw, 'the signature banner fits the window');
    await p.screenshot({ path: `/tmp/pp/engine-missing-signed-${ff}.png` });
    await p.click('.rengine-missing .rrecover-x'); await p.waitForTimeout(500);
    const after = await p.evaluate(() => { const e = document.querySelector('.rsigbanner'); return e ? Math.round(e.getBoundingClientRect().top) : null; });
    check(after !== null && Math.abs(after - both.engine.top) <= 1, 'hiding the bar moves the signature banner up to the top, where it always was', `${after} vs ${both.engine.top}`);
  } else if (expect === 'none') {
    check(first === null, 'no bar when the engine is there or the host has no engine step', JSON.stringify(first));
  } else {
    check(first !== null && first.text === TEXT, 'the bar says the engine is missing, in Arun\'s words', JSON.stringify(first));
    check(first?.role === 'alert', 'the bar is announced (role=alert)');
    check(first && first.left >= 0 && first.right <= first.vw && first.top >= 0, `the bar fits the ${ff} window`, JSON.stringify(first));
    check(await p.evaluate(() => document.querySelectorAll('.rdesk .rpage svg').length > 0), 'the file still reads, in the app');
    check(first && (phone ? first.right - first.left >= first.vw - 40 : true), 'on the phone the bar uses the width (no tall narrow column)', JSON.stringify(first));
    await p.screenshot({ path: `/tmp/pp/engine-missing-${ff}.png` });
    if (!phone) {
      // Once: the other tab doesn't carry it, and coming back to the first tab it's still there.
      const tabs = p.locator('.rtab-name');
      if (await tabs.count() >= 2) {
        await tabs.nth(0).click(); await p.waitForTimeout(1500);
        check(await bar(p) === null, 'the other tab carries no bar (said once)');
        await tabs.nth(1).click(); await p.waitForTimeout(1500);
        check(await bar(p) !== null, 'back on the first document the bar is still there until hidden');
      } else check(false, 'setup: the preview has two tabs');
    }
    await p.click('.rengine-missing .rrecover-x');
    await p.waitForTimeout(500);
    check(await bar(p) === null, 'hiding the bar removes it');
    await p.close();
    p = await open();
    check(await bar(p) === null, 'hidden, it stays hidden for the run (a new window of the same app)');
  }
  console.log(fail ? `${fail} FAILED` : 'ALL PASS'); await b.close(); process.exit(fail ? 1 : 0);
})();
