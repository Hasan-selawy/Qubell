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

OWN-WORLD: Line & Bell, carried into steel and paper. A brushed-steel rail line and white paper tickets with a torn top edge and tabular numerals. In light mode, white anchors the order details and waiting screen. The restaurant palette tints the kitchen and fills the follow action. In dark mode, use the dark theme surface for the same areas.

STORY: The guest sees their ticket, how many are clipped ahead, and the kitchen working on the front one. Every queue change slides the rail by one slot. Ready drops the ticket into the pass, rings the bell and fills the kitchen and rail with the restaurant colour. The receipt and pickup instructions stay on the theme surface. The guest can tap Follow my order to enable alerts.

FIRST VIEWPORT: Logo strip on top. The kitchen scene behind a pass window takes about 30% of the height. The rail spans the full width below it, with the guest's ticket at 1.4x size showing #number, ahead tickets clipped before it, and the bell at the reading-direction end. The count line follows, then the Follow my order pill.

FORM: Ticket rail, position 1 on the ordered list, seed key 4a495363.

FINISH: unreviewed and undocumented is unfinished; this build ends with the finish review, the verdict, DESIGN.md, and every shipping raster carrying its provenance
