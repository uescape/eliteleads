# Landing Page Redesign Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace isolated public pages with a cohesive public site shell (sticky header, footer, seamless nav, dark/light mode) and rewrite the landing page with 7 professional sections.

**Architecture:** A `PublicLayoutComponent` shell wraps all public routes (`/`, `/pricing`, `/contact`) via Angular's router, providing a shared `PublicHeaderComponent` and `PublicFooterComponent`. The `LandingComponent` is rewritten with inline sections. All styling uses only existing CSS custom properties from `variables.css`.

**Tech Stack:** Angular 18+ standalone components, PrimeNG (ButtonModule, DrawerModule, RippleModule), PrimeIcons, existing ThemeService, RouterModule.

---

## File Map

| File                                                                      | Action                                         |
| ------------------------------------------------------------------------- | ---------------------------------------------- |
| `src/app/layout/public-layout/public-layout.component.ts`                 | Create                                         |
| `src/app/layout/public-layout/public-layout.component.html`               | Create                                         |
| `src/app/layout/public-layout/public-layout.component.scss`               | Create                                         |
| `src/app/layout/public-layout/public-header/public-header.component.ts`   | Create                                         |
| `src/app/layout/public-layout/public-header/public-header.component.html` | Create                                         |
| `src/app/layout/public-layout/public-header/public-header.component.scss` | Create                                         |
| `src/app/layout/public-layout/public-footer/public-footer.component.ts`   | Create                                         |
| `src/app/layout/public-layout/public-footer/public-footer.component.html` | Create                                         |
| `src/app/layout/public-layout/public-footer/public-footer.component.scss` | Create                                         |
| `src/app/features/landing/landing.component.ts`                           | Rewrite                                        |
| `src/app/features/landing/landing.component.html`                         | Rewrite                                        |
| `src/app/features/landing/landing.component.scss`                         | Rewrite                                        |
| `src/app/features/pricing/pricing.component.ts`                           | Remove ThemeToggle                             |
| `src/app/features/pricing/pricing.component.html`                         | Remove ThemeToggle tag                         |
| `src/app/features/contact/contact.component.ts`                           | Remove ThemeToggle                             |
| `src/app/features/contact/contact.component.html`                         | Remove ThemeToggle tag                         |
| `src/app/app.routes.ts`                                                   | Nest public routes under PublicLayoutComponent |

---

## Task 1: Create PublicLayoutComponent shell

**Files:**

- Create: `src/app/layout/public-layout/public-layout.component.ts`
- Create: `src/app/layout/public-layout/public-layout.component.html`
- Create: `src/app/layout/public-layout/public-layout.component.scss`

- [ ] **Step 1: Create the component TS**

`src/app/layout/public-layout/public-layout.component.ts`:

```typescript
import { Component } from "@angular/core";
import { RouterModule } from "@angular/router";
import { PublicHeaderComponent } from "./public-header/public-header.component";
import { PublicFooterComponent } from "./public-footer/public-footer.component";

@Component({
  selector: "app-public-layout",
  standalone: true,
  imports: [RouterModule, PublicHeaderComponent, PublicFooterComponent],
  templateUrl: "./public-layout.component.html",
  styleUrl: "./public-layout.component.scss",
})
export class PublicLayoutComponent {}
```

- [ ] **Step 2: Create the template**

`src/app/layout/public-layout/public-layout.component.html`:

```html
<app-public-header></app-public-header>
<main class="public-main">
  <router-outlet></router-outlet>
</main>
<app-public-footer></app-public-footer>
```

- [ ] **Step 3: Create the styles**

`src/app/layout/public-layout/public-layout.component.scss`:

```scss
.public-main {
  min-height: calc(100vh - 64px - 280px);
}
```

- [ ] **Step 4: Commit**

```bash
git add src/app/layout/public-layout/public-layout.component.*
git commit -m "feat: add PublicLayoutComponent shell"
```

---

## Task 2: Create PublicHeaderComponent

**Files:**

- Create: `src/app/layout/public-layout/public-header/public-header.component.ts`
- Create: `src/app/layout/public-layout/public-header/public-header.component.html`
- Create: `src/app/layout/public-layout/public-header/public-header.component.scss`

- [ ] **Step 1: Create the TS**

`src/app/layout/public-layout/public-header/public-header.component.ts`:

```typescript
import { Component, HostListener, OnInit, OnDestroy } from "@angular/core";
import { CommonModule } from "@angular/common";
import { Router, RouterModule } from "@angular/router";
import { ButtonModule } from "primeng/button";
import { DrawerModule } from "primeng/drawer";
import { Subject, takeUntil } from "rxjs";
import { ThemeService } from "../../../core/services/theme.service";

@Component({
  selector: "app-public-header",
  standalone: true,
  imports: [CommonModule, RouterModule, ButtonModule, DrawerModule],
  templateUrl: "./public-header.component.html",
  styleUrl: "./public-header.component.scss",
})
export class PublicHeaderComponent implements OnInit, OnDestroy {
  isScrolled = false;
  mobileMenuOpen = false;
  isDarkMode = false;
  private destroy$ = new Subject<void>();

  constructor(
    public themeService: ThemeService,
    private router: Router,
  ) {}

  ngOnInit(): void {
    this.themeService.theme$.pipe(takeUntil(this.destroy$)).subscribe((t) => {
      this.isDarkMode = t === "dark";
    });
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  @HostListener("window:scroll")
  onScroll(): void {
    this.isScrolled = window.scrollY > 20;
  }

  toggleTheme(): void {
    this.themeService.toggleTheme();
  }

  closeMobileMenu(): void {
    this.mobileMenuOpen = false;
  }

  navigateToAbout(): void {
    this.closeMobileMenu();
    if (this.router.url === "/") {
      const el = document.getElementById("about");
      el?.scrollIntoView({ behavior: "smooth" });
    } else {
      this.router.navigate(["/"]).then(() => {
        setTimeout(() => {
          const el = document.getElementById("about");
          el?.scrollIntoView({ behavior: "smooth" });
        }, 300);
      });
    }
  }
}
```

