const { chromium } = require('playwright');
const path = require('path');
const fs = require('fs');

const BASE = 'http://localhost:4200';
const EMAIL = 'admin@example.com';
const PASS = 'Password@2025';
const OUT = path.join(__dirname, 'screenshots');

if (!fs.existsSync(OUT)) fs.mkdirSync(OUT, { recursive: true });

(async () => {
  const browser = await chromium.launch({ headless: true });
  const ctx = await browser.newContext({ viewport: { width: 1440, height: 900 } });
  const page = await ctx.newPage();

  // Suppress cert errors for localhost
  await ctx.addInitScript(() => {});

  console.log('Logging in...');
  await page.goto(`${BASE}/auth/login`, { waitUntil: 'networkidle' });
  await page.screenshot({ path: `${OUT}/00-login.png` });

  await page.locator('input#email').fill(EMAIL);
  // p-password wraps input — click label to focus, then fill the inner input
  await page.locator('p-password input').fill(PASS);
  // p-button renders as <button class="p-button ...">
  await page.locator('.auth-btn button, p-button.auth-btn button, button.p-button').first().click();
  await page.waitForURL(/dashboard|insights/, { timeout: 20000 });
  await page.waitForTimeout(1500);
  console.log('Logged in ✓');

  // 1. Lead Inbox
  console.log('Navigating to Lead Inbox...');
  await page.goto(`${BASE}/leads/inbox`, { waitUntil: 'networkidle' });
  await page.waitForTimeout(2000);
  await page.screenshot({ path: `${OUT}/01-lead-inbox.png`, fullPage: false });
  console.log('  Shot: 01-lead-inbox.png');

  // 2. Pipeline Kanban
  console.log('Navigating to Pipeline Kanban...');
  await page.goto(`${BASE}/leads/pipeline`, { waitUntil: 'networkidle' });
  await page.waitForTimeout(2000);
  await page.screenshot({ path: `${OUT}/02-pipeline-kanban.png`, fullPage: false });
  console.log('  Shot: 02-pipeline-kanban.png');

  // 3. Unassigned Pool
  console.log('Navigating to Unassigned Pool...');
  await page.goto(`${BASE}/leads/unassigned`, { waitUntil: 'networkidle' });
  await page.waitForTimeout(2000);
  await page.screenshot({ path: `${OUT}/03-unassigned-pool.png`, fullPage: false });
  console.log('  Shot: 03-unassigned-pool.png');

  // 4. Lead Detail — try to find a lead ID first
  console.log('Navigating to Lead Detail...');
  await page.goto(`${BASE}/leads/leads/1`, { waitUntil: 'networkidle' });
  await page.waitForTimeout(2000);
  await page.screenshot({ path: `${OUT}/04-lead-detail.png`, fullPage: false });
  console.log('  Shot: 04-lead-detail.png');

  // 5. Lost & Archived
  console.log('Navigating to Lost & Archived...');
  await page.goto(`${BASE}/leads/archived`, { waitUntil: 'networkidle' });
  await page.waitForTimeout(2000);
  await page.screenshot({ path: `${OUT}/05-lost-archived.png`, fullPage: false });
  console.log('  Shot: 05-lost-archived.png');

  await browser.close();
  console.log('\nAll screenshots saved to', OUT);
})().catch(err => { console.error(err); process.exit(1); });
