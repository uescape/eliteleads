# Tier 1 Public Pages Design Specification
**Date:** 2026-04-25  
**Status:** Approved  
**Scope:** Landing Page, Pricing Page, Contact Page  

---

## Goal

Create three production-ready public-facing pages for EliteLeads SaaS platform with modern, aesthetically polished design that converts visitors and supports dark/light themes.

---

## Brand Identity

### Color Palette (Palette B: Premium Blue)
| Role | Light Mode | Dark Mode | Usage |
|------|-----------|-----------|-------|
| Primary | #0f172a (Slate) | #f1f5f9 (Text) | Headers, primary text |
| Secondary | #2563eb (Blue) | #3b82f6 (Bright Blue) | Links, highlights, CTAs |
| Success | #10b981 (Emerald) | #34d399 (Bright Emerald) | Checkmarks, badges, positive state |
| CTA | #f97316 (Orange) | #fb923c (Bright Orange) | Primary buttons, calls-to-action |
| Background | #ffffff | #0f172a | Page background |
| Secondary BG | #f8fafc | #1e293b | Sections, cards |
| Border | #e2e8f0 | #334155 | Dividers, card borders |
| Text Secondary | #475569 | #cbd5e1 | Supporting text |
| Text Muted | #64748b | #94a3b8 | Disabled, muted text |

### Typography
- **Headlines:** System font stack (-apple-system, BlinkMacSystemFont, Segoe UI, Roboto)
- **Body:** Same system font
- **Font Weights:** 600 (labels), 700 (subheadings), 800 (main headlines)
- **Line Height:** 1.6 (body), 1.2 (headlines)

### Shadows
| Level | Light Mode | Dark Mode |
|-------|-----------|-----------|
| Small | 0 2px 8px rgba(0,0,0,0.06) | 0 2px 8px rgba(0,0,0,0.3) |
| Medium | 0 8px 20px rgba(0,0,0,0.1) | 0 8px 20px rgba(0,0,0,0.4) |
| Large | 0 16px 40px rgba(0,0,0,0.12) | 0 16px 40px rgba(0,0,0,0.5) |

---

## Page Specifications

### 1. Landing Page (`/`)

**Purpose:** Hero page introducing EliteLeads, showcasing value propositions, and driving sign-up conversions.

**Core Message:**
- Headline: "High-quality leads. Ready to convert."
- Subheading: "Get pre-qualified, verified leads and manage your entire sales pipeline in one powerful platform."

**Sections:**

#### Hero Section
- Full-width hero with gradient background (Blue → lighter Blue)
- Gradient text headline (Blue → Orange) with `background-clip: text`
- Supporting copy explaining value prop
- Two CTAs: Primary (Orange "Sign Up Free") + Secondary (Blue outline "Learn More")
- Decorative gradient orb in background (subtle, 10% opacity)
- Entrance animation: Headlines fade/slide in from top, buttons from bottom with stagger

#### Features Grid (4-column, responsive to 1-column mobile)
- **Quality Leads:** 🎯 icon, description
- **Organize & Prioritize:** 📊 icon, description
- **Team Collaboration:** 👥 icon, description
- **Real Insights:** 📈 icon, description

**Card Styling:**
- White/Dark cards with 1px border
- 4px left border accent (0px → 100% height on hover)
- Hover: Lift 8px, Blue border, shadow-lg
- Icon: 40px, floats up/down continuously (float animation)
- Icon container: Blue-light background, 12px padding, rounded

**Animations:**
- Page load: Headlines slide in top, copy fades in, buttons slide in bottom (0.1s stagger)
- Icon floating: 3s infinite ease-in-out cycle
- Hover: Card translateY(-8px), shadow increase
- Button hover: Shimmer effect (left-to-right white overlay), translateY(-4px)

**Responsive:**
- Desktop: 1200px max-width, 80px top/bottom padding
- Tablet: Adjust column count, 40px padding
- Mobile: 16px padding, 40px top/bottom, single column

---

### 2. Pricing Page (`/pricing`)

**Purpose:** Display subscription tiers, enable annual/monthly toggle, and drive Pro plan conversions.

