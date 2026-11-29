# Product

<!-- impeccable:product-schema 1 -->

## Platform

web

## Users

- **Guests:** people who ordered at a restaurant counter and are waiting to pick it up. They hold a phone in a busy, loud venue and glance at it between other things. They open a link from a QR code. They have no account and give no name, phone number or email.
- **Cashiers:** branch staff who record order numbers and mark orders ready or collected while under pressure.
- **Owners:** restaurant owners who set branding, manage branches and read reports.
- **Prospects:** restaurant owners who evaluate Qubell on the landing page and the open demo.

## Product Purpose

Qubell is a browser-based order pickup pager for restaurants, cafes, takeaway counters, bakeries, dessert shops, juice shops and food courts. Staff record the receipt or order number. The guest follows the order on their phone (status, and how many orders are ahead) and can turn on alerts. Staff mark it ready, the guest collects it, and staff mark it collected. It replaces shouting names and handing out physical pagers.

Success for a guest: they know at a glance where their order stands, and they are reliably told the moment it is ready.

## Positioning

Qubell needs no app or account. It shows a live queue count drawn from the restaurant's real counter actions, carries the restaurant's own identity, and is Arabic-first with full English.

## Operating Context

- **Guest access:** guests reach their order through a per-order QR on the receipt (`/o/{token}`) or a permanent branch QR (`/b/{branchId}`).
- **Venue:** loud and busy, often with bright light, and guests are often holding food or bags.
- **Queue count:** counts earlier orders in the same branch that are still preparing. Zero means "You're next", not ready. If the count is unavailable it is omitted, never shown as zero. Undoing an earlier order's ready state can make the count go up again.

## Capabilities and Constraints

- **Not an ordering app:** no menus, baskets, payment, delivery, accounts or loyalty points.
- **No time estimates:** there is no preparation ETA or cooking countdown. Never show minutes or a false percentage of progress.
- **Alerts:** they start only after the guest taps "Follow my order". There is no autoplay sound or permission prompt on load. Background push and sound are not guaranteed on every phone. "On my way" only stops alerts.
- **Order states:** Preparing, Ready, Collected and Cancelled, plus loading, unavailable/expired, and offline/temporary failure.
- **Links:** guest links expire after about 24 hours, and cancelling an order revokes them.
- **Branding:** restaurants set a primary colour, an optional secondary colour, a default language and an uploaded logo. The logo is not yet wired into the guest page.
- **Waiting games:** Memory Match and Catch It are optional, sit behind a toggle, and are secondary.
- **Locales and themes:** Arabic (Jordanian register, RTL, default) and English. Light theme by default, with dark available.
- **Security headers:** the page CSP blocks inline `style=` attributes.

## Brand Commitments

- **Name:** the product name is Qubell.
- **Restaurant identity:** the restaurant's identity leads on guest screens, and Qubell attribution stays restrained.
- **Arabic voice:** Arabic copy is everyday Jordanian (Amman), not formal MSA.
- **Distinct identity:** Qubell must not resemble dorakjo.com. That page is a contrast reference only.

## Evidence on Hand

- **Real assets:** restaurant colours and logos uploaded by owners.
- **Do not fabricate:** there are no real testimonials, customer logos, usage figures or pricing. Never invent them.

## Product Principles

1. **Glanceable first:** the order number and the state read from arm's length in a loud room.
2. **Truthful motion:** anything that moves reflects real state (the queue count and readiness), never invented time or progress.
3. **The restaurant's moment:** the guest page feels like the restaurant's own, with Qubell in the background.
4. **Honest alerts:** never promise a notification the browser can't deliver.

## Accessibility & Inclusion

- WCAG AA contrast in light and dark, on any restaurant colour.
- `prefers-reduced-motion` gives a still but complete experience.
- Full RTL support.
- Large touch targets.
- Screen-reader announcements for state changes.
