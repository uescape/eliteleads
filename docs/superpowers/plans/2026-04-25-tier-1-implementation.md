# Tier 1 Public Pages Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) to execute this plan task-by-task with review checkpoints.

**Goal:** Implement three production-ready public pages (landing, pricing, contact) with modern design, dark/light themes, responsive layouts, and form validation.

**Architecture:** Modular Angular components with shared theme service, CSS custom properties for theming, vanilla JS for form validation, no external UI frameworks.

**Tech Stack:** Angular (latest), TypeScript, SCSS, CSS custom properties, vanilla JavaScript form handling.

---

## File Structure

```
frontend/eliteleads-ui/src/app/
├── core/
│   ├── services/
│   │   ├── theme.service.ts (NEW)
│   │   └── contact.service.ts (NEW)
│   └── styles/
│       ├── variables.css (NEW - CSS custom properties)
│       └── animations.css (NEW - @keyframes)
│
├── shared/
│   └── components/
│       └── theme-toggle/
│           ├── theme-toggle.component.ts (NEW)
│           ├── theme-toggle.component.html (NEW)
│           └── theme-toggle.component.scss (NEW)
│
├── features/
│   ├── landing/ (NEW)
│   │   ├── landing.component.ts
│   │   ├── landing.component.html
│   │   └── landing.component.scss
│   │
│   ├── pricing/ (NEW)
│   │   ├── pricing.component.ts
│   │   ├── pricing.component.html
│   │   └── pricing.component.scss
│   │
│   └── contact/ (NEW)
│       ├── contact.component.ts
│       ├── contact.component.html
│       └── contact.component.scss
│
└── app.routes.ts (MODIFY - add new routes)
```

---

## Task 1: Create Theme Service & CSS Variables

**Files:**

- Create: `frontend/eliteleads-ui/src/app/core/services/theme.service.ts`
- Create: `frontend/eliteleads-ui/src/app/core/styles/variables.css`
- Create: `frontend/eliteleads-ui/src/app/core/styles/animations.css`

- [ ] **Step 1: Create theme.service.ts**

```typescript
import { Injectable } from "@angular/core";
import { BehaviorSubject, Observable } from "rxjs";

@Injectable({
  providedIn: "root",
})
export class ThemeService {
  private themeSubject = new BehaviorSubject<"light" | "dark">(
    this.getInitialTheme(),
  );
  public theme$: Observable<"light" | "dark"> =
    this.themeSubject.asObservable();

  constructor() {
    this.applyTheme(this.themeSubject.value);
  }

  private getInitialTheme(): "light" | "dark" {
    const stored = localStorage.getItem("theme");
    if (stored === "light" || stored === "dark") {
      return stored;
    }
    return window.matchMedia("(prefers-color-scheme: dark)").matches
      ? "dark"
      : "light";
  }

  toggleTheme(): void {
    const newTheme = this.themeSubject.value === "dark" ? "light" : "dark";
    this.setTheme(newTheme);
  }

  setTheme(theme: "light" | "dark"): void {
    this.themeSubject.next(theme);
    localStorage.setItem("theme", theme);
    this.applyTheme(theme);
  }

  private applyTheme(theme: "light" | "dark"): void {
    document.documentElement.setAttribute("data-theme", theme);
  }
}
```

- [ ] **Step 2: Create variables.css**

```css
:root {
  --bg-primary: #ffffff;
  --bg-secondary: #f8fafc;
  --text-primary: #0f172a;
  --text-secondary: #475569;
  --text-muted: #64748b;
  --border: #e2e8f0;
  --card-bg: #ffffff;
  --input-bg: #ffffff;
  --input-border: #cbd5e1;
  --color-blue: #2563eb;
  --color-blue-light: #dbeafe;
  --color-orange: #f97316;
  --color-emerald: #10b981;
  --shadow-sm: 0 2px 8px rgba(0, 0, 0, 0.06);
  --shadow-md: 0 8px 20px rgba(0, 0, 0, 0.1);
  --shadow-lg: 0 16px 40px rgba(0, 0, 0, 0.12);
}

@media (prefers-color-scheme: dark) {
  :root {
    --bg-primary: #0f172a;
    --bg-secondary: #1e293b;
    --text-primary: #f1f5f9;
    --text-secondary: #cbd5e1;
    --text-muted: #94a3b8;
    --border: #334155;
    --card-bg: #1e293b;
    --input-bg: #1e293b;
    --input-border: #475569;
    --color-blue: #3b82f6;
    --color-blue-light: #1e3a8a;
    --color-orange: #fb923c;
    --color-emerald: #34d399;
    --shadow-sm: 0 2px 8px rgba(0, 0, 0, 0.3);
    --shadow-md: 0 8px 20px rgba(0, 0, 0, 0.4);
    --shadow-lg: 0 16px 40px rgba(0, 0, 0, 0.5);
  }
}

[data-theme="dark"] {
  --bg-primary: #0f172a;
  --bg-secondary: #1e293b;
  --text-primary: #f1f5f9;
  --text-secondary: #cbd5e1;
  --text-muted: #94a3b8;
  --border: #334155;
  --card-bg: #1e293b;
  --input-bg: #1e293b;
  --input-border: #475569;
  --color-blue: #3b82f6;
  --color-blue-light: #1e3a8a;
  --color-orange: #fb923c;
  --color-emerald: #34d399;
}

[data-theme="light"] {
  --bg-primary: #ffffff;
  --bg-secondary: #f8fafc;
  --text-primary: #0f172a;
  --text-secondary: #475569;
  --text-muted: #64748b;
  --border: #e2e8f0;
  --card-bg: #ffffff;
  --input-bg: #ffffff;
  --input-border: #cbd5e1;
  --color-blue: #2563eb;
  --color-blue-light: #dbeafe;
  --color-orange: #f97316;
  --color-emerald: #10b981;
}

body {
  background: var(--bg-primary);
  color: var(--text-primary);
  transition:
    background-color 0.3s ease,
    color 0.3s ease;
}
```