- [ ] **Step 2: Create the template**

`src/app/layout/public-layout/public-header/public-header.component.html`:

```html
<header class="public-header" [class.scrolled]="isScrolled">
  <div class="header-inner">
    <!-- Logo -->
    <a routerLink="/" class="logo">
      <span class="logo-icon">
        <i class="pi pi-bolt"></i>
      </span>
      <span class="logo-text">EliteLeads</span>
    </a>

    <!-- Desktop Nav -->
    <nav class="desktop-nav">
      <a
        routerLink="/"
        routerLinkActive="active"
        [routerLinkActiveOptions]="{exact:true}"
        class="nav-link"
        >Home</a
      >
      <a routerLink="/pricing" routerLinkActive="active" class="nav-link"
        >Pricing</a
      >
      <a routerLink="/contact" routerLinkActive="active" class="nav-link"
        >Contact</a
      >
      <a class="nav-link" (click)="navigateToAbout()" style="cursor:pointer"
        >About</a
      >
    </nav>

    <!-- Actions -->
    <div class="header-actions">
      <button
        class="theme-btn"
        (click)="toggleTheme()"
        [title]="isDarkMode ? 'Switch to light mode' : 'Switch to dark mode'"
      >
        <i [class]="isDarkMode ? 'pi pi-sun' : 'pi pi-moon'"></i>
      </button>
      <a routerLink="/auth/login" class="btn-ghost">Login</a>
      <a routerLink="/auth/register" class="btn-primary">Get Started</a>
    </div>

    <!-- Mobile Hamburger -->
    <button
      class="hamburger"
      (click)="mobileMenuOpen = true"
      aria-label="Open menu"
    >
      <i class="pi pi-bars"></i>
    </button>
  </div>
</header>

<!-- Mobile Drawer -->
<p-drawer
  [(visible)]="mobileMenuOpen"
  position="right"
  [style]="{width:'280px'}"
>
  <ng-template pTemplate="header">
    <span class="logo-text">EliteLeads</span>
  </ng-template>
  <div class="mobile-nav">
    <a routerLink="/" (click)="closeMobileMenu()" class="mobile-nav-link">
      <i class="pi pi-home"></i> Home
    </a>
    <a
      routerLink="/pricing"
      (click)="closeMobileMenu()"
      class="mobile-nav-link"
    >
      <i class="pi pi-tag"></i> Pricing
    </a>
    <a
      routerLink="/contact"
      (click)="closeMobileMenu()"
      class="mobile-nav-link"
    >
      <i class="pi pi-envelope"></i> Contact
    </a>
    <a
      (click)="navigateToAbout()"
      class="mobile-nav-link"
      style="cursor:pointer"
    >
      <i class="pi pi-info-circle"></i> About
    </a>
    <div class="mobile-actions">
      <a
        routerLink="/auth/login"
        (click)="closeMobileMenu()"
        class="btn-ghost w-full"
        >Login</a
      >
      <a
        routerLink="/auth/register"
        (click)="closeMobileMenu()"
        class="btn-primary w-full"
        >Get Started</a
      >
      <button class="theme-btn" (click)="toggleTheme()">
        <i [class]="isDarkMode ? 'pi pi-sun' : 'pi pi-moon'"></i>
        {{ isDarkMode ? 'Light Mode' : 'Dark Mode' }}
      </button>
    </div>
  </div>
</p-drawer>
```

- [ ] **Step 3: Create the styles**

`src/app/layout/public-layout/public-header/public-header.component.scss`:

