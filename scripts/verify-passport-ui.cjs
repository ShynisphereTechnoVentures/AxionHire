// Run with Playwright available on NODE_PATH. Only uses the local fictional demo.
const { chromium } = require('playwright');
const fs = require('node:fs');
const path = require('node:path');

(async () => {
  const output = path.resolve('.local/passport-preview');
  fs.mkdirSync(output, { recursive: true });
  const browser = await chromium.launch({ channel: 'msedge', headless: true });
  const page = await browser.newPage({ viewport: { width: 1672, height: 1040 }, colorScheme: 'light' });
  const errors = [];
  page.on('pageerror', error => errors.push(error.message));
  await page.goto('http://localhost:5268/passport/demo', { waitUntil: 'networkidle' });
  await page.getByRole('heading', { name: 'Your journey, in focus' }).waitFor();
  const sections = { Overview: 'Your journey, in focus', Learning: 'Learning Progress', Coding: 'Coding Analytics', Skills: 'Skills & Competencies', Career: 'Career Readiness', Evidence: 'Evidence & Verification' };
  for (const width of [1672, 768, 390]) {
    await page.setViewportSize({ width, height: width === 390 ? 844 : 1040 });
    for (const [label, heading] of Object.entries(sections)) {
      await page.getByRole('navigation', { name: 'Passport sections' }).getByRole('button', { name: label, exact: true }).click();
      await page.getByRole('heading', { name: heading, level: 1 }).waitFor();
      const dimensions = await page.evaluate(() => ({ viewport: window.innerWidth, content: document.documentElement.scrollWidth }));
      if (dimensions.content > dimensions.viewport + 1) throw new Error(`${label} at ${width}px overflows: ${JSON.stringify(dimensions)}`);
      await page.screenshot({ path: path.join(output, `${label.toLowerCase()}-${width}.png`), fullPage: true });
    }
  }
  await page.setViewportSize({ width: 1672, height: 1040 });
  await page.getByRole('button', { name: 'View', exact: true }).first().click();
  await page.locator('.pp-detail').getByRole('heading', { name: 'Data structures assignment reviewed' }).waitFor();
  await page.getByRole('button', { name: 'Assessments', exact: true }).click();
  if (await page.locator('.pp-evidence-layout table tbody tr').count() !== 1) throw new Error('Evidence filter did not narrow to one assessment');
  await page.getByRole('combobox', { name: 'Sort evidence' }).selectOption('oldest');
  await page.getByRole('button', { name: 'View', exact: true }).click();
  await page.locator('.pp-detail').getByRole('heading', { name: 'Module exam passed' }).waitFor();
  await page.getByRole('textbox', { name: 'Search passport evidence and skills' }).fill('communication');
  await page.locator('.pp-search-results').getByRole('button', { name: /Communication/ }).click();
  await page.getByRole('heading', { name: 'Skills & Competencies', level: 1 }).waitFor();
  await page.getByRole('textbox', { name: 'Search passport evidence and skills' }).fill('no-matching-evidence-123');
  await page.getByText('No matching skills or evidence.').waitFor();
  await page.getByRole('textbox', { name: 'Search passport evidence and skills' }).fill('');
  await page.emulateMedia({ colorScheme: 'dark' });
  await page.screenshot({ path: path.join(output, 'skills-dark.png'), fullPage: true });
  if (errors.length) throw new Error(errors.join('\n'));
  console.log('PASS: all six screens at desktop, tablet and phone widths; evidence filter/detail/sort; search; dark-mode render; no page errors.');
  console.log(`Screenshots: ${output}`);
  await browser.close();
})().catch(error => { console.error(error); process.exit(1); });
