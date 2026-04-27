# EliteLeads Public Site — Landing Page Design Spec

**Date:** 2026-04-27
**Status:** Approved

---

## Problem

The existing landing, pricing, and contact pages are isolated components with no shared navigation, no footer, and floating theme toggles awkwardly placed in page corners. There is no About section. The pages feel disconnected and unprofessional.

---

## Goal

A cohesive, professional public-facing site with a shared layout shell, seamless navigation, dark/light mode integration matching the app's existing theme system, and a conversion-focused landing page.

---

## Architecture

### Shared Public Layout Shell

Introduce `PublicLayoutComponent` wrapping all public routes. Mirrors the pattern of the existing authenticated `LayoutComponent`.

```
PublicLayoutComponent
  ├── PublicHeaderComponent   (logo, nav, Login, Get Started, theme toggle)
  ├── <router-outlet>         (Landing / Pricing / Contact)
  └── PublicFooterComponent   (links, brand, copyright)
```

**Route change:** Nest `''`, `pricing`, and `contact` under `PublicLayoutComponent` in `app.routes.ts`.

**Remove** floating `<app-theme-toggle>` from `LandingComponent`, `PricingComponent`, and `ContactComponent` — theme toggle moves to the header.

---

## Components

### 1. `PublicLayoutComponent`
- `src/app/layout/public-layout/`
- Renders header + `<router-outlet>` + footer
- No logic; pure shell

### 2. `PublicHeaderComponent`
- `src/app/layout/public-layout/public-header/`
- **Left:** SVG logo mark + "EliteLeads" wordmark
- **Center (desktop):** nav links — Home · Pricing · Contact · About (About scrolls to `#about` anchor on landing page, navigates to `/` first if not already there)
- **Right:** theme toggle icon button + `Login` (outlined) + `Get Started` (primary filled → `/auth/register`)
- **Sticky** with `position: sticky; top: 0; z-index: 1000` + backdrop blur + bottom border
- **Mobile (<768px):** hamburger button opens a slide-in sidebar (PrimeNG `Sidebar`) containing nav links and action buttons stacked vertically
- Theme-aware: uses `var(--bg-primary)`, `var(--border-color)`, `var(--text-primary)`

### 3. `PublicFooterComponent`
- `src/app/layout/public-layout/public-footer/`
- 4-column grid (desktop), stacked (mobile):
  - **Brand:** logo, tagline, theme swatch
  - **Product:** Home, Pricing, Features, Contact
  - **Company:** About, Blog (placeholder), Careers (placeholder)
  - **Contact:** email address, support link
- Bottom bar: `© 2026 EliteLeads. All rights reserved.`
- Background: `var(--bg-secondary)`; border-top: `var(--border-color)`

### 4. `LandingComponent` (redesigned)
Sections in order:

#### Hero
- Full-viewport gradient background (existing gradient kept: `--primary-color` → `--secondary-color`)
- Headline: "High-quality leads. Ready to convert."
- Subline: "Pre-qualified, verified leads and a complete sales pipeline — built for agencies that close."
- Two CTA buttons: `Get Started Free` (orange/accent) + `See How It Works` (ghost, scrolls to #how-it-works)
- Animated stat strip below buttons: "10,000+ Leads Managed · 500+ Agencies · 99.9% Uptime"

#### Features (existing, upgraded)
- 4 cards, replace emoji icons with PrimeIcons (`pi-bolt`, `pi-chart-bar`, `pi-users`, `pi-trending-up`)
- Keep existing card hover animation
- Section title + subtitle above the grid

#### How It Works (`#how-it-works`)
- 3 numbered steps in a horizontal row (vertical on mobile):
  1. Import your leads — CSV, API, or webhook
  2. Manage your pipeline — stages, tasks, activity tracking
  3. Convert and grow — insights, campaigns, marketplace
- Each step: large number, PrimeIcon, title, description

#### Social Proof
- Section heading: "Trusted by growing sales teams"
- 3 testimonial cards: avatar initial, name, company, quote (static placeholder content)
- Card background: `var(--card-bg)`; shadow: `var(--shadow-md)`

#### About (`#about`)
- Two-column layout: text left, stat panel right
- Text: mission statement paragraph + 3 bullet differentiators
- Stat panel: 3 large stats (e.g. "500+ Agencies", "10K+ Leads", "99.9% Uptime") on `--bg-tertiary` background

#### Pricing CTA strip
- Full-width band with headline "Simple, transparent pricing" + `View Pricing` button → `/pricing`
- Background: subtle gradient using `--primary-color` at low opacity

#### Contact CTA strip
- Full-width band with headline "Have questions? We're here." + `Contact Us` button → `/contact`
- Background: `--bg-secondary`

---

## Theme Integration

- All components use only CSS custom properties from `variables.css` — zero hardcoded colors
- `[data-theme="dark"]` and `[data-theme="light"]` attributes drive all color changes via existing CSS variables
- `ThemeService.toggleTheme()` is called from the header toggle; `theme$` observable drives `isDarkMode` state
- Transition: `background-color 0.3s ease, color 0.3s ease` already in `styles.scss`

---

## Navigation Behaviour

| Click target | Behaviour |
|---|---|
| Home | `routerLink="/"` |
| Pricing | `routerLink="/pricing"` |
| Contact | `routerLink="/contact"` |
| About | If on `/`, scroll to `#about`. If on another page, navigate to `/#about` |
| Login | `routerLink="/auth/login"` |
| Get Started | `routerLink="/auth/register"` |
| Footer links | Same as header |

Active route is highlighted in the header nav using `routerLinkActive`.

---

## Styling Rules

- All SCSS uses CSS variables; no hardcoded hex values
- Responsive breakpoints: `768px` (tablet), `1024px` (desktop)
- PrimeIcons used for all icons (already loaded globally)
- Animations: use existing `slideInDown`, `slideInUp`, `float` from `animations.css`
- No new CSS framework or library introduced

---

## Files Changed / Created

| File | Action |
|---|---|
| `src/app/layout/public-layout/public-layout.component.ts/.html/.scss` | Create |
| `src/app/layout/public-layout/public-header/public-header.component.ts/.html/.scss` | Create |
| `src/app/layout/public-layout/public-footer/public-footer.component.ts/.html/.scss` | Create |
| `src/app/features/landing/landing.component.ts/.html/.scss` | Rewrite |
| `src/app/features/pricing/pricing.component.ts` | Remove ThemeToggle import |
| `src/app/features/pricing/pricing.component.html` | Remove `<app-theme-toggle>` |
| `src/app/features/contact/contact.component.ts` | Remove ThemeToggle import |
| `src/app/features/contact/contact.component.html` | Remove `<app-theme-toggle>` |
| `src/app/app.routes.ts` | Nest public routes under PublicLayoutComponent |