```scss
.public-header {
  position: sticky;
  top: 0;
  z-index: 1000;
  background: var(--bg-primary);
  border-bottom: 1px solid transparent;
  transition:
    border-color 0.3s ease,
    box-shadow 0.3s ease,
    background 0.3s ease;

  &.scrolled {
    border-bottom-color: var(--border-color);
    box-shadow: var(--shadow-md);
    backdrop-filter: blur(8px);
  }
}

.header-inner {
  max-width: 1280px;
  margin: 0 auto;
  padding: 0 1.5rem;
  height: 64px;
  display: flex;
  align-items: center;
  gap: 2rem;
}

.logo {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  text-decoration: none;
  flex-shrink: 0;

  .logo-icon {
    width: 36px;
    height: 36px;
    background: linear-gradient(
      135deg,
      var(--primary-color),
      var(--secondary-color)
    );
    border-radius: 8px;
    display: flex;
    align-items: center;
    justify-content: center;

    i {
      color: #fff;
      font-size: 1.1rem;
    }
  }

  .logo-text {
    font-size: 1.25rem;
    font-weight: 700;
    color: var(--text-primary);
    letter-spacing: -0.02em;
  }
}

.desktop-nav {
  display: flex;
  align-items: center;
  gap: 0.25rem;
  flex: 1;

  @media (max-width: 768px) {
    display: none;
  }
}

.nav-link {
  padding: 0.5rem 0.875rem;
  border-radius: 6px;
  font-size: 0.9rem;
  font-weight: 500;
  color: var(--text-secondary);
  text-decoration: none;
  transition:
    color 0.2s,
    background 0.2s;

  &:hover,
  &.active {
    color: var(--primary-color);
    background: var(--bg-tertiary);
  }
}

.header-actions {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  flex-shrink: 0;

  @media (max-width: 768px) {
    display: none;
  }
}

.theme-btn {
  width: 36px;
  height: 36px;
  border: 1px solid var(--border-color);
  border-radius: 8px;
  background: transparent;
  cursor: pointer;
  display: flex;
  align-items: center;
  justify-content: center;
  color: var(--text-secondary);
  transition: all 0.2s;

  &:hover {
    background: var(--bg-tertiary);
    color: var(--primary-color);
  }

  i {
    font-size: 1rem;
  }
}

.btn-ghost {
  padding: 0.5rem 1rem;
  border: 1px solid var(--border-color);
  border-radius: 8px;
  background: transparent;
  color: var(--text-primary);
  font-size: 0.9rem;
  font-weight: 500;
  cursor: pointer;
  text-decoration: none;
  transition: all 0.2s;
  display: inline-flex;
  align-items: center;
  justify-content: center;

  &:hover {
    background: var(--bg-tertiary);
    border-color: var(--primary-color);
    color: var(--primary-color);
  }
}

.btn-primary {
  padding: 0.5rem 1.25rem;
  border: none;
  border-radius: 8px;
  background: var(--primary-color);
  color: #fff;
  font-size: 0.9rem;
  font-weight: 600;
  cursor: pointer;
  text-decoration: none;
  transition: all 0.2s;
  display: inline-flex;
  align-items: center;
  justify-content: center;

  &:hover {
    background: var(--primary-dark);
    transform: translateY(-1px);
    box-shadow: var(--shadow-md);
  }
}

.hamburger {
  display: none;
  margin-left: auto;
  width: 40px;
  height: 40px;
  border: 1px solid var(--border-color);
  border-radius: 8px;
  background: transparent;
  cursor: pointer;
  color: var(--text-primary);
  align-items: center;
  justify-content: center;

  @media (max-width: 768px) {
    display: flex;
  }

  i {
    font-size: 1.1rem;
  }
}

.mobile-nav {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  padding: 0.5rem 0;
}

.mobile-nav-link {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  padding: 0.875rem 1rem;
  border-radius: 8px;
  color: var(--text-secondary);
  text-decoration: none;
  font-size: 0.95rem;
  font-weight: 500;
  transition: all 0.2s;

  &:hover {
    background: var(--bg-tertiary);
    color: var(--primary-color);
  }

  i {
    font-size: 1rem;
  }
}

.mobile-actions {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
  margin-top: 1.5rem;
  padding-top: 1.5rem;
  border-top: 1px solid var(--border-color);

  .theme-btn {
    width: 100%;
    gap: 0.5rem;
    font-size: 0.9rem;
    font-weight: 500;
  }
}

.w-full {
  width: 100%;
}
```

- [ ] **Step 4: Commit**

```bash
git add src/app/layout/public-layout/public-header/
git commit -m "feat: add PublicHeaderComponent with sticky nav, theme toggle, mobile drawer"
```

---

## Task 3: Create PublicFooterComponent

**Files:**

- Create: `src/app/layout/public-layout/public-footer/public-footer.component.ts`
- Create: `src/app/layout/public-layout/public-footer/public-footer.component.html`
- Create: `src/app/layout/public-layout/public-footer/public-footer.component.scss`

- [ ] **Step 1: Create the TS**

`src/app/layout/public-layout/public-footer/public-footer.component.ts`:

```typescript
import { Component } from "@angular/core";
import { RouterModule } from "@angular/router";

@Component({
  selector: "app-public-footer",
  standalone: true,
  imports: [RouterModule],
  templateUrl: "./public-footer.component.html",
  styleUrl: "./public-footer.component.scss",
})
export class PublicFooterComponent {
  currentYear = new Date().getFullYear();
}
```

- [ ] **Step 2: Create the template**

`src/app/layout/public-layout/public-footer/public-footer.component.html`:

```html
<footer class="public-footer">
  <div class="footer-inner">
    <div class="footer-grid">
      <!-- Brand -->
      <div class="footer-brand">
        <div class="logo">
          <span class="logo-icon"><i class="pi pi-bolt"></i></span>
          <span class="logo-text">EliteLeads</span>
        </div>
        <p class="tagline">
          High-quality leads. Ready to convert. Built for agencies that close.
        </p>
      </div>

      <!-- Product -->
      <div class="footer-col">
        <h4>Product</h4>
        <a routerLink="/">Home</a>
        <a routerLink="/pricing">Pricing</a>
        <a routerLink="/contact">Contact</a>
        <a routerLink="/auth/register">Get Started Free</a>
      </div>

      <!-- Company -->
      <div class="footer-col">
        <h4>Company</h4>
        <a routerLink="/" fragment="about">About Us</a>
        <a routerLink="/contact">Support</a>
      </div>

      <!-- Contact -->
      <div class="footer-col">
        <h4>Get in Touch</h4>
        <a routerLink="/contact">Contact Form</a>
        <a routerLink="/auth/login">Sign In</a>
        <a routerLink="/auth/register">Create Account</a>
      </div>
    </div>

    <div class="footer-bottom">
      <span>© {{ currentYear }} EliteLeads. All rights reserved.</span>
    </div>
  </div>
</footer>
```

- [ ] **Step 3: Create the styles**

`src/app/layout/public-layout/public-footer/public-footer.component.scss`:

