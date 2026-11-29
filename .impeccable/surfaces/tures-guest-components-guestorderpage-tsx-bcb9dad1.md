---
version: 1
slug: "tures-guest-components-guestorderpage-tsx-bcb9dad1"
primary_target: "web/src/features/guest/components/GuestOrderPage.tsx"
related_targets: []
---

# Guest waiting page (`/o/{token}`, demo guest)

Mode: Operate. The guest is waiting for one order in a loud venue and must read the state at a glance.

- **Audience:** a guest holding a phone at the counter, no account.
- **Job:** know where their order stands and be told when it's ready.
- **Constraints:** truthful motion only (queue count and status), no ETA, reduced-motion parity, Arabic RTL first, any restaurant colour at AA, CSP forbids inline `style=`.
- **User decisions (2026-11-29):**
  - The scene follows the real queue.
  - The owner picks the kitchen (grill, coffee, bakery, juice) in Branding.
  - Waiting games stay, but secondary.
  - Ticket rail structure chosen.

## Direction contract

THESIS: The waiting page is the restaurant's own ticket rail. The guest's paper ticket hangs clipped behind the orders ahead and slides toward the bell each time one is done. This refuses the category default of a status card with a spinner and a number.

OWN-WORLD: Line & Bell, carried into steel and paper. A brushed-steel rail line, white paper tickets with a torn top edge and tabular numerals, and the restaurant colour as the field behind the pass window. The bell is the one accent object. One radius scale: tickets have square corners, buttons are pills.

STORY: The guest sees their ticket, how many are clipped ahead, and the kitchen working on the front one. Every queue change slides the rail by one slot. Ready drops the ticket into the pass, rings the bell and turns the screen into the restaurant colour. The guest believes Qubell is watching for them and taps Follow my order.

FIRST VIEWPORT: Logo strip on top. The kitchen scene behind a pass window takes about 30% of the height. The rail spans the full width below it, with the guest's ticket at 1.4x size showing #number, ahead tickets clipped before it, and the bell at the reading-direction end. The count line follows, then the Follow my order pill.

FORM: Ticket rail, position 1 on the ordered list, seed key 4a495363.

FINISH: unreviewed and undocumented is unfinished; this build ends with the finish review, the verdict, DESIGN.md, and every shipping raster carrying its provenance