- [ ] **Step 3: Create animations.css**

```css
@keyframes slideInDown {
  from {
    opacity: 0;
    transform: translateY(-30px);
  }
  to {
    opacity: 1;
    transform: translateY(0);
  }
}

@keyframes slideInUp {
  from {
    opacity: 0;
    transform: translateY(30px);
  }
  to {
    opacity: 1;
    transform: translateY(0);
  }
}

@keyframes fadeInDown {
  from {
    opacity: 0;
    transform: translateY(-20px);
  }
  to {
    opacity: 1;
    transform: translateY(0);
  }
}

@keyframes fadeInUp {
  from {
    opacity: 0;
    transform: translateY(20px);
  }
  to {
    opacity: 1;
    transform: translateY(0);
  }
}

@keyframes scaleIn {
  from {
    transform: scale(0.8);
    opacity: 0;
  }
  to {
    transform: scale(1);
    opacity: 1;
  }
}

@keyframes float {
  0%,
  100% {
    transform: translateY(0);
  }
  50% {
    transform: translateY(-8px);
  }
}
```

- [ ] **Step 4: Verify CSS loads in styles.css**

Update `frontend/eliteleads-ui/src/styles.css` to import:

```css
@import "app/core/styles/variables.css";
@import "app/core/styles/animations.css";

* {
  transition:
    background-color 0.3s ease,
    color 0.3s ease,
    border-color 0.3s ease,
    transform 0.3s ease;
}
```

- [ ] **Step 5: Commit**

```bash
git add frontend/eliteleads-ui/src/app/core/services/theme.service.ts
git add frontend/eliteleads-ui/src/app/core/styles/variables.css
git add frontend/eliteleads-ui/src/app/core/styles/animations.css
git add frontend/eliteleads-ui/src/styles.css
git commit -m "feat: add theme service and CSS variables for light/dark mode"
```

---

## Task 2: Create Theme Toggle Component

**Files:**

- Create: `frontend/eliteleads-ui/src/app/shared/components/theme-toggle/theme-toggle.component.ts`
- Create: `frontend/eliteleads-ui/src/app/shared/components/theme-toggle/theme-toggle.component.html`
- Create: `frontend/eliteleads-ui/src/app/shared/components/theme-toggle/theme-toggle.component.scss`

- [ ] **Step 1: Create component TypeScript**

```typescript
import { Component, OnInit } from "@angular/core";
import { CommonModule } from "@angular/common";
import { ThemeService } from "../../../core/services/theme.service";

@Component({
  selector: "app-theme-toggle",
  standalone: true,
  imports: [CommonModule],
  templateUrl: "./theme-toggle.component.html",
  styleUrls: ["./theme-toggle.component.scss"],
})
export class ThemeToggleComponent implements OnInit {
  isDarkMode = false;

  constructor(private themeService: ThemeService) {}

  ngOnInit(): void {
    this.themeService.theme$.subscribe((theme) => {
      this.isDarkMode = theme === "dark";
    });
  }

  toggleTheme(): void {
    this.themeService.toggleTheme();
  }
}
```

- [ ] **Step 2: Create component HTML**

```html
<button
  (click)="toggleTheme()"
  class="theme-toggle"
  [title]="isDarkMode ? 'Switch to light mode' : 'Switch to dark mode'"
>
  {{ isDarkMode ? '☀️' : '🌙' }}
</button>
```

- [ ] **Step 3: Create component SCSS**

```scss
.theme-toggle {
  position: fixed;
  top: 20px;
  right: 20px;
  z-index: 1000;
  display: flex;
  align-items: center;
  justify-content: center;
  width: 44px;
  height: 44px;

  border: 1px solid var(--border);
  border-radius: 12px;
  font-size: 20px;
  cursor: pointer;
  box-shadow: var(--shadow-md);
  transition: all 0.3s ease;

  &:hover {
    transform: scale(1.1);
  }
}
```

- [ ] **Step 4: Commit**

```bash
git add frontend/eliteleads-ui/src/app/shared/components/theme-toggle/
git commit -m "feat: add theme toggle component with fixed positioning"
```

---

## Task 3: Create Landing Component

**Files:**

- Create: `frontend/eliteleads-ui/src/app/features/landing/landing.component.ts`
- Create: `frontend/eliteleads-ui/src/app/features/landing/landing.component.html`
- Create: `frontend/eliteleads-ui/src/app/features/landing/landing.component.scss`

- [ ] **Step 1: Create landing TypeScript**

