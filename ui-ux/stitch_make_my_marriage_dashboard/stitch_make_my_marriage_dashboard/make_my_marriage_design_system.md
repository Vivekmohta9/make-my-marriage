---
name: "Make My Marriage — Modern Lavender"
description: "Premium minimal SaaS design system for Make My Marriage, featuring Modern Lavender accents, layered light/dark surfaces, and Inter typography."
---

## Overview

**Make My Marriage** is a calm, organized, and refined wedding planning SaaS platform. The visual language balances celebratory warmth with operational clarity—helping couples and wedding owners assess their wedding readiness in seconds without visual clutter.

The design style combines **Minimalism** with **Modern SaaS** structure: generous whitespace, crisp hairline borders, restrained Modern Lavender accents, and clear typographic hierarchy. In light mode, surfaces sit on soft lavender-tinted whites; in dark mode, layered charcoal-purple surfaces prevent glare while keeping status indicators and charts legible.

## Colors

The palette is derived from a Modern Lavender seed (`#7C5CFA`), pairing high-contrast violet primaries with soft lavender containers and neutral charcoal-purple surfaces. Semantic status colors (emerald for confirmed/paid, amber for approaching due dates, and crimson for overdue or over-budget alerts) are reserved strictly for state communication.

- **Primary:** Deep Modern Lavender (`#5F3BDC` in light, `#CABEFF` in dark) for primary actions, active navigation states, and key data focal points.
- **Hero Surface:** Soft lavender (`#F4EEFF`) in light mode and muted purple (`#251F3D`) in dark mode for the compact wedding countdown card.
- **Semantic Status:** Accessible success, warning (amber), and error (red) tokens with matching `on-` foregrounds and soft container fills.

```yaml
colors:
  light:
    primary: "#5F3BDC"
    on-primary: "#FFFFFF"
    primary-container: "#E6DEFF"
    on-primary-container: "#1D0061"
    secondary: "#615499"
    on-secondary: "#FFFFFF"
    secondary-container: "#F4EEFF"
    on-secondary-container: "#322568"
    tertiary: "#8D4A00"
    on-tertiary: "#FFFFFF"
    tertiary-container: "#FFEDE3"
    on-tertiary-container: "#4D2600"
    hero-surface: "#F4EEFF"
    on-hero-surface: "#1D0061"
    success: "#15803D"
    on-success: "#FFFFFF"
    success-container: "#DCFCE7"
    on-success-container: "#14532D"
    warning: "#B45309"
    on-warning: "#FFFFFF"
    warning-container: "#FEF3C7"
    on-warning-container: "#78350F"
    error: "#BA1A1A"
    on-error: "#FFFFFF"
    error-container: "#FFDAD6"
    on-error-container: "#93000A"
    background: "#FAF8FD"
    on-background: "#1C1A24"
    surface: "#FFFFFF"
    surface-dim: "#ECE6F3"
    surface-bright: "#FFFFFF"
    surface-container-lowest: "#FFFFFF"
    surface-container-low: "#F7F1FF"
    surface-container: "#F1EBF9"
    surface-container-high: "#ECE6F3"
    surface-container-highest: "#E6E0EE"
    on-surface: "#1C1A24"
    surface-variant: "#E6DFF4"
    on-surface-variant: "#484555"
    outline: "#797586"
    outline-variant: "#DED8E9"
    inverse-surface: "#312F39"
    inverse-on-surface: "#F4EEFC"
    inverse-primary: "#CABEFF"
  dark:
    primary: "#CABEFF"
    on-primary: "#320099"
    primary-container: "#491AC6"
    on-primary-container: "#E6DEFF"
    secondary: "#CABEFF"
    on-secondary: "#322568"
    secondary-container: "#322568"
    on-secondary-container: "#E6DEFF"
    tertiary: "#FFB77E"
    on-tertiary: "#4D2600"
    tertiary-container: "#6E3900"
    on-tertiary-container: "#FFDCC3"
    hero-surface: "#251F3D"
    on-hero-surface: "#F4EEFF"
    success: "#4ADE80"
    on-success: "#052E16"
    success-container: "#14532D"
    on-success-container: "#DCFCE7"
    warning: "#FBBF24"
    on-warning: "#451A03"
    warning-container: "#78350F"
    on-warning-container: "#FEF3C7"
    error: "#FFB4AB"
    on-error: "#690005"
    error-container: "#93000A"
    on-error-container: "#FFDAD6"
    background: "#13111A"
    on-background: "#E6E0EE"
    surface: "#1B1824"
    surface-dim: "#13111A"
    surface-bright: "#3A3842"
    surface-container-lowest: "#13111A"
    surface-container-low: "#1B1824"
    surface-container: "#221F2D"
    surface-container-high: "#2B2738"
    surface-container-highest: "#363245"
    on-surface: "#E6E0EE"
    surface-variant: "#363245"
    on-surface-variant: "#CAC4D7"
    outline: "#938EA1"
    outline-variant: "#363245"
    inverse-surface: "#E6E0EE"
    inverse-on-surface: "#1C1A24"
    inverse-primary: "#5F3BDC"
```

