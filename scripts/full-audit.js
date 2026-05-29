/**
 * Full EliteLeads audit — screenshots every role's screens + campaign workflow
 */
const { chromium } = require('playwright');
const path = require('path');
const fs = require('fs');
const https = require('https');

const BASE = 'http://localhost:4200';
const OUT = path.join(__dirname, 'screenshots', 'audit');
if (!fs.existsSync(OUT)) fs.mkdirSync(OUT, { recursive: true });

const USERS = {
  admin:      { email: 'admin@example.com',          pass: 'Password@2025',   label: 'admin' },
  manager:    { email: 'manager1@example.com',        pass: 'Password@2025',   label: 'manager' },
  rep:        { email: 'rep1@example.com',            pass: 'Password@2025',   label: 'rep' },
  viewer:     { email: 'rep2@example.com',            pass: 'Password@2025',   label: 'viewer' },
  superadmin: { email: 'superadmin@eliteleads.com',   pass: 'SuperAdmin@2025', label: 'superadmin' },
};

function apiReq(url, opts = {}) {
  return new Promise((res, rej) => {
    const r = https.request(url, { ...opts, rejectUnauthorized: false }, resp => {
      let d = ''; resp.on('data', c => d += c);
      resp.on('end', () => { try { res(JSON.parse(d)); } catch { res(null); } });
    });
    r.on('error', rej);
    if (opts.body) r.write(opts.body);
    r.end();
  });
}

async function login(page, email, pass) {
  await page.goto(`${BASE}/auth/login`, { waitUntil: 'networkidle' });
  await page.locator('input#email').fill(email);
  await page.locator('p-password input').fill(pass);
  await page.locator('.auth-btn button, button.p-button').first().click();
  await page.waitForURL(/dashboard|insights|super-admin/, { timeout: 20000 });
  await page.waitForTimeout(1500);
}

async function shot(page, label, url, waitMs = 2500) {
  try {
    await page.goto(`${BASE}${url}`, { waitUntil: 'networkidle', timeout: 15000 });
    await page.waitForTimeout(waitMs);
    const file = path.join(OUT, `${label}.png`);
    await page.screenshot({ path: file });
    console.log(`  ✓ ${label}`);
    return true;
  } catch (e) {
    console.log(`  ✗ ${label}: ${e.message.split('\n')[0]}`);
    return false;
  }
}

async function runRole(browser, user, screens) {
  console.log(`\n=== ${user.label.toUpperCase()} ===`);
  const ctx = await browser.newContext({ viewport: { width: 1440, height: 900 } });
  const page = await ctx.newPage();
  await login(page, user.email, user.pass);
  for (const [label, url] of screens) {
    await shot(page, `${user.label}--${label}`, url);
  }
  await ctx.close();
}

