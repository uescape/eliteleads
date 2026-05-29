const { chromium } = require('playwright');
const path = require('path');
const fs = require('fs');
const https = require('https');

const BASE = 'http://localhost:4200';
const API = 'https://localhost:7100/api';
const EMAIL = 'admin@example.com';
const PASS = 'Password@2025';
const OUT = path.join(__dirname, 'screenshots');

if (!fs.existsSync(OUT)) fs.mkdirSync(OUT, { recursive: true });

function apiRequest(url, opts = {}) {
  return new Promise((resolve, reject) => {
    const req = https.request(url, {
      ...opts,
      rejectUnauthorized: false,
    }, res => {
      let data = '';
      res.on('data', c => data += c);
      res.on('end', () => {
        try { resolve(JSON.parse(data)); } catch { resolve(data); }
      });
    });
    req.on('error', reject);
    if (opts.body) req.write(opts.body);
    req.end();
  });
}

(async () => {
  // Step 1: Get auth token from API
  console.log('Getting auth token...');
  const loginResp = await apiRequest(`${API}/auth/login`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ email: EMAIL, password: PASS }),
  });
  const token = loginResp?.data?.token || loginResp?.token;
  console.log('  Token:', token ? token.substring(0, 20) + '...' : 'FAILED');

  // Step 2: Get a real lead ID (acquired lead) for detail view
  let leadDetailId = null;
  if (token) {
    const acquired = await apiRequest(`${API}/leads/acquired?page=1&pageSize=1`, {
      method: 'GET',
      headers: { Authorization: `Bearer ${token}` },
    });
    leadDetailId = acquired?.data?.items?.[0]?.id || acquired?.data?.[0]?.id;

    // Try pipeline leads if no acquired lead
    if (!leadDetailId) {
      const pipeline = await apiRequest(`${API}/workflow/leads?page=1&pageSize=1`, {
        method: 'GET',
        headers: { Authorization: `Bearer ${token}` },
      });
      leadDetailId = pipeline?.data?.items?.[0]?.leadAcquisitionId || pipeline?.data?.[0]?.id;
    }
    console.log('  Lead detail ID:', leadDetailId);
  }

  const browser = await chromium.launch({ headless: true });
  const ctx = await browser.newContext({ viewport: { width: 1440, height: 900 } });
  const page = await ctx.newPage();

  console.log('Logging in...');
  await page.goto(`${BASE}/auth/login`, { waitUntil: 'networkidle' });
  await page.locator('input#email').fill(EMAIL);
  await page.locator('p-password input').fill(PASS);
  await page.locator('.auth-btn button, p-button.auth-btn button, button.p-button').first().click();
  await page.waitForURL(/dashboard|insights/, { timeout: 20000 });
  await page.waitForTimeout(1500);
  console.log('Logged in ✓');

  const shot = async (name, url) => {
    console.log(`Navigating to ${name}...`);
    await page.goto(`${BASE}${url}`, { waitUntil: 'networkidle' });
    await page.waitForTimeout(2500);
    await page.screenshot({ path: `${OUT}/${name}`, fullPage: false });
    console.log(`  Shot: ${name}`);
  };

  // 1. Lead Search (the redesigned "Lead Inbox" table)
  await shot('01-lead-search.png', '/leads/search');

  // 2. Pipeline Kanban
  await shot('02-pipeline-kanban.png', '/leads/pipeline');

  // 3. Unassigned Pool
  await shot('03-unassigned-pool.png', '/leads/unassigned');

  // 4. Lead Detail — use a real ID from acquired leads
  if (leadDetailId) {
    await shot('04-lead-detail.png', `/leads/leads/${leadDetailId}`);
  } else {
    console.log('  Skipping lead detail — no lead ID found');
  }

  // 5. Lost & Archived
  await shot('05-lost-archived.png', '/leads/archived');

  await browser.close();
  console.log('\nAll screenshots saved to', OUT);
})().catch(err => { console.error(err); process.exit(1); });