**Header Section**
- Centered title: "💰 Simple, Transparent Pricing"
- Subheading: "Choose the plan that fits your team. Upgrade anytime."
- Page load animation: Fade in top

**Billing Toggle** (Month/Year)
- Two buttons: "📅 Monthly" | "📊 Annual"
- Active state: Blue background, white text, shadow
- Toggle animation: Smooth transitions on price updates
- When annual selected: Show "💰 Save 20%" badge (green gradient, animation scaleIn 0.3s)
- Pro pricing: $99/mo → $95.20/mo (displayed as "/month (billed $1,142.40/year)")

**Pricing Cards** (3-column grid, responsive)

#### Free Tier
- Icon: 🚀
- Title: "Free"
- Price: $0 / forever
- Features: 
  - ✓ Up to 50 leads (lifetime)
  - ✓ Basic lead tracking
  - ✕ Pipeline & tasks
  - ✕ Activity log
- CTA: "Start Free" (gray secondary button)

#### Pro Tier (Featured)
- Badge: "⭐ MOST POPULAR" (gradient Blue→Orange, positioned absolute top -12px)
- Scale: 1.05x (featured size)
- Border: Blue, 2px, shadow-lg
- Icon: ✨
- Title: "Pro"
- Price: $99 / month (or $95.20 with annual)
- Features:
  - ✓ Up to 500 leads/month
  - ✓ Pipeline & tasks
  - ✓ Activity log
  - ✓ Data export
- CTA: "Start Free Trial" (Orange primary button)
- Top accent bar: Gradient Blue→Orange, scaleX(0) → scaleX(1) on hover

#### Team Tier
- Icon: 👑
- Title: "Team"
- Price: Custom / month
- Features:
  - ✓ Unlimited leads
  - ✓ Unlimited users
  - ✓ Full pipeline suite
  - ✓ Team RBAC
- CTA: "Contact Sales" (gray secondary button)

**Card Styling:**
- Border: 2px, 16px border-radius
- Top accent bar (3px) with gradient, scaleX 0→1 on hover
- Hover: Lift 12px, Blue border, shadow-lg
- Featured card: Permanently highlighted, 1.05x scale
- List items: ✓ (green) for available, ✕ (muted) for unavailable
- Animations: Page load fade-in with 0.2s stagger per card

**Feature Comparison Table**
- Title: "📋 Detailed Feature Comparison"
- Columns: Feature | Free | Pro | Team
- Rows:
  - Max Monthly Leads: 50 / 500 / Unlimited
  - Max Users: 1 / 1 / Unlimited
  - Pipeline & Tasks: ✕ / ✓ / ✓
  - Data Export: ✕ / ✓ / ✓
  - Campaigns: ✕ / ✕ / ✓
  - Team RBAC: ✕ / ✕ / ✓
- Styling: Hover rows highlight with bg-secondary
- Expandable details (collapsible on mobile for space)

**Page Load Animations:**
- Header: fade-in-down 0.6s
- Billing toggle: fade-in-up 0.6s 0.1s
- Cards: fade-in-up 0.6s 0.2s
- Comparison table: fade-in-up 0.6s 0.3s

**Responsive:**
- Desktop: Grid 3-column auto-fit 300px min
- Tablet: 2-column or 1-column
- Mobile: Full width, single column, featured card scale back to 1x

---

### 3. Contact Page (`/contact`)

**Purpose:** Provide simple contact form and support information.

**Header Section**
- Title: "📬 Get in Touch"
- Subheading: "Have questions about EliteLeads? We'd love to hear from you. Send us a message and we'll respond as soon as possible."
- Centered, max-width 600px
- Animation: slide-in-down 0.6s

**Two-Column Layout** (1-column on mobile)

#### Left: Contact Form
- Background: Secondary (light blue/dark slate)
- Decorative gradient orb (5% opacity)
- Padding: 40px
- Border: 1px, 16px radius
- All form fields required (*)

**Form Fields:**
1. **Name**
   - Input, placeholder "John Smith"
   - On focus: Blue border, 0 0 0 4px blue shadow, lift 2px
   - On error: Red border, red bg (5% opacity)

