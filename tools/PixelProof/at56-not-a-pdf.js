// TESTING ONLY. AT-56: an empty file and a file that isn't a PDF say so and offer no repair; a truncated PDF keeps the
// damaged page with Try to repair. D-262: the first two offer only Close. Run the preview with CHVD_OPEN="<empty.pdf>;<not-a-pdf.pdf>;<truncated.pdf>".
const { chromium } = require('playwright');
const [port, ff] = process.argv.slice(2);
let fail = 0; const check = (ok, w, x = '') => { if (!ok) fail++; console.log(`${ok ? 'PASS' : 'FAIL'}  ${w}  ${x}`); };
(async () => {
  const b = await chromium.launch();
  const p = await b.newPage(ff === 'phone' ? { viewport: { width: 412, height: 915 }, hasTouch: true, isMobile: true } : { viewport: { width: 1280, height: 800 } });
  await p.goto(`http://127.0.0.1:${port}/reader`, { waitUntil: 'networkidle' }); await p.waitForTimeout(2500);
  const state = () => p.evaluate(() => ({ t: document.querySelector('.rempty-t')?.textContent?.trim() ?? null,
    repair: [...document.querySelectorAll('.rempty-btn')].some(x => /repair/i.test(x.textContent)),
    close: [...document.querySelectorAll('.rempty-btn')].some(x => /Close this tab/.test(x.textContent)),
    buttons: [...document.querySelectorAll('.rempty-btn')].map(x => x.textContent.trim()) }));
  const want = { 'empty.pdf': ["This file is empty", false], 'not-a-pdf.pdf': ["This isn't a PDF", false], 'truncated.pdf': ["This PDF is damaged", true] };
  for (const [name, [title, repair]] of Object.entries(want)) {
    if (ff === 'phone') { await p.goto(`http://127.0.0.1:${port}/reader?open=${name}`).catch(() => {}); }
    const tab = p.locator('.rtab-name', { hasText: name.replace('.pdf', '') }).first();
    if (await tab.count()) { await tab.click(); await p.waitForTimeout(1500); }
    const s = await state();
    check(s.t === title, `${name}: says "${title}"`, JSON.stringify(s));
    check(s.repair === repair, `${name}: ${repair ? 'offers' : 'no'} Try to repair`);
    check(s.close, `${name}: Close this tab is there`);
    if (!repair) check(s.buttons.length === 1, `${name}: only Close (D-262)`, JSON.stringify(s.buttons));
    await p.screenshot({ path: `/tmp/pp/at56-${ff}-${name}.png` });
  }
  console.log(fail ? `${fail} FAILED` : 'ALL PASS'); await b.close(); process.exit(fail ? 1 : 0);
})();