```scss
.public-footer {
  background: var(--bg-secondary);
  border-top: 1px solid var(--border-color);
  margin-top: auto;
}

.footer-inner {
  max-width: 1280px;
  margin: 0 auto;
  padding: 3rem 1.5rem 1.5rem;
}

.footer-grid {
  display: grid;
  grid-template-columns: 2fr 1fr 1fr 1fr;
  gap: 2.5rem;
  margin-bottom: 2.5rem;

  @media (max-width: 768px) {
    grid-template-columns: 1fr 1fr;
    gap: 2rem;
  }

  @media (max-width: 480px) {
    grid-template-columns: 1fr;
  }
}

.footer-brand {
  .logo {
    display: flex;
    align-items: center;
    gap: 0.5rem;
    margin-bottom: 0.75rem;

    .logo-icon {
      width: 32px;
      height: 32px;
      background: linear-gradient(
        135deg,
        var(--primary-color),
        var(--secondary-color)
      );
      border-radius: 7px;
      display: flex;
      align-items: center;
      justify-content: center;
      i {
        color: #fff;
        font-size: 1rem;
      }
    }

    .logo-text {
      font-size: 1.1rem;
      font-weight: 700;
      color: var(--text-primary);
    }
  }

  .tagline {
    font-size: 0.875rem;
    color: var(--text-secondary);
    line-height: 1.6;
    max-width: 260px;
    margin: 0;
  }
}

.footer-col {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;

  h4 {
    font-size: 0.8rem;
    font-weight: 600;
    text-transform: uppercase;
    letter-spacing: 0.08em;
    color: var(--text-tertiary);
    margin: 0 0 0.5rem 0;
  }

  a {
    font-size: 0.875rem;
    color: var(--text-secondary);
    text-decoration: none;
    transition: color 0.2s;

    &:hover {
      color: var(--primary-color);
    }
  }
}

.footer-bottom {
  border-top: 1px solid var(--border-color);
  padding-top: 1.25rem;
  display: flex;
  align-items: center;
  justify-content: center;

  span {
    font-size: 0.8rem;
    color: var(--text-tertiary);
  }
}
```

- [ ] **Step 4: Commit**

```bash
git add src/app/layout/public-layout/public-footer/
git commit -m "feat: add PublicFooterComponent with 4-column grid"
```

---

## Task 4: Wire public routes under PublicLayoutComponent

**Files:**

- Modify: `src/app/app.routes.ts`

- [ ] **Step 1: Update app.routes.ts**

Replace the three standalone public routes at the top with a nested structure:

```typescript
import { Routes } from "@angular/router";
import { authGuard } from "./core/guards/auth.guard";
import { superAdminGuard } from "./core/guards/super-admin.guard";
import { roleGuard } from "./core/guards/role.guard";
import { LayoutComponent } from "./layout/layout.component";
import { PublicLayoutComponent } from "./layout/public-layout/public-layout.component";

export const routes: Routes = [
  // Public site (header + footer shell)
  {
    path: "",
    component: PublicLayoutComponent,
    children: [
      {
        path: "",
        loadComponent: () =>
          import("./features/landing/landing.component").then(
            (m) => m.LandingComponent,
          ),
        pathMatch: "full",
      },
      {
        path: "pricing",
        loadComponent: () =>
          import("./features/pricing/pricing.component").then(
            (m) => m.PricingComponent,
          ),
      },
      {
        path: "contact",
        loadComponent: () =>
          import("./features/contact/contact.component").then(
            (m) => m.ContactComponent,
          ),
      },
    ],
  },
  // Auth
  {
    path: "auth",
    loadChildren: () =>
      import("./features/auth/auth.routes").then((m) => m.AUTH_ROUTES),
  },
  // No-access
  {
    path: "no-access",
    loadComponent: () =>
      import("./features/auth/components/no-access/no-access.component").then(
        (m) => m.NoAccessComponent,
      ),
  },
  // Super Admin
  {
    path: "super-admin",
    canActivate: [authGuard, superAdminGuard],
    loadChildren: () =>
      import("./features/super-admin/super-admin.routes").then(
        (m) => m.SUPER_ADMIN_ROUTES,
      ),
  },
  // Authenticated shell
  {
    path: "",
    component: LayoutComponent,
    canActivate: [authGuard],
    children: [
      {
        path: "insights",
        canActivate: [roleGuard],
        data: {
          roles: ["Admin", "Sales Manager", "Sales Rep", "Viewer"],
          breadcrumbs: [],
        },
        loadChildren: () =>
          import("./features/insights/insights.routes").then(
            (m) => m.INSIGHTS_ROUTES,
          ),
      },
      {
        path: "leads",
        canActivate: [roleGuard],
        data: {
          roles: ["Admin", "Sales Manager", "Sales Rep"],
          breadcrumbs: [{ label: "Leads" }],
        },
        loadChildren: () =>
          import("./features/lead-center/lead-center.routes").then(
            (m) => m.LEAD_CENTER_ROUTES,
          ),
      },
      {
        path: "inventory",
        canActivate: [roleGuard],
        data: { roles: ["Admin"], breadcrumbs: [{ label: "Inventory" }] },
        loadChildren: () =>
          import("./features/inventory/inventory.routes").then(
            (m) => m.INVENTORY_ROUTES,
          ),
      },
      {
        path: "data",
        canActivate: [roleGuard],
        data: { roles: ["Admin"], breadcrumbs: [{ label: "Data" }] },
        loadChildren: () =>
          import("./features/data/data.routes").then((m) => m.DATA_ROUTES),
      },
      {
        path: "agencies",
        canActivate: [roleGuard],
        data: { roles: ["Admin"], breadcrumbs: [{ label: "Agencies" }] },
        loadChildren: () =>
          import("./features/agencies/agencies.routes").then(
            (m) => m.AGENCIES_ROUTES,
          ),
      },
      {
        path: "admin",
        canActivate: [roleGuard],
        data: { roles: ["Admin"], breadcrumbs: [{ label: "Admin" }] },
        loadChildren: () =>
          import("./features/admin/admin.routes").then((m) => m.ADMIN_ROUTES),
      },
      {
        path: "help",
        loadComponent: () =>
          import("./features/help/help.component").then((m) => m.HelpComponent),
        data: { breadcrumbs: [{ label: "Help" }] },
      },
      {
        path: "profile",
        loadComponent: () =>
          import("./features/admin/components/profile/profile.component").then(
            (m) => m.ProfileComponent,
          ),
      },
      {
        path: "dashboard",
        redirectTo: "/insights/dashboard",
        pathMatch: "full",
      },
      {
        path: "companies",
        redirectTo: "/agencies/directory",
        pathMatch: "full",
      },
      { path: "", redirectTo: "/insights/dashboard", pathMatch: "full" },
    ],
  },
  { path: "**", redirectTo: "" },
];
```