```typescript
import { Component } from "@angular/core";
import { CommonModule } from "@angular/common";
import { ThemeToggleComponent } from "../../shared/components/theme-toggle/theme-toggle.component";

@Component({
  selector: "app-landing",
  standalone: true,
  imports: [CommonModule, ThemeToggleComponent],
  templateUrl: "./landing.component.html",
  styleUrls: ["./landing.component.scss"],
})
export class LandingComponent {
  features = [
    {
      icon: "🎯",
      title: "High-Quality Leads",
      description:
        "Access pre-qualified, verified leads that are ready to convert. No tire-kickers.",
    },
    {
      icon: "📊",
      title: "Organize & Prioritize",
      description:
        "Manage your entire sales pipeline with custom stages, tasks, and activity tracking.",
    },
    {
      icon: "👥",
      title: "Team Collaboration",
      description:
        "Assign leads, share notes, and track progress with your entire team in real-time.",
    },
    {
      icon: "📈",
      title: "Real Insights",
      description:
        "See which leads convert, which sources perform best, and optimize your sales cycle.",
    },
  ];
}
```

- [ ] **Step 2: Create landing HTML**

```html
<app-theme-toggle></app-theme-toggle>

<div class="landing-container">
  <div class="hero">
    <div class="hero-content">
      <h1>High-quality leads. Ready to convert.</h1>
      <p>
        Get pre-qualified, verified leads and manage your entire sales pipeline
        in one powerful platform.
      </p>
      <div class="hero-buttons">
        <button class="btn btn-primary">🚀 Sign Up Free</button>
        <button class="btn btn-secondary">📖 Learn More</button>
      </div>
    </div>
  </div>

  <div class="features-grid">
    <div class="feature-card" *ngFor="let feature of features">
      <div class="feature-icon">{{ feature.icon }}</div>
      <h3>{{ feature.title }}</h3>
      <p>{{ feature.description }}</p>
    </div>
  </div>
</div>
```

- [ ] **Step 3: Create landing SCSS**

```scss
.landing-container {
  max-width: 1200px;
  margin: 0 auto;
  padding: 80px 20px;
}

.hero {
  text-align: center;
  margin-bottom: 80px;
  padding: 60px 40px;
  background: linear-gradient(
    135deg,
    var(--color-blue) 0%,
    var(--color-blue) 0.5%,
    var(--bg-secondary) 100%
  );
  border-radius: 20px;
  border: 1px solid var(--border);
  box-shadow: var(--shadow-lg);
  position: relative;
  overflow: hidden;

  &::before {
    content: "";
    position: absolute;
    top: -50%;
    right: -10%;
    width: 300px;
    height: 300px;
    background: radial-gradient(circle, var(--color-blue) 0%, transparent 70%);
    opacity: 0.1;
    border-radius: 50%;
  }
}

.hero-content {
  position: relative;
  z-index: 1;
  animation: slideInDown 0.6s ease;
}

.hero h1 {
  font-size: clamp(32px, 6vw, 56px);
  font-weight: 800;
  background: linear-gradient(135deg, var(--color-blue), var(--color-orange));
  -webkit-background-clip: text;
  -webkit-text-fill-color: transparent;
  background-clip: text;
  margin-bottom: 20px;
  line-height: 1.1;
}

.hero p {
  font-size: 18px;
  color: var(--text-secondary);
  margin-bottom: 40px;
  max-width: 600px;
  margin-left: auto;
  margin-right: auto;
  animation: slideInUp 0.6s ease 0.1s both;
}

.hero-buttons {
  display: flex;
  gap: 16px;
  justify-content: center;
  flex-wrap: wrap;
  animation: slideInUp 0.6s ease 0.2s both;
}

.btn {
  padding: 14px 32px;
  border: none;
  border-radius: 10px;
  font-weight: 600;
  cursor: pointer;
  font-size: 15px;
  position: relative;
  overflow: hidden;
  transition: all 0.3s ease;

  &::before {
    content: "";
    position: absolute;
    top: 0;
    left: -100%;
    width: 100%;
    height: 100%;
    background: rgba(255, 255, 255, 0.2);
    transition: left 0.3s ease;
  }

  &:hover::before {
    left: 100%;
  }
}

.btn-primary {
  background: var(--color-orange);
  color: white;
  box-shadow: 0 8px 20px rgba(249, 115, 22, 0.3);

  &:hover {
    transform: translateY(-4px);
    box-shadow: 0 12px 28px rgba(249, 115, 22, 0.4);
  }
}

.btn-secondary {
  background: transparent;
  color: var(--color-blue);
  border: 2px solid var(--color-blue);

  &:hover {
    background: var(--color-blue-light);
    transform: translateY(-4px);
  }
}

.features-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(280px, 1fr));
  gap: 32px;
  margin-top: 20px;
}

.feature-card {
  border: 1px solid var(--border);
  padding: 32px;
  border-radius: 14px;
  transition: all 0.3s ease;
  position: relative;
  overflow: hidden;

  &::before {
    content: "";
    position: absolute;
    top: 0;
    left: 0;
    width: 4px;
    height: 0;
    background: linear-gradient(
      to bottom,
      var(--color-blue),
      var(--color-orange)
    );
    transition: height 0.3s ease;
  }

  &:hover {
    border-color: var(--color-blue);
    box-shadow: var(--shadow-lg);
    transform: translateY(-8px);

    &::before {
      height: 100%;
    }
  }
}

.feature-icon {
  font-size: 40px;
  margin-bottom: 16px;
  display: inline-block;
  background: var(--color-blue-light);
  padding: 12px 14px;
  border-radius: 10px;
  animation: float 3s ease-in-out infinite;
}

.feature-card h3 {
  color: var(--text-primary);
  margin-bottom: 12px;
  font-size: 18px;
  font-weight: 700;
}

.feature-card p {
  color: var(--text-secondary);
  font-size: 14px;
  line-height: 1.7;
  margin: 0;
}

@media (max-width: 768px) {
  .landing-container {
    padding: 40px 16px;
  }
  .hero {
    padding: 40px 20px;
    margin-bottom: 60px;
  }
  .hero h1 {
    font-size: 28px;
  }
  .hero p {
    font-size: 16px;
  }
  .features-grid {
    gap: 24px;
  }
  .feature-card {
    padding: 24px;
  }
}
```

