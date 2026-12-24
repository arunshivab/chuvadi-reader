// TESTING ONLY (never shipped). D-264 (1), Windows Test: in Mark, Del or Backspace removes the selected mark, Ctrl+Z
// brings it back, and never while the focus is in a text box (Backspace there edits its words).
// Usage: node mark-delete-key.js <port>   with a desktop preview on <port>.
const { chromium } = require('playwright');
const [port] = process.argv.slice(2);
let fail = 0;
const check = (ok, what, extra = '') => { if (!ok) fail++; console.log(`${ok ? 'PASS' : 'FAIL'}  ${what}${extra ? '  ' + extra : ''}`); };
(async () => {
  const b = await chromium.launch(); const p = await b.newPage({ viewport: { width: 1440, height: 900 } });
  await p.goto(`http://127.0.0.1:${port}/reader`, { waitUntil: 'networkidle' });
  await p.waitForFunction(() => document.querySelectorAll('.rdesk .rpage svg').length > 0, null, { timeout: 30000 });
  await p.keyboard.press('2'); await p.waitForTimeout(900);
  const shapes = () => p.evaluate(() => document.querySelectorAll('.mk-shape').length);
  const boxes = () => p.evaluate(() => document.querySelectorAll('.mk-text').length);
  const ctrl = process.platform === 'darwin' ? 'Meta' : 'Control';

  // A rectangle, selected after drawing: Delete removes it, Ctrl+Z brings it back, Backspace removes it too.
  await p.click('button[aria-label="Rectangle"]'); await p.waitForTimeout(250);
  await p.mouse.move(600, 300); await p.mouse.down(); await p.mouse.move(700, 380, { steps: 5 }); await p.mouse.up(); await p.waitForTimeout(500);
  await p.keyboard.press('Escape'); await p.waitForTimeout(250);
  check(await shapes() === 1, 'a rectangle is drawn');
  await p.locator('.mk-shape').first().click({ position: { x: 2, y: 2 } }); await p.waitForTimeout(300);
  check(await p.evaluate(() => !!document.querySelector('.mk-layer .sel')), 'it is selected');
  await p.keyboard.press('Delete'); await p.waitForTimeout(400);
  check(await shapes() === 0, 'Delete removes the selected rectangle');
  await p.keyboard.press(`${ctrl}+z`); await p.waitForTimeout(400);
  check(await shapes() === 1, 'Ctrl+Z brings it back');
  await p.locator('.mk-shape').first().click({ position: { x: 2, y: 2 } }); await p.waitForTimeout(300);
  await p.keyboard.press('Backspace'); await p.waitForTimeout(400);
  check(await shapes() === 0, 'Backspace removes it too');

  // Nothing selected: Delete does nothing (the next rectangle isn't touched).
  await p.keyboard.press(`${ctrl}+z`); await p.waitForTimeout(400);
  await p.mouse.click(1000, 700); await p.waitForTimeout(300);   // empty page: nothing selected
  const selNone = await p.evaluate(() => !document.querySelector('.mk-layer .sel'));
  await p.keyboard.press('Delete'); await p.waitForTimeout(400);
  check(!selNone || await shapes() === 1, 'with nothing selected Delete removes nothing', `selNone=${selNone}`);

  // A text box being typed in: Backspace edits its words, the box stays.
  await p.keyboard.press('t'); await p.waitForTimeout(300);
  const r = await p.evaluate(() => { const e = document.querySelector('.mk-layer').getBoundingClientRect(); return { x: e.left, y: e.top, w: e.width }; });
  await p.mouse.click(r.x + r.w * 0.3, r.y + 200); await p.waitForTimeout(700);
  await p.keyboard.type('Hello'); await p.waitForTimeout(300);
  await p.keyboard.press('Backspace'); await p.keyboard.press('Delete'); await p.waitForTimeout(400);
  check(await boxes() === 1 && await p.evaluate(() => document.querySelector('.mk-ta').value) === 'Hell', 'in a text box Backspace edits the words; the box stays',
    await p.evaluate(() => document.querySelector('.mk-ta')?.value));
  // Let go of the box (it stays selected): now Delete removes the box.
  await p.keyboard.press('Escape'); await p.waitForTimeout(400);
  await p.keyboard.press('Delete'); await p.waitForTimeout(400);
  check(await boxes() === 0, 'let go of, the selected text box is removed by Delete');
  await p.keyboard.press(`${ctrl}+z`); await p.waitForTimeout(400);
  check(await boxes() === 1 && await p.evaluate(() => document.querySelector('.mk-ta').value) === 'Hell', 'Ctrl+Z brings the box back with its words');
  console.log(fail ? `${fail} FAILED` : 'ALL PASS'); await b.close(); process.exit(fail ? 1 : 0);
})();