- [ ] **Step 2: Commit**

```bash
git add src/app/app.routes.ts
git commit -m "feat: nest public routes under PublicLayoutComponent shell"
```

---

## Task 5: Remove ThemeToggle from Pricing and Contact pages

**Files:**

- Modify: `src/app/features/pricing/pricing.component.ts`
- Modify: `src/app/features/pricing/pricing.component.html`
- Modify: `src/app/features/contact/contact.component.ts`
- Modify: `src/app/features/contact/contact.component.html`

- [ ] **Step 1: Update pricing.component.ts** — remove ThemeToggleComponent import

```typescript
import { Component } from "@angular/core";
import { CommonModule } from "@angular/common";

@Component({
  selector: "app-pricing",
  standalone: true,
  imports: [CommonModule],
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

- [ ] **Step 2: Remove `<app-theme-toggle>` from pricing.component.html**

Delete the first line `<app-theme-toggle></app-theme-toggle>` from the file.

- [ ] **Step 3: Update contact.component.ts** — remove ThemeToggleComponent import

```typescript
import { Component } from "@angular/core";
import { CommonModule } from "@angular/common";
import { FormsModule } from "@angular/forms";
import { ContactService } from "../../core/services/contact.service";

@Component({
  selector: "app-contact",
  standalone: true,
  imports: [CommonModule, FormsModule],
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
    if (!this.validateForm()) return;
    this.loading = true;
    this.contactService
      .submitForm({ name: this.name, email: this.email, message: this.message })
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

- [ ] **Step 4: Remove `<app-theme-toggle>` from contact.component.html**

Delete the first line `<app-theme-toggle></app-theme-toggle>` from the file.

- [ ] **Step 5: Commit**

```bash
git add src/app/features/pricing/ src/app/features/contact/
git commit -m "refactor: remove floating ThemeToggle from pricing and contact pages"
```

---

## Task 6: Rewrite LandingComponent

**Files:**

- Modify: `src/app/features/landing/landing.component.ts`
- Modify: `src/app/features/landing/landing.component.html`
- Modify: `src/app/features/landing/landing.component.scss`

- [ ] **Step 1: Rewrite landing.component.ts**

```typescript
import { Component } from "@angular/core";
import { CommonModule } from "@angular/common";
import { RouterModule } from "@angular/router";

@Component({
  selector: "app-landing",
  standalone: true,
  imports: [CommonModule, RouterModule],
  templateUrl: "./landing.component.html",
  styleUrls: ["./landing.component.scss"],
})
export class LandingComponent {
  features = [
    {
      icon: "pi-bolt",
      title: "High-Quality Leads",
      description:
        "Access pre-qualified, verified leads that are ready to convert. No tire-kickers, no wasted time.",
    },
    {
      icon: "pi-chart-bar",
      title: "Organize & Prioritize",
      description:
        "Manage your entire sales pipeline with custom stages, tasks, and full activity tracking.",
    },
    {
      icon: "pi-users",
      title: "Team Collaboration",
      description:
        "Assign leads, share notes, and track progress with your entire team in real-time.",
    },
    {
      icon: "pi-trending-up",
      title: "Real Insights",
      description:
        "See which leads convert, which sources perform best, and optimize your entire sales cycle.",
    },
  ];

  steps = [
    {
      number: "01",
      icon: "pi-upload",
      title: "Import Your Leads",
      description:
        "Bring in leads via CSV upload, REST API, or live webhooks. Duplicate detection runs automatically.",
    },
    {
      number: "02",
      icon: "pi-sliders-v",
      title: "Manage Your Pipeline",
      description:
        "Custom pipeline stages, task assignments, activity logs — everything in one dashboard.",
    },
    {
      number: "03",
      icon: "pi-chart-line",
      title: "Convert & Grow",
      description:
        "Turn insights into action. Launch campaigns, tap the marketplace, and scale your agency.",
    },
  ];

  testimonials = [
    {
      initials: "MK",
      name: "Marcus K.",
      company: "Apex Sales Group",
      quote:
        "EliteLeads cut our lead qualification time in half. The pipeline view alone is worth the price.",
    },
    {
      initials: "SR",
      name: "Sarah R.",
      company: "Momentum Agency",
      quote:
        "We went from spreadsheets to a proper CRM overnight. The CSV import and dedup features are exceptional.",
    },
    {
      initials: "JT",
      name: "James T.",
      company: "Vantage Partners",
      quote:
        "The webhook integrations let us push leads from our forms directly into EliteLeads. Seamless.",
    },
  ];

  stats = [
    { value: "10K+", label: "Leads Managed" },
    { value: "500+", label: "Agencies" },
    { value: "99.9%", label: "Uptime" },
  ];

  scrollToHowItWorks(): void {
    document
      .getElementById("how-it-works")
      ?.scrollIntoView({ behavior: "smooth" });
  }
}
```

- [ ] **Step 2: Rewrite landing.component.html**

```html
<!-- HERO -->
<section class="hero">
  <div class="hero-bg"></div>
  <div class="hero-content">
    <div class="hero-badge">
      <i class="pi pi-verified"></i> Trusted by 500+ agencies worldwide
    </div>
    <h1>High-quality leads.<br />Ready to convert.</h1>
    <p>
      Pre-qualified, verified leads and a complete sales pipeline — built for
      agencies that close.
    </p>
    <div class="hero-actions">
      <a routerLink="/auth/register" class="cta-primary">
        <i class="pi pi-arrow-right"></i> Get Started Free
      </a>
      <button class="cta-ghost" (click)="scrollToHowItWorks()">
        <i class="pi pi-play-circle"></i> See How It Works
      </button>
    </div>
    <div class="hero-stats">
      <div class="stat" *ngFor="let s of stats">
        <strong>{{ s.value }}</strong>
        <span>{{ s.label }}</span>
      </div>
    </div>
  </div>
</section>

<!-- FEATURES -->
<section class="section features-section">
  <div class="section-inner">
    <div class="section-header">
      <h2>Everything your sales team needs</h2>
      <p>From lead import to closed deal — one platform, zero duct tape.</p>
    </div>
    <div class="features-grid">
      <div class="feature-card" *ngFor="let f of features">
        <div class="feature-icon-wrap">
          <i [class]="'pi ' + f.icon"></i>
        </div>
        <h3>{{ f.title }}</h3>
        <p>{{ f.description }}</p>
      </div>
    </div>
  </div>
</section>

<!-- HOW IT WORKS -->
<section class="section steps-section" id="how-it-works">
  <div class="section-inner">
    <div class="section-header">
      <h2>How it works</h2>
      <p>Up and running in minutes. No training required.</p>
    </div>
    <div class="steps-grid">
      <div class="step-card" *ngFor="let s of steps">
        <div class="step-number">{{ s.number }}</div>
        <div class="step-icon"><i [class]="'pi ' + s.icon"></i></div>
        <h3>{{ s.title }}</h3>
        <p>{{ s.description }}</p>
      </div>
    </div>
  </div>
</section>

<!-- SOCIAL PROOF -->
<section class="section testimonials-section">
  <div class="section-inner">
    <div class="section-header">
      <h2>Trusted by growing sales teams</h2>
      <p>Real results from real agencies.</p>
    </div>
    <div class="testimonials-grid">
      <div class="testimonial-card" *ngFor="let t of testimonials">
        <div class="testimonial-quote">
          <i class="pi pi-quote-left"></i>
          <p>{{ t.quote }}</p>
        </div>
        <div class="testimonial-author">
          <div class="author-avatar">{{ t.initials }}</div>
          <div>
            <strong>{{ t.name }}</strong>
            <span>{{ t.company }}</span>
          </div>
        </div>
      </div>
    </div>
  </div>
</section>

<!-- ABOUT -->
<section class="section about-section" id="about">
  <div class="section-inner about-inner">
    <div class="about-text">
      <span class="about-label">About EliteLeads</span>
      <h2>Built for agencies that refuse to settle</h2>
      <p>
        EliteLeads was built by sales veterans who were tired of fragmented
        tools, stale data, and CRMs that slowed teams down. We set out to build
        the system we always wanted — one that treats lead quality as seriously
        as your team does.
      </p>
      <ul class="about-list">
        <li>
          <i class="pi pi-check-circle"></i> Every lead pre-qualified and
          verified before it reaches your pipeline
        </li>
        <li>
          <i class="pi pi-check-circle"></i> Full audit trail from first touch
          to closed deal
        </li>
        <li>
          <i class="pi pi-check-circle"></i> API-first architecture — integrates
          with any tool you already use
        </li>
      </ul>
    </div>
    <div class="about-stats">
      <div class="about-stat" *ngFor="let s of stats">
        <strong>{{ s.value }}</strong>
        <span>{{ s.label }}</span>
      </div>
    </div>
  </div>
</section>

<!-- PRICING CTA -->
<section class="section pricing-cta-section">
  <div class="section-inner pricing-cta-inner">
    <div>
      <h2>Simple, transparent pricing</h2>
      <p>Start free. Upgrade when you're ready. No hidden fees.</p>
    </div>
    <a routerLink="/pricing" class="cta-primary">
      View Pricing <i class="pi pi-arrow-right"></i>
    </a>
  </div>
</section>

<!-- CONTACT CTA -->
<section class="section contact-cta-section">
  <div class="section-inner contact-cta-inner">
    <div>
      <h2>Have questions? We're here.</h2>
      <p>Our team responds within one business day.</p>
    </div>
    <a routerLink="/contact" class="cta-ghost-dark">
      Contact Us <i class="pi pi-envelope"></i>
    </a>
  </div>
</section>
```

- [ ] **Step 3: Rewrite landing.component.scss**

```scss
// ── Shared section layout ─────────────────────────────────────────────────
.section {
  padding: 5rem 1.5rem;

  @media (max-width: 768px) {
    padding: 3.5rem 1rem;
  }
}

.section-inner {
  max-width: 1280px;
  margin: 0 auto;
}

.section-header {
  text-align: center;
  margin-bottom: 3.5rem;

  h2 {
    font-size: 2.25rem;
    font-weight: 700;
    color: var(--text-primary);
    margin: 0 0 0.75rem;
    line-height: 1.2;

    @media (max-width: 768px) {
      font-size: 1.75rem;
    }
  }

  p {
    font-size: 1.1rem;
    color: var(--text-secondary);
    margin: 0;
    max-width: 560px;
    margin-left: auto;
    margin-right: auto;
    line-height: 1.6;
  }
}

// ── Hero ──────────────────────────────────────────────────────────────────
.hero {
  position: relative;
  min-height: 88vh;
  display: flex;
  align-items: center;
  justify-content: center;
  overflow: hidden;
  padding: 5rem 1.5rem;
}

.hero-bg {
  position: absolute;
  inset: 0;
  background: linear-gradient(
    135deg,
    var(--primary-color) 0%,
    var(--secondary-color) 100%
  );
  z-index: 0;

  &::before {
    content: "";
    position: absolute;
    inset: 0;
    background:
      radial-gradient(
        circle at 15% 85%,
        rgba(255, 255, 255, 0.12) 0%,
        transparent 45%
      ),
      radial-gradient(
        circle at 85% 15%,
        rgba(255, 255, 255, 0.07) 0%,
        transparent 45%
      );
  }
}

.hero-content {
  position: relative;
  z-index: 1;
  text-align: center;
  max-width: 780px;
  animation: slideInDown 0.7s ease-out;
}

.hero-badge {
  display: inline-flex;
  align-items: center;
  gap: 0.5rem;
  background: rgba(255, 255, 255, 0.15);
  border: 1px solid rgba(255, 255, 255, 0.25);
  color: #fff;
  padding: 0.375rem 1rem;
  border-radius: 100px;
  font-size: 0.85rem;
  font-weight: 500;
  margin-bottom: 1.75rem;
  backdrop-filter: blur(4px);

  i {
    font-size: 0.85rem;
  }
}

.hero-content h1 {
  font-size: 3.75rem;
  font-weight: 800;
  color: #fff;
  line-height: 1.1;
  margin: 0 0 1.25rem;
  letter-spacing: -0.03em;

  @media (max-width: 768px) {
    font-size: 2.5rem;
  }
  @media (max-width: 480px) {
    font-size: 2rem;
  }
}

.hero-content p {
  font-size: 1.2rem;
  color: rgba(255, 255, 255, 0.9);
  max-width: 560px;
  margin: 0 auto 2.25rem;
  line-height: 1.65;

  @media (max-width: 768px) {
    font-size: 1rem;
  }
}

.hero-actions {
  display: flex;
  gap: 1rem;
  justify-content: center;
  flex-wrap: wrap;
  margin-bottom: 3rem;
  animation: slideInUp 0.7s ease-out 0.1s both;
}

.cta-primary {
  display: inline-flex;
  align-items: center;
  gap: 0.5rem;
  padding: 0.875rem 2rem;
  background: #f97316;
  color: #fff;
  font-size: 1rem;
  font-weight: 700;
  border-radius: 10px;
  text-decoration: none;
  border: none;
  cursor: pointer;
  transition: all 0.25s;
  box-shadow: 0 4px 20px rgba(249, 115, 22, 0.45);

  &:hover {
    background: #ea580c;
    transform: translateY(-2px);
    box-shadow: 0 8px 28px rgba(249, 115, 22, 0.55);
  }
}

.cta-ghost {
  display: inline-flex;
  align-items: center;
  gap: 0.5rem;
  padding: 0.875rem 2rem;
  background: rgba(255, 255, 255, 0.15);
  color: #fff;
  font-size: 1rem;
  font-weight: 600;
  border-radius: 10px;
  border: 1px solid rgba(255, 255, 255, 0.35);
  cursor: pointer;
  transition: all 0.25s;
  backdrop-filter: blur(4px);

  &:hover {
    background: rgba(255, 255, 255, 0.25);
    transform: translateY(-2px);
  }
}

.hero-stats {
  display: flex;
  gap: 2rem;
  justify-content: center;
  flex-wrap: wrap;
  animation: fadeInUp 0.7s ease-out 0.25s both;

  .stat {
    display: flex;
    flex-direction: column;
    align-items: center;
    gap: 0.25rem;
    color: rgba(255, 255, 255, 0.9);

    strong {
      font-size: 1.75rem;
      font-weight: 800;
      color: #fff;
    }

    span {
      font-size: 0.8rem;
      font-weight: 500;
      opacity: 0.75;
      text-transform: uppercase;
      letter-spacing: 0.05em;
    }
  }
}

// ── Features ──────────────────────────────────────────────────────────────
.features-section {
  background: var(--bg-primary);
}

.features-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(260px, 1fr));
  gap: 1.5rem;
}

.feature-card {
  padding: 2rem;
  background: var(--bg-secondary);
  border-radius: 14px;
  border: 1px solid var(--border-color);
  transition: all 0.3s ease;

  &:hover {
    transform: translateY(-4px);
    box-shadow: var(--shadow-lg);
    border-color: var(--primary-color);
  }

  h3 {
    font-size: 1.1rem;
    font-weight: 600;
    color: var(--text-primary);
    margin: 1rem 0 0.5rem;
  }

  p {
    font-size: 0.9rem;
    color: var(--text-secondary);
    line-height: 1.65;
    margin: 0;
  }
}

.feature-icon-wrap {
  width: 48px;
  height: 48px;
  background: linear-gradient(
    135deg,
    var(--primary-color),
    var(--secondary-color)
  );
  border-radius: 12px;
  display: flex;
  align-items: center;
  justify-content: center;

  i {
    color: #fff;
    font-size: 1.25rem;
  }
}

// ── Steps ─────────────────────────────────────────────────────────────────
.steps-section {
  background: var(--bg-secondary);
}

.steps-grid {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  gap: 2rem;

  @media (max-width: 768px) {
    grid-template-columns: 1fr;
    gap: 1.5rem;
  }
}

.step-card {
  padding: 2.25rem 2rem;
  background: var(--bg-primary);
  border-radius: 14px;
  border: 1px solid var(--border-color);
  position: relative;

  .step-number {
    font-size: 3.5rem;
    font-weight: 900;
    color: var(--primary-color);
    opacity: 0.12;
    line-height: 1;
    position: absolute;
    top: 1.25rem;
    right: 1.5rem;
    pointer-events: none;
  }

  .step-icon {
    width: 52px;
    height: 52px;
    background: var(--bg-tertiary);
    border-radius: 12px;
    display: flex;
    align-items: center;
    justify-content: center;
    margin-bottom: 1.25rem;

    i {
      font-size: 1.4rem;
      color: var(--primary-color);
    }
  }

  h3 {
    font-size: 1.1rem;
    font-weight: 600;
    color: var(--text-primary);
    margin: 0 0 0.5rem;
  }

  p {
    font-size: 0.9rem;
    color: var(--text-secondary);
    line-height: 1.65;
    margin: 0;
  }
}

// ── Testimonials ──────────────────────────────────────────────────────────
.testimonials-section {
  background: var(--bg-primary);
}

.testimonials-grid {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  gap: 1.5rem;

  @media (max-width: 900px) {
    grid-template-columns: 1fr;
  }
}

.testimonial-card {
  padding: 2rem;

  border-radius: 14px;
  border: 1px solid var(--border-color);
  box-shadow: var(--shadow-sm);
  display: flex;
  flex-direction: column;
  gap: 1.5rem;
}

.testimonial-quote {
  flex: 1;

  i {
    font-size: 1.5rem;
    color: var(--primary-color);
    opacity: 0.5;
    margin-bottom: 0.75rem;
    display: block;
  }

  p {
    font-size: 0.95rem;
    color: var(--text-secondary);
    line-height: 1.7;
    margin: 0;
    font-style: italic;
  }
}

.testimonial-author {
  display: flex;
  align-items: center;
  gap: 0.75rem;

  .author-avatar {
    width: 40px;
    height: 40px;
    border-radius: 50%;
    background: linear-gradient(
      135deg,
      var(--primary-color),
      var(--secondary-color)
    );
    display: flex;
    align-items: center;
    justify-content: center;
    color: #fff;
    font-size: 0.85rem;
    font-weight: 700;
    flex-shrink: 0;
  }

  strong {
    display: block;
    font-size: 0.9rem;
    font-weight: 600;
    color: var(--text-primary);
  }

  span {
    font-size: 0.8rem;
    color: var(--text-tertiary);
  }
}

// ── About ─────────────────────────────────────────────────────────────────
.about-section {
  background: var(--bg-secondary);
}

.about-inner {
  display: grid;
  grid-template-columns: 1fr 340px;
  gap: 4rem;
  align-items: center;

  @media (max-width: 900px) {
    grid-template-columns: 1fr;
    gap: 2.5rem;
  }
}

.about-label {
  display: inline-block;
  font-size: 0.75rem;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.1em;
  color: var(--primary-color);
  margin-bottom: 1rem;
}

.about-text {
  h2 {
    font-size: 2rem;
    font-weight: 700;
    color: var(--text-primary);
    margin: 0 0 1.25rem;
    line-height: 1.2;
  }

  p {
    font-size: 1rem;
    color: var(--text-secondary);
    line-height: 1.7;
    margin: 0 0 1.5rem;
  }
}

.about-list {
  list-style: none;
  padding: 0;
  margin: 0;
  display: flex;
  flex-direction: column;
  gap: 0.75rem;

  li {
    display: flex;
    align-items: flex-start;
    gap: 0.75rem;
    font-size: 0.95rem;
    color: var(--text-secondary);
    line-height: 1.5;

    i {
      color: var(--success-color);
      font-size: 1rem;
      flex-shrink: 0;
      margin-top: 0.1rem;
    }
  }
}

.about-stats {
  background: var(--bg-primary);
  border: 1px solid var(--border-color);
  border-radius: 16px;
  padding: 2.5rem;
  display: flex;
  flex-direction: column;
  gap: 2rem;

  @media (max-width: 900px) {
    flex-direction: row;
    justify-content: space-around;
    padding: 1.5rem;
  }
}

.about-stat {
  text-align: center;

  strong {
    display: block;
    font-size: 2.5rem;
    font-weight: 800;
    color: var(--primary-color);
    line-height: 1;
    margin-bottom: 0.4rem;
  }

  span {
    font-size: 0.85rem;
    color: var(--text-secondary);
    text-transform: uppercase;
    letter-spacing: 0.06em;
    font-weight: 500;
  }
}

// ── Pricing CTA ───────────────────────────────────────────────────────────
.pricing-cta-section {
  background: linear-gradient(
    135deg,
    var(--primary-color) 0%,
    var(--secondary-color) 100%
  );
  padding: 4rem 1.5rem;
}

.pricing-cta-inner {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 2rem;
  flex-wrap: wrap;

  h2 {
    font-size: 1.75rem;
    font-weight: 700;
    color: #fff;
    margin: 0 0 0.5rem;
  }

  p {
    font-size: 1rem;
    color: rgba(255, 255, 255, 0.85);
    margin: 0;
  }
}

// ── Contact CTA ───────────────────────────────────────────────────────────
.contact-cta-section {
  background: var(--bg-tertiary);
  padding: 4rem 1.5rem;
}

.contact-cta-inner {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 2rem;
  flex-wrap: wrap;

  h2 {
    font-size: 1.75rem;
    font-weight: 700;
    color: var(--text-primary);
    margin: 0 0 0.5rem;
  }

  p {
    font-size: 1rem;
    color: var(--text-secondary);
    margin: 0;
  }
}

.cta-ghost-dark {
  display: inline-flex;
  align-items: center;
  gap: 0.5rem;
  padding: 0.875rem 2rem;
  border: 1px solid var(--border-color);
  border-radius: 10px;
  background: var(--bg-primary);
  color: var(--text-primary);
  font-size: 1rem;
  font-weight: 600;
  text-decoration: none;
  cursor: pointer;
  transition: all 0.25s;
  flex-shrink: 0;

  &:hover {
    border-color: var(--primary-color);
    color: var(--primary-color);
    transform: translateY(-2px);
    box-shadow: var(--shadow-md);
  }
}
```

- [ ] **Step 4: Commit**

```bash
git add src/app/features/landing/
git commit -m "feat: rewrite LandingComponent with 7 professional sections"
```

---

## Task 7: Build verification

- [ ] **Step 1: Build the Angular app**

```bash
cd frontend/eliteleads-ui && npm run build -- --configuration=development
```

Expected: `Application bundle generation complete.` with 0 errors.

- [ ] **Step 2: Fix any build errors**, then re-run until clean.

- [ ] **Step 3: Final commit if any fixes applied**

```bash
git add -A
git commit -m "fix: resolve build issues in landing page redesign"
```