- [ ] **Step 4: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/landing/
git commit -m "feat: implement landing page with hero section and features grid"
```

---

## Task 4: Create Pricing Component

**Files:**

- Create: `frontend/eliteleads-ui/src/app/features/pricing/pricing.component.ts`
- Create: `frontend/eliteleads-ui/src/app/features/pricing/pricing.component.html`
- Create: `frontend/eliteleads-ui/src/app/features/pricing/pricing.component.scss`

- [ ] **Step 1: Create pricing TypeScript**

```typescript
import { Component } from "@angular/core";
import { CommonModule } from "@angular/common";
import { ThemeToggleComponent } from "../../shared/components/theme-toggle/theme-toggle.component";

@Component({
  selector: "app-pricing",
  standalone: true,
  imports: [CommonModule, ThemeToggleComponent],
  templateUrl: "./pricing.component.html",
  styleUrls: ["./pricing.component.scss"],
})
export class PricingComponent {
  billingType: "monthly" | "annual" = "monthly";
  proPriceMonthly = "$99";
  proPriceAnnual = "$95.20";
  proBillingNote = "/month";

  setBilling(type: "monthly" | "annual"): void {
    this.billingType = type;
    if (type === "annual") {
      this.proPriceMonthly = this.proPriceAnnual;
      this.proBillingNote = "/month (billed $1,142.40/year)";
    } else {
      this.proPriceMonthly = "$99";
      this.proBillingNote = "/month";
    }
  }
}
```

- [ ] **Step 2: Create pricing HTML**

```html
<app-theme-toggle></app-theme-toggle>

<div class="pricing-container">
  <div class="pricing-header">
    <h2>💰 Simple, Transparent Pricing</h2>
    <p>Choose the plan that fits your team. Upgrade anytime.</p>
  </div>

  <div class="billing-toggle">
    <button
      class="toggle-btn"
      [class.active]="billingType === 'monthly'"
      (click)="setBilling('monthly')"
    >
      📅 Monthly
    </button>
    <button
      class="toggle-btn"
      [class.active]="billingType === 'annual'"
      (click)="setBilling('annual')"
    >
      📊 Annual
    </button>
    <div class="savings-badge" *ngIf="billingType === 'annual'">
      💰 Save 20%
    </div>
  </div>

  <div class="pricing-cards">
    <!-- Free -->
    <div class="pricing-card">
      <div class="card-header">
        <div class="card-name">🚀 Free</div>
        <div class="card-description">Perfect to get started</div>
        <div class="card-price">$0</div>
        <div class="card-price-period">/forever</div>
      </div>
      <div class="card-features">
        <ul>
          <li>Up to 50 leads (lifetime)</li>
          <li>Basic lead tracking</li>
          <li class="unavailable">Pipeline & tasks</li>
          <li class="unavailable">Activity log</li>
        </ul>
      </div>
      <div class="card-footer">
        <button class="btn btn-secondary">Start Free</button>
      </div>
    </div>

    <!-- Pro (Featured) -->
    <div class="pricing-card featured">
      <div class="card-badge">⭐ MOST POPULAR</div>
      <div class="card-header">
        <div class="card-name">✨ Pro</div>
        <div class="card-description">For growing sales teams</div>
        <div class="card-price">{{ proPriceMonthly }}</div>
        <div class="card-price-period">{{ proBillingNote }}</div>
      </div>
      <div class="card-features">
        <ul>
          <li>Up to 500 leads/month</li>
          <li>Pipeline & tasks</li>
          <li>Activity log</li>
          <li>Data export</li>
        </ul>
      </div>
      <div class="card-footer">
        <button class="btn btn-primary">Start Free Trial</button>
      </div>
    </div>

    <!-- Team -->
    <div class="pricing-card">
      <div class="card-header">
        <div class="card-name">👑 Team</div>
        <div class="card-description">For agencies & enterprises</div>
        <div class="card-price">Custom</div>
        <div class="card-price-period">/month</div>
      </div>
      <div class="card-features">
        <ul>
          <li>Unlimited leads</li>
          <li>Unlimited users</li>
          <li>Full pipeline suite</li>
          <li>Team RBAC</li>
        </ul>
      </div>
      <div class="card-footer">
        <button class="btn btn-secondary">Contact Sales</button>
      </div>
    </div>
  </div>

  <div class="comparison-section">
    <h3>📋 Detailed Feature Comparison</h3>
    <table class="feature-table">
      <thead>
        <tr>
          <th>Feature</th>
          <th style="text-align:center">Free</th>
          <th style="text-align:center">Pro</th>
          <th style="text-align:center">Team</th>
        </tr>
      </thead>
      <tbody>
        <tr>
          <td><strong>Max Monthly Leads</strong></td>
          <td style="text-align:center">50</td>
          <td style="text-align:center;font-weight:bold">500</td>
          <td style="text-align:center">Unlimited</td>
        </tr>
        <tr>
          <td><strong>Max Users</strong></td>
          <td style="text-align:center">1</td>
          <td style="text-align:center">1</td>
          <td style="text-align:center">Unlimited</td>
        </tr>
        <tr>
          <td><strong>Pipeline & Tasks</strong></td>
          <td style="text-align:center">✕</td>
          <td style="text-align:center">✓</td>
          <td style="text-align:center">✓</td>
        </tr>
      </tbody>
    </table>
  </div>