2. **Email**
   - Input type="email", placeholder "john@example.com"
   - Same focus/error styling

3. **Message**
   - Textarea, min-height 120px
   - Placeholder "Tell us what you're interested in..."
   - Same focus/error styling

**Submit Button**
- Text: "🚀 Send Message"
- Gradient Orange→DarkerOrange
- Shadow: 0 8px 20px orange 30%
- Hover: lift 4px, shadow increase, shimmer effect
- Disabled: opacity 0.6, no hover
- Loading text: "⏳ Sending..."
- On success: Show green success message "✓ Thank you! We've received your message and will get back to you soon."
- Form clears after success

**Form Validation:**
- Client-side only
- Show red border + error text below field if empty or invalid
- Email regex validation
- Success message slides in, auto-hides after 5s

#### Right: Contact Info Cards (3 sections)

**Quick Contact Card**
- Title: "📧 Quick Contact"
- Email: support@eliteleads.com (clickable link)
- Phone: +1 (888) 555-1234 (clickable tel: link)
- Divider line
- Response badge: "⏱️ Average Response: 24 hours or less"
- Badge styling: Gradient blue/cyan background, blue border
- Hover: Lift 6px, border→blue, shadow-lg

**FAQs Card**
- Title: "❓ Need Quick Answers?"
- Copy: "Check out our frequently asked questions or browse the user guide for common topics."
- Button: "📚 Browse FAQs" (blue, rounded 10px, hover→orange)
- Hover: Lift 6px, shadow-lg

**Social Card**
- Title: "🌐 Follow Us"
- Copy: "Stay updated with the latest EliteLeads features and tips."
- Social icons: LinkedIn (𝕷), Twitter (𝕯), Facebook (ⓕ)
- Icon styling: 44x44px, gray background, 10px radius
- Hover: Blue background, white icon, lift 4px, shadow

**Card Animations:**
- Page load: Each card fades in from bottom with 0.1s delay
- Hover: lift 6px, border→blue, shadow increase

**Responsive:**
- Desktop: 2-column (form left, info right)
- Tablet/Mobile: 1-column (form on top, info stacked below)
- Form padding: 28px on mobile
- Card padding: 24px on mobile

---

## Theme Support

**Implementation:**
- CSS custom properties (variables) for all colors
- `@media (prefers-color-scheme: dark)` for OS preference detection
- `[data-theme="dark"]` / `[data-theme="light"]` attributes for manual override
- localStorage persistence: `theme` key stores user choice
- Smooth transitions: All color changes transition 0.3s ease

**Theme Toggle Button**
- Position: Fixed top-right (20px, 20px)
- Icon: ☀️ (light mode) / 🌙 (dark mode)
- Background: Card background (changes with theme)
- Border: 1px, 12px radius
- Padding: 10px 14px
- Shadow: medium
- Hover: Scale 1.1, smooth transition
- Backdrop filter: blur(8px) optional for polish

**Color Adjustments per Theme:**
- Light mode: High contrast, clean whites/grays
- Dark mode: Softer brightness, adjusted Emerald/Orange slightly brighter
- Shadows deeper in dark mode

---

## Animations & Transitions

**Entrance Animations:**
- `slideInDown`: opacity 0→1, translateY -30px→0, 0.6s ease
- `slideInUp`: opacity 0→1, translateY 30px→0, 0.6s ease (with 0.1-0.3s delays)
- `fadeInDown`: opacity 0→1, translateY -20px→0, 0.6s ease
- `fadeInUp`: opacity 0→1, translateY 20px→0, 0.6s ease
- `scaleIn`: scale 0.8→1, opacity 0→1, 0.3s ease (for badges)

**Interactive Animations:**
- Button shimmer: White overlay slides left→right on hover
- Card hover: translateY -4px to -12px
- Icon float: sine wave 3s infinite (up/down 8px)
- Form focus: translateY -2px, blue shadow
- Toggle active: Smooth background/color transitions