## Typography

**Inter** is used across all private application UI roles—headlines, body copy, navigation, and tabular metrics—ensuring crisp legibility at dense dashboard scales and effortless alignment with Angular Material. **JetBrains Mono** is reserved for shareable invitation links or reference codes. **Playfair Display** (`font-editorial`) is reserved exclusively for the public editorial wedding invitation website (`editorial-display`: `52px/60px`, `editorial-display-mobile`: `34px/40px`).

All numeric metrics, currency values (`₹`), percentages, and dates must apply `tabular-nums` for vertical alignment.

```yaml
typography:
  editorial-display:
    fontFamily: "Playfair Display"
    fontSize: 52px
    fontWeight: 500
    lineHeight: 60px
    letterSpacing: -0.5px
  editorial-display-mobile:
    fontFamily: "Playfair Display"
    fontSize: 34px
    fontWeight: 500
    lineHeight: 40px
    letterSpacing: -0.25px
  display-lg:
    fontFamily: "Inter"
    fontSize: 36px
    fontWeight: 700
    lineHeight: 42px
    letterSpacing: -0.75px
  display-lg-mobile:
    fontFamily: "Inter"
    fontSize: 28px
    fontWeight: 700
    lineHeight: 34px
    letterSpacing: -0.5px
  headline-lg:
    fontFamily: "Inter"
    fontSize: 28px
    fontWeight: 600
    lineHeight: 36px
    letterSpacing: -0.5px
  headline-lg-mobile:
    fontFamily: "Inter"
    fontSize: 22px
    fontWeight: 600
    lineHeight: 28px
    letterSpacing: -0.25px
  headline-md:
    fontFamily: "Inter"
    fontSize: 22px
    fontWeight: 600
    lineHeight: 28px
    letterSpacing: -0.25px
  headline-sm:
    fontFamily: "Inter"
    fontSize: 18px
    fontWeight: 600
    lineHeight: 24px
    letterSpacing: -0.15px
  title-lg:
    fontFamily: "Inter"
    fontSize: 16px
    fontWeight: 600
    lineHeight: 24px
    letterSpacing: 0px
  title-md:
    fontFamily: "Inter"
    fontSize: 14px
    fontWeight: 600
    lineHeight: 20px
    letterSpacing: 0px
  body-lg:
    fontFamily: "Inter"
    fontSize: 16px
    fontWeight: 400
    lineHeight: 24px
    letterSpacing: 0px
  body-md:
    fontFamily: "Inter"
    fontSize: 14px
    fontWeight: 400
    lineHeight: 20px
    letterSpacing: 0px
  body-sm:
    fontFamily: "Inter"
    fontSize: 12px
    fontWeight: 400
    lineHeight: 16px
    letterSpacing: 0px
  label-lg:
    fontFamily: "Inter"
    fontSize: 14px
    fontWeight: 500
    lineHeight: 20px
    letterSpacing: 0px
  label-md:
    fontFamily: "Inter"
    fontSize: 12px
    fontWeight: 500
    lineHeight: 16px
    letterSpacing: 0.1px
  label-sm:
    fontFamily: "Inter"
    fontSize: 12px
    fontWeight: 500
    lineHeight: 14px
    letterSpacing: 0.2px
  mono-sm:
    fontFamily: "JetBrains Mono"
    fontSize: 12px
    fontWeight: 400
    lineHeight: 16px
    letterSpacing: 0px
```

## Layout & Spacing