</div>
```

- [ ] **Step 3: Create pricing SCSS (abbreviated)**

```scss
.pricing-container {
  max-width: 1200px;
  margin: 0 auto;
  padding: 60px 20px;
}

.pricing-header {
  text-align: center;
  margin-bottom: 60px;
  animation: fadeInDown 0.6s ease;

  h2 {
    font-size: clamp(28px, 5vw, 44px);
    font-weight: 800;
    color: var(--text-primary);
    margin-bottom: 12px;
  }

  p {
    font-size: 18px;
    color: var(--text-secondary);
  }
}

.billing-toggle {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 20px;
  margin-bottom: 60px;
  animation: fadeInUp 0.6s ease 0.1s both;
}

.toggle-btn {
  padding: 10px 20px;
  border: 2px solid var(--border);
  background: transparent;
  color: var(--text-primary);
  border-radius: 10px;
  cursor: pointer;
  font-weight: 600;
  font-size: 15px;
  transition: all 0.3s ease;

  &.active {
    background: var(--color-blue);
    color: white;
    border-color: var(--color-blue);
    box-shadow: 0 8px 20px rgba(37, 99, 235, 0.3);
  }
}

.savings-badge {
  background: linear-gradient(135deg, var(--color-emerald), #06b6d4);
  color: white;
  padding: 8px 16px;
  border-radius: 20px;
  font-size: 13px;
  font-weight: 700;
  animation: scaleIn 0.3s ease;
}

.pricing-cards {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(300px, 1fr));
  gap: 32px;
  margin-bottom: 60px;
  animation: fadeInUp 0.6s ease 0.2s both;
}

.pricing-card {
  border: 2px solid var(--border);
  border-radius: 16px;
  overflow: hidden;
  display: flex;
  flex-direction: column;
  transition: all 0.3s ease;
  position: relative;

  &::before {
    content: "";
    position: absolute;
    top: 0;
    left: 0;
    right: 0;
    height: 3px;
    background: linear-gradient(90deg, var(--color-blue), var(--color-orange));
    transform: scaleX(0);
    transform-origin: left;
    transition: transform 0.3s ease;
  }

  &:hover {
    border-color: var(--color-blue);
    box-shadow: var(--shadow-lg);
    transform: translateY(-12px);

    &::before {
      transform: scaleX(1);
    }
  }

  &.featured {
    border-color: var(--color-blue);
    box-shadow: var(--shadow-lg);
    transform: scale(1.05);
  }
}

.card-badge {
  position: absolute;
  top: -12px;
  left: 50%;
  transform: translateX(-50%);
  background: linear-gradient(135deg, var(--color-blue), var(--color-orange));
  color: white;
  padding: 8px 18px;
  border-radius: 20px;
  font-size: 12px;
  font-weight: 700;
  z-index: 10;
}

.card-header {
  padding: 32px 28px;
  flex: 1;

  &.featured {
    margin-top: 12px;
  }
}

.card-name {
  font-size: 22px;
  font-weight: 700;
  color: var(--text-primary);
  margin-bottom: 8px;
}

.card-description {
  color: var(--text-secondary);
  font-size: 14px;
  margin-bottom: 28px;
}

.card-price {
  font-size: 40px;
  font-weight: 800;
  color: var(--text-primary);
  margin-bottom: 4px;
}

.card-price-period {
  font-size: 14px;
  color: var(--text-muted);
}

.card-features {
  border-top: 1px solid var(--border);
  padding-top: 28px;
  margin-top: 28px;
  padding: 0 28px;

  ul {
    list-style: none;
    padding: 0;
    margin: 0;
  }

  li {
    padding: 12px 0;
    color: var(--text-secondary);
    font-size: 14px;
    display: flex;
    align-items: center;
    gap: 10px;

    &::before {
      content: "✓";
      color: var(--color-emerald);
      font-weight: bold;
      font-size: 18px;
    }

    &.unavailable {
      color: var(--text-muted);

      &::before {
        content: "✕";
        color: var(--text-muted);
      }
    }
  }
}

.card-footer {
  padding: 28px;
}

.btn {
  width: 100%;
  padding: 14px;
  border: none;
  border-radius: 10px;
  font-weight: 600;
  cursor: pointer;
  font-size: 15px;
  transition: all 0.3s ease;
  position: relative;
  overflow: hidden;

  &::before {
    content: "";
    position: absolute;
    top: 0;
    left: -100%;
    width: 100%;
    height: 100%;
    background: rgba(255, 255, 255, 0.2);
    transition: left 0.3s ease;
  }

  &:hover::before {
    left: 100%;
  }
}