(async () => {
  // Get a campaign ID and lead acquisition ID from API
  const loginResp = await apiReq('https://localhost:7100/api/auth/login', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ email: 'admin@example.com', password: 'Password@2025' }),
  });
  const token = loginResp?.data?.token;
  let campaignId = 1;
  let acqId = 97;

  if (token) {
    const camps = await apiReq('https://localhost:7100/api/campaigns?page=1&pageSize=1', {
      method: 'GET', headers: { Authorization: `Bearer ${token}` },
    });
    campaignId = camps?.data?.items?.[0]?.id || 1;

    const acq = await apiReq('https://localhost:7100/api/workflow/acquired-leads?page=1&pageSize=1', {
      method: 'GET', headers: { Authorization: `Bearer ${token}` },
    });
    acqId = acq?.data?.items?.[0]?.acquisitionId || 97;
  }
  console.log(`Campaign ID: ${campaignId}, AcqID: ${acqId}`);

  const browser = await chromium.launch({ headless: true });

  // --- ADMIN ---
  await runRole(browser, USERS.admin, [
    ['insights-dashboard',      '/insights/dashboard'],
    ['insights-agency-perf',    '/insights/agency-performance'],
    ['insights-lead-velocity',  '/insights/lead-velocity'],
    ['insights-conversion',     '/insights/conversion-reports'],
    ['leads-search',            '/leads/search'],
    ['leads-inbox',             '/leads/inbox'],
    ['leads-pipeline',          '/leads/pipeline'],
    ['leads-unassigned',        '/leads/unassigned'],
    ['leads-campaigns',         '/leads/campaigns'],
    [`leads-campaign-detail`,   `/leads/campaigns/${campaignId}`],
    ['leads-tasks',             '/leads/tasks'],
    ['leads-archived',          '/leads/archived'],
    [`leads-detail`,            `/leads/leads/${acqId}`],
    ['inventory-listings',      '/inventory/listings'],
    ['inventory-map',           '/inventory/map'],
    ['inventory-logs',          '/inventory/logs'],
    ['data-api-config',         '/data/api-config'],
    ['data-webhooks',           '/data/webhooks'],
    ['data-import',             '/data/import'],
    ['data-source-mapping',     '/data/source-mapping'],
    ['agencies-directory',      '/agencies/directory'],
    ['agencies-dashboard',      '/agencies/dashboard'],
    ['agencies-commissions',    '/agencies/commissions'],
    ['admin-staff',             '/admin/staff'],
    ['admin-rbac',              '/admin/rbac'],
    ['admin-user-permissions',  '/admin/user-permissions'],
    ['admin-audit',             '/admin/audit'],
    ['admin-config',            '/admin/config'],
  ]);

  // --- SALES MANAGER ---
  await runRole(browser, USERS.manager, [
    ['insights-dashboard',    '/insights/dashboard'],
    ['insights-conversion',   '/insights/conversion-reports'],
    ['leads-search',          '/leads/search'],
    ['leads-pipeline',        '/leads/pipeline'],
    ['leads-unassigned',      '/leads/unassigned'],
    ['leads-campaigns',       '/leads/campaigns'],
    ['leads-tasks',           '/leads/tasks'],
    ['agencies-dashboard',    '/agencies/dashboard'],
  ]);

  // --- SALES REP ---
  await runRole(browser, USERS.rep, [
    ['insights-dashboard',    '/insights/dashboard'],
    ['leads-search',          '/leads/search'],
    ['leads-pipeline',        '/leads/pipeline'],
    ['leads-tasks',           '/leads/tasks'],
  ]);

  // --- VIEWER ---
  await runRole(browser, USERS.viewer, [
    ['insights-dashboard',    '/insights/dashboard'],
    ['insights-conversion',   '/insights/conversion-reports'],
  ]);

  // --- SUPER ADMIN ---
  await runRole(browser, USERS.superadmin, [
    ['overview',    '/super-admin/overview'],
    ['agencies',    '/super-admin/agencies'],
    ['plans',       '/super-admin/plans'],
    ['masking',     '/super-admin/masking'],
    ['marketplace', '/super-admin/marketplace'],
  ]);

  // --- CAMPAIGN WORKFLOW (as admin) ---
  console.log('\n=== CAMPAIGN WORKFLOW ===');
  {
    const ctx = await browser.newContext({ viewport: { width: 1440, height: 900 } });
    const page = await ctx.newPage();
    await login(page, USERS.admin.email, USERS.admin.pass);

    // Campaign list
    await shot(page, 'workflow--01-campaign-list', '/leads/campaigns');

    // Campaign detail — overview tab
    await shot(page, 'workflow--02-campaign-detail-overview', `/leads/campaigns/${campaignId}`);

    // Campaign detail — leads tab (click it)
    await page.goto(`${BASE}/leads/campaigns/${campaignId}`, { waitUntil: 'networkidle' });
    await page.waitForTimeout(1500);
    const leadsTab = page.locator('li[role="tab"]').filter({ hasText: 'Leads' });
    if (await leadsTab.count() > 0) {
      await leadsTab.click();
      await page.waitForTimeout(1000);
      await page.screenshot({ path: path.join(OUT, 'workflow--03-campaign-detail-leads.png') });
      console.log('  ✓ workflow--03-campaign-detail-leads');
    }

    // Create new campaign dialog
    await page.goto(`${BASE}/leads/campaigns`, { waitUntil: 'networkidle' });
    await page.waitForTimeout(1000);
    const newBtn = page.locator('button').filter({ hasText: /new campaign/i });
    if (await newBtn.count() > 0) {
      await newBtn.click();
      await page.waitForTimeout(800);
      await page.screenshot({ path: path.join(OUT, 'workflow--04-campaign-create-dialog.png') });
      console.log('  ✓ workflow--04-campaign-create-dialog');
    }

    // Lead quick view — click a lead name in search
    await page.goto(`${BASE}/leads/search`, { waitUntil: 'networkidle' });
    await page.waitForTimeout(1500);
    const leadLink = page.locator('table tbody tr:first-child td:first-child a').first();
    if (await leadLink.count() > 0) {
      await leadLink.click();
      await page.waitForTimeout(1200);
      await page.screenshot({ path: path.join(OUT, 'workflow--05-lead-quick-view.png') });
      console.log('  ✓ workflow--05-lead-quick-view');
    }

    // Filters dialog
    await page.goto(`${BASE}/leads/search`, { waitUntil: 'networkidle' });
    await page.waitForTimeout(1000);
    const filterBtn = page.locator('button').filter({ hasText: /filters/i }).first();
    if (await filterBtn.count() > 0) {
      await filterBtn.click();
      await page.waitForTimeout(1000);
      await page.screenshot({ path: path.join(OUT, 'workflow--06-lead-filters-dialog.png') });
      console.log('  ✓ workflow--06-lead-filters-dialog');
    }

    await ctx.close();
  }

  await browser.close();
  console.log(`\nAll screenshots saved to: ${OUT}`);
})().catch(err => { console.error(err); process.exit(1); });