The private planning application uses a **sticky `h-16` top header + `w-60` left sidebar** (`Planning`: Dashboard, Events, Tasks, Guests, Expenses; `Management`: Vendors, Organizers, Invitations; Footer: Settings) paired with a **12-column responsive grid** inside the main content area (`max-w-[1200px]` on 1440px desktop). The public digital wedding invitation uses a separate, distraction-free editorial layout with no application header, sidebar, or administrative navigation.

- **Desktop (1440px):** `h-16` header, `w-60` left sidebar (`lg:flex`), 24px page padding, 24px grid gutters, 4-column KPI row, and 12-column asymmetric/balanced widget rows (6+6 or 7+5 splits).
- **Tablet (768px):** `h-16` header with compact navigation, 20px page padding, 16px grid gutters, 2-column KPI grid, and stacked or 2-column content widgets.
- **Mobile (390px / 360px):** `h-14` compact mobile header with menu drawer trigger, 16px page padding, 12px grid gutters, 2-column compact KPI grid where space permits, vertically stacked widgets, and minimum 44px touch targets.

```yaml
spacing:
  gutter-xs: 4px
  gutter-sm: 8px
  gutter-md: 12px
  gutter-lg: 16px
  gutter-xl: 20px
  gutter-2xl: 24px
  section: 32px
  page-margin: 24px
```

## Elevation & Depth

Make My Marriage uses **Low-contrast outlines** combined with subtle **Tonal layers** rather than heavy drop shadows. Cards sit on `surface` (`#FFFFFF` light / `#1B1824` dark) over `background` (`#FAF8FD` light / `#13111A` dark) with a crisp 1px `outline-variant` border. Interactive dropdowns and popovers use subtle ambient elevation.

## Shapes

A soft, approachable geometric language with consistent corner radii across cards, inputs, buttons, and status badges.

```yaml
rounded:
  xs: 4px
  sm: 6px
  DEFAULT: 8px
  md: 12px
  lg: 16px
  xl: 20px
  full: 9999px
```

## Motion & Micro-interaction

Transitions are crisp, responsive, and understated—never looping or decorative. Hover and focus states respond immediately, while dropdowns and theme transitions decelerate smoothly.

```yaml
motion:
  state-change:
    duration: 120ms
    delay: 0ms
    timingFunction: ease-out
  surface-enter:
    duration: 200ms
    delay: 0ms
    timingFunction: cubic-bezier(0.2, 0, 0, 1)
  surface-exit:
    duration: 150ms
    delay: 0ms
    timingFunction: cubic-bezier(0.3, 0, 1, 1)
```

## Voice & Content Strategy

- **Tone of voice:** Warm, calm, and practical. Encouraging without being overly sentimental, clear without being robotic (e.g., *"Your forever begins soon."* rather than *"Wedding countdown active."*).
- **Capitalisation:** Sentence case for headings, card titles, button labels, and table/list descriptions; concise title case only for proper nouns and wedding ceremony names (*Mehendi*, *Sangeet*, *Haldi*, *Wedding*, *Reception*).
- **Button and action labels:** Action-oriented verb phrases (*View Expenses*, *View All Events*, *View All Tasks*, *Manage Guests*, *Edit Invitation*, *Copy Link*, *Retry*).
- **Numbers and currency:** Indian numbering system (`₹20,00,000`, `₹12,40,000`, `₹4,40,000`) with `tabular-nums` and exact percentages without fictional trends.
- **Empty & error states:** Clear, helpful guidance with a direct primary action (*Add Your First Event*, *Create Your First Task*, *Retry*). Never invent metrics when no data exists.

## Components

Component implementations live as individual HTML sticker sheet files in
`components/`. Each file contains the canonical, styled HTML components with
`<!-- COMPONENT: name -->` comment markers. Read each file before use.

- **Alert** → `@components/alert.html` — `alert-info`
- **Badge** → `@components/badge.html` — `badge-numeric`, `badge-dot`
- **Button** → `@components/button.html` — `button-primary`, `button-icon`, `button-with-icon`
- **Card** → `@components/card.html` — `card-elevated`, `card-action`, `card-interactive`, `card-interactive-2`
- **Dropdown Menu** → `@components/dropdown-menu.html` — `dropdown-menu-standard`, `dropdown-menu-with-icon`, `dropdown-menu-with-submenu`
- **Skeleton** → `@components/skeleton.html` — `skeleton-text`, `skeleton-card`