.btn-primary {
  background: linear-gradient(135deg, var(--color-orange), #ea580c);
  color: white;
  box-shadow: 0 8px 20px rgba(249, 115, 22, 0.3);

  &:hover {
    transform: translateY(-2px);
    box-shadow: 0 12px 28px rgba(249, 115, 22, 0.4);
  }
}

.btn-secondary {
  background: var(--border);
  color: var(--text-primary);

  &:hover {
    background: var(--color-blue);
    color: white;
    transform: translateY(-2px);
  }
}

.comparison-section {
  border: 1px solid var(--border);
  border-radius: 16px;
  padding: 40px;
  animation: fadeInUp 0.6s ease 0.3s both;

  h3 {
    font-size: 24px;
    font-weight: 700;
    color: var(--text-primary);
    margin-bottom: 32px;
  }
}

.feature-table {
  width: 100%;
  border-collapse: collapse;
  font-size: 14px;

  th {
    text-align: left;
    padding: 16px;
    color: var(--text-primary);
    font-weight: 700;
    border-bottom: 2px solid var(--border);
    background: var(--bg-secondary);
  }

  td {
    padding: 16px;
    border-bottom: 1px solid var(--border);
    color: var(--text-secondary);
  }

  tr:hover {
    background: var(--bg-secondary);
  }
}

@media (max-width: 768px) {
  .pricing-container {
    padding: 40px 16px;
  }
  .pricing-card.featured {
    transform: scale(1);
  }
  .comparison-section {
    padding: 24px;
  }
}
```

- [ ] **Step 4: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/pricing/
git commit -m "feat: implement pricing page with billing toggle and feature comparison"
```

---

## Task 5: Create Contact Component

**Files:**

- Create: `frontend/eliteleads-ui/src/app/features/contact/contact.component.ts`
- Create: `frontend/eliteleads-ui/src/app/features/contact/contact.component.html`
- Create: `frontend/eliteleads-ui/src/app/features/contact/contact.component.scss`
- Create: `frontend/eliteleads-ui/src/app/core/services/contact.service.ts`

- [ ] **Step 1: Create contact.service.ts**

```typescript
import { Injectable } from "@angular/core";
import { HttpClient } from "@angular/common/http";
import { Observable } from "rxjs";

export interface ContactFormData {
  name: string;
  email: string;
  message: string;
}

@Injectable({
  providedIn: "root",
})
export class ContactService {
  private apiUrl = "/api/contact";

  constructor(private http: HttpClient) {}

  submitForm(data: ContactFormData): Observable<any> {
    return this.http.post(this.apiUrl, data);
  }
}
```

- [ ] **Step 2: Create contact TypeScript**

```typescript
import { Component } from "@angular/core";
import { CommonModule, FormsModule } from "@angular/common";
import { ThemeToggleComponent } from "../../shared/components/theme-toggle/theme-toggle.component";
import { ContactService } from "../../core/services/contact.service";

@Component({
  selector: "app-contact",
  standalone: true,
  imports: [CommonModule, FormsModule, ThemeToggleComponent],
  templateUrl: "./contact.component.html",
  styleUrls: ["./contact.component.scss"],
})
export class ContactComponent {
  name = "";
  email = "";
  message = "";
  submitted = false;
  loading = false;
  errors: Record<string, string> = {};

  constructor(private contactService: ContactService) {}

  submitForm(event: Event): void {
    event.preventDefault();
    this.errors = {};

    if (!this.validateForm()) {
      return;
    }

    this.loading = true;
    this.contactService
      .submitForm({
        name: this.name,
        email: this.email,
        message: this.message,
      })
      .subscribe({
        next: () => {
          this.submitted = true;
          this.loading = false;
          this.name = "";
          this.email = "";
          this.message = "";
          setTimeout(() => {
            this.submitted = false;
          }, 5000);
        },
        error: () => {
          this.loading = false;
          this.errors["submit"] = "Failed to send message. Please try again.";
        },
      });
  }

  private validateForm(): boolean {
    let isValid = true;

    if (!this.name.trim()) {
      this.errors["name"] = "Please enter your name";
      isValid = false;
    }

    const emailRegex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
    if (!this.email.trim() || !emailRegex.test(this.email)) {
      this.errors["email"] = "Please enter a valid email";
      isValid = false;
    }

    if (!this.message.trim()) {
      this.errors["message"] = "Please enter a message";
      isValid = false;
    }

    return isValid;
  }
}
```

- [ ] **Step 3: Create contact HTML**

```html
<app-theme-toggle></app-theme-toggle>

<div class="contact-container">
  <div class="contact-header">
    <h2>📬 Get in Touch</h2>
    <p>
      Have questions about EliteLeads? We'd love to hear from you. Send us a
      message and we'll respond as soon as possible.
    </p>
  </div>

  <div class="contact-content">
    <!-- Form -->
    <div>
      <form (ngSubmit)="submitForm($event)">
        <div class="form-success" *ngIf="submitted">
          ✓ Thank you! We've received your message and will get back to you
          soon.
        </div>

        <div class="form-group" [class.error]="errors['name']">
          <label class="form-label" for="name">Your Name *</label>
          <input
            type="text"
            id="name"
            [(ngModel)]="name"
            name="name"
            class="form-input"
            placeholder="John Smith"
            required
          />
          <div class="form-error" *ngIf="errors['name']">
            {{ errors['name'] }}
          </div>
        </div>

        <div class="form-group" [class.error]="errors['email']">
          <label class="form-label" for="email">Email Address *</label>
          <input
            type="email"
            id="email"
            [(ngModel)]="email"
            name="email"
            class="form-input"
            placeholder="john@example.com"
            required
          />
          <div class="form-error" *ngIf="errors['email']">
            {{ errors['email'] }}
          </div>
        </div>

        <div class="form-group" [class.error]="errors['message']">
          <label class="form-label" for="message">Message *</label>
          <textarea
            id="message"
            [(ngModel)]="message"
            name="message"
            class="form-textarea"
            placeholder="Tell us what you're interested in..."
            required
          ></textarea>
          <div class="form-error" *ngIf="errors['message']">
            {{ errors['message'] }}
          </div>
        </div>

        <button type="submit" class="form-button" [disabled]="loading">
          {{ loading ? '⏳ Sending...' : '🚀 Send Message' }}
        </button>
        <p
          style="font-size:13px; color:var(--text-muted); margin-top:14px; text-align:center"
        >
          We typically respond within 24 hours
        </p>
      </form>
    </div>

    <!-- Info Cards -->
    <div class="contact-info">
      <!-- Quick Contact -->
      <div class="info-section">
        <h3>📧 Quick Contact</h3>
        <div class="info-item">
          <div class="info-label">Email</div>
          <div class="info-value">
            <a href="mailto:support@eliteleads.com">support@eliteleads.com</a>
          </div>
        </div>
        <div class="info-item">
          <div class="info-label">Phone</div>
          <div class="info-value">
            <a href="tel:+18885551234">+1 (888) 555-1234</a>
          </div>
        </div>
        <div class="info-divider"></div>
        <div class="response-badge">⏱️ Average Response: 24 hours or less</div>
      </div>

      <!-- FAQs -->
      <div class="info-section">
        <h3>❓ Need Quick Answers?</h3>
        <p>
          Check out our frequently asked questions or browse the user guide for
          common topics.
        </p>
        <a href="#" class="faq-button">📚 Browse FAQs</a>
      </div>

      <!-- Social -->
      <div class="info-section">
        <h3>🌐 Follow Us</h3>
        <p>Stay updated with the latest EliteLeads features and tips.</p>
        <div class="social-links">
          <a href="#" class="social-link" title="LinkedIn">𝕷</a>
          <a href="#" class="social-link" title="Twitter">𝕯</a>
          <a href="#" class="social-link" title="Facebook">ⓕ</a>
        </div>
      </div>
    </div>
  </div>
</div>
```

- [ ] **Step 4: Create contact SCSS (abbreviated)**

```scss
.contact-container {
  max-width: 1000px;
  margin: 0 auto;
  padding: 60px 20px;
}

.contact-header {
  text-align: center;
  margin-bottom: 60px;
  animation: slideInDown 0.6s ease;

  h2 {
    font-size: clamp(28px, 5vw, 44px);
    font-weight: 800;
    color: var(--text-primary);
    margin-bottom: 16px;
  }

  p {
    font-size: 16px;
    color: var(--text-secondary);
    max-width: 600px;
    margin: 0 auto;
    line-height: 1.7;
  }
}

.contact-content {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 48px;
  animation: fadeInUp 0.6s ease 0.1s both;
}

.contact-form {
  background: var(--bg-secondary);
  padding: 40px;
  border-radius: 16px;
  border: 1px solid var(--border);
}

.form-group {
  margin-bottom: 28px;

  &.error .form-input,
  &.error .form-textarea {
    border-color: #dc2626;
    background: rgba(220, 38, 38, 0.05);
  }

  &.error .form-error {
    display: block;
  }
}

.form-label {
  display: block;
  margin-bottom: 10px;
  font-weight: 600;
  color: var(--text-primary);
  font-size: 14px;
}

.form-input,
.form-textarea {
  width: 100%;
  padding: 14px 16px;
  border: 2px solid var(--input-border);
  border-radius: 10px;
  font-size: 14px;
  background: var(--input-bg);
  color: var(--text-primary);
  font-family: inherit;
  transition: all 0.3s ease;

  &:focus {
    outline: none;
    border-color: var(--color-blue);
    box-shadow: 0 0 0 4px rgba(37, 99, 235, 0.1);
    transform: translateY(-2px);
  }
}

.form-textarea {
  resize: vertical;
  min-height: 120px;
}

.form-error {
  display: none;
  color: #dc2626;
  font-size: 12px;
  margin-top: 6px;
}

.form-button {
  width: 100%;
  background: linear-gradient(135deg, var(--color-orange), #ea580c);
  color: white;
  border: none;
  padding: 16px;
  border-radius: 10px;
  font-weight: 700;
  font-size: 15px;
  cursor: pointer;
  box-shadow: 0 8px 20px rgba(249, 115, 22, 0.3);
  transition: all 0.3s ease;

  &:hover:not(:disabled) {
    transform: translateY(-4px);
    box-shadow: 0 12px 28px rgba(249, 115, 22, 0.4);
  }

  &:disabled {
    opacity: 0.6;
    cursor: not-allowed;
  }
}

.form-success {
  background: rgba(16, 185, 129, 0.15);
  border: 2px solid var(--color-emerald);
  color: var(--color-emerald);
  padding: 16px;
  border-radius: 10px;
  margin-bottom: 24px;
  font-size: 14px;
  font-weight: 600;
  animation: slideInDown 0.3s ease;
}

.contact-info {
  display: flex;
  flex-direction: column;
  gap: 32px;
}

.info-section {
  padding: 32px;
  border: 1px solid var(--border);
  border-radius: 16px;
  transition: all 0.3s ease;
  animation: fadeInUp 0.6s ease forwards;

  &:nth-child(1) {
    animation-delay: 0.2s;
  }
  &:nth-child(2) {
    animation-delay: 0.3s;
  }
  &:nth-child(3) {
    animation-delay: 0.4s;
  }

  &:hover {
    border-color: var(--color-blue);
    box-shadow: var(--shadow-lg);
    transform: translateY(-6px);
  }

  h3 {
    font-size: 18px;
    font-weight: 700;
    color: var(--text-primary);
    margin-bottom: 20px;
  }

  p {
    color: var(--text-secondary);
    font-size: 14px;
    margin-bottom: 18px;
    line-height: 1.7;
  }
}

.info-item {
  margin-bottom: 18px;

  &:last-child {
    margin-bottom: 0;
  }
}

.info-label {
  font-size: 12px;
  font-weight: 700;
  color: var(--text-muted);
  text-transform: uppercase;
  letter-spacing: 1px;
  margin-bottom: 8px;
}

.info-value {
  font-size: 16px;
  color: var(--text-primary);

  a {
    color: var(--color-blue);
    text-decoration: none;
    font-weight: 600;

    &:hover {
      color: var(--color-orange);
      text-decoration: underline;
    }
  }
}

.info-divider {
  height: 1px;
  background: var(--border);
  margin: 20px 0;
}

.response-badge {
  background: linear-gradient(
    135deg,
    rgba(37, 99, 235, 0.1),
    rgba(6, 182, 212, 0.1)
  );
  border: 2px solid var(--color-blue);
  color: var(--color-blue);
  padding: 14px;
  border-radius: 10px;
  font-size: 13px;
  margin-top: 20px;
  font-weight: 600;
}

.faq-button {
  display: inline-block;
  padding: 12px 24px;
  background: var(--color-blue);
  color: white;
  border-radius: 10px;
  text-decoration: none;
  font-weight: 600;
  transition: all 0.3s ease;

  &:hover {
    background: var(--color-orange);
    transform: translateY(-2px);
    box-shadow: 0 8px 20px rgba(37, 99, 235, 0.3);
  }
}

.social-links {
  display: flex;
  gap: 14px;
}

.social-link {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 44px;
  height: 44px;
  background: var(--border);
  border-radius: 10px;
  text-decoration: none;
  color: var(--text-primary);
  transition: all 0.3s ease;
  font-size: 20px;

  &:hover {
    background: var(--color-blue);
    color: white;
    transform: translateY(-4px);
    box-shadow: 0 8px 20px rgba(37, 99, 235, 0.3);
  }
}

@media (max-width: 768px) {
  .contact-content {
    grid-template-columns: 1fr;
  }
  .contact-form {
    padding: 28px;
  }
  .info-section {
    padding: 24px;
  }
}
```

- [ ] **Step 5: Commit**

```bash
git add frontend/eliteleads-ui/src/app/core/services/contact.service.ts
git add frontend/eliteleads-ui/src/app/features/contact/
git commit -m "feat: implement contact page with form validation and info cards"
```

---

## Task 6: Update Routes & Wrap Up

**Files:**

- Modify: `frontend/eliteleads-ui/src/app/app.routes.ts`

- [ ] **Step 1: Add new routes**

Update `app.routes.ts`:

```typescript
import { Routes } from "@angular/router";
import { LandingComponent } from "./features/landing/landing.component";
import { PricingComponent } from "./features/pricing/pricing.component";
import { ContactComponent } from "./features/contact/contact.component";

export const routes: Routes = [
  { path: "", component: LandingComponent },
  { path: "pricing", component: PricingComponent },
  { path: "contact", component: ContactComponent },
  // ... existing routes
];
```

- [ ] **Step 2: Test all pages load**

Run `ng serve` and visit:

- `http://localhost:4200` (landing)
- `http://localhost:4200/pricing` (pricing)
- `http://localhost:4200/contact` (contact)

Verify:

- Pages render
- Theme toggle works (light/dark)
- Responsive on mobile
- Animations play on load

- [ ] **Step 3: Commit**

```bash
git add frontend/eliteleads-ui/src/app/app.routes.ts
git commit -m "feat: add routes for landing, pricing, and contact pages"
```

---

## Success Criteria

✅ All 3 pages created and styled  
✅ Dark/light theme toggle functional  
✅ Responsive design tested  
✅ Form validation working  
✅ Animations and transitions smooth  
✅ All pages navigate correctly

Plan complete and saved to `docs/superpowers/plans/2026-04-25-tier-1-implementation.md`.

**Two execution options:**

**1. Subagent-Driven (recommended)** - Fresh subagent per task, review checkpoints

**2. Inline Execution** - Execute tasks in this session with checkpoints

Which approach?