**Global Transitions:**
- `transition: all 0.3s ease` on interactive elements
- Background, color, border all fade smoothly
- Transform animations have separate timing (0.3s)

---

## Responsive Design

**Breakpoints:**
- Desktop: 1200px+ (full layout)
- Tablet: 768px-1199px (2-column → 1-column, adjusted spacing)
- Mobile: 320px-767px (full single column, tighter spacing)

**Mobile Optimizations:**
- Touch-friendly button sizes: 44px minimum height
- Form inputs: 16px padding (prevents zoom on iOS)
- Font scaling: `clamp()` for responsive typography
- Spacing: Reduced from 60px/80px to 40px
- Cards: Full width with adjusted padding
- Theme toggle: Same position but slightly larger padding on mobile

**Media Queries:**
- Landing: Adjust grid from 4-col to 1-col, hero padding 40px→24px
- Pricing: Grid auto-fit minmax(300px, 1fr), featured card scale 1x on mobile
- Contact: Form + info stack vertically, card padding reduced

---

## Technical Implementation

### HTML Structure
- Semantic HTML: `<header>`, `<section>`, `<form>`, `<article>`
- Accessibility: Proper `<label>` associations, ARIA roles where needed
- Form: `<input type="email">` for email, `<textarea>` for messages
- Theme toggle: Fixed `<button>` with data-theme attribute on `<html>`

### CSS
- CSS custom properties (variables) with light/dark fallbacks
- No frameworks (pure CSS, no Tailwind/Bootstrap)
- CSS Grid for card layouts (auto-fit, minmax patterns)
- Flexbox for navigation, buttons
- Media queries for responsive
- Animations via `@keyframes`

### JavaScript
- Form validation (client-side regex, empty checks)
- Theme toggle: localStorage, document attribute setting
- Form submission: PreventDefault, validation, success message animation
- No external libraries (vanilla JS only)

### Accessibility
- Form labels with proper `for` attributes
- Color contrast ratios meet WCAG AA
- Focus states on all interactive elements
- Semantic HTML structure
- Keyboard navigation support

---

## Success Criteria

| Metric | Target | Status |
|--------|--------|--------|
| All 3 pages created | Landing, Pricing, Contact | ✓ Designed |
| Dark/Light theme support | Toggle + OS detection + persistence | ✓ Designed |
| Responsive design | Mobile, Tablet, Desktop | ✓ Designed |
| Animations | Entrance + hover + interactions | ✓ Designed |
| Form validation | Client-side, error messages | ✓ Designed |
| Accessibility | WCAG AA, semantic HTML | ✓ Designed |
| Performance | Fast animations, smooth transitions | ✓ Designed |
| Brand consistency | Palette B colors, typography | ✓ Designed |

---

## File Structure

```
frontend/eliteleads-ui/src/app/
├── features/
│   ├── landing/
│   │   ├── landing.component.ts
│   │   ├── landing.component.html
│   │   └── landing.component.scss
│   ├── pricing/
│   │   ├── pricing.component.ts
│   │   ├── pricing.component.html
│   │   └── pricing.component.scss
│   └── contact/
│       ├── contact.component.ts
│       ├── contact.component.html
│       └── contact.component.scss
├── shared/
│   ├── services/
│   │   └── contact.service.ts (handle form submission)
│   └── directives/
│       └── theme-toggle.directive.ts (optional)
├── core/
│   └── styles/
│       ├── variables.css (CSS custom properties, themes)
│       └── animations.css (global @keyframes)
└── app.routes.ts (add routes for landing, pricing, contact)
```

---

## Next Steps

1. ✅ Design approved
2. ⏳ Implement Angular components (landing, pricing, contact)
3. ⏳ Wire up services (contact form submission)
4. ⏳ Test responsive design and animations
5. ⏳ Deploy to staging for review

---

## Notes

- All pages use the same theme toggle logic (reusable component or service)
- Contact form submission should POST to backend endpoint (to be created)
- Landing page "Learn More" button can scroll to features or link to pricing
- Contact page "Browse FAQs" link should point to help/docs page (future)
- Social links should point to actual social media profiles (to be configured)
