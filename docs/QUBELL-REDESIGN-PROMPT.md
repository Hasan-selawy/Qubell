# Qubell — complete redesign prompt

Copy from **PROMPT START** through **PROMPT END** into Claude/Fable. Alternatively, attach this file and say: “Use the attached Qubell brief as the source of truth. Follow its design task and deliverables.” This is a design brief, not authorization to deploy or change production.

Prepared 2026-11-12 from the current Qubell source. Existing behavior and proposed design improvements are distinguished below. The prompt has been checked against the repository; it has not been executed or evaluated in the target design model.

---

## PROMPT START

Act as a senior brand designer, product designer, and frontend design lead. Redesign **Qubell**, an existing bilingual restaurant pickup notification product. Create a distinctive, coherent design for its public landing page, guest phone experience, cashier workspace, and restaurant owner workspace.

### 1. The reason for this redesign

Our current system looks too similar to **https://dorakjo.com/**, especially the landing page. We want Qubell to have its own recognizable identity and creative direction. This is the main objective, not a request for a minor visual refresh.

Use Dorak only as a **contrast reference**: understand the resemblance we want to move away from. Do not borrow its branding, wording, illustrations, interface styling, hero composition, or sequence of sections. Its public page emphasizes the QR-to-phone journey, timed waiting, pager replacement, and a live demo. Those category concepts do not dictate Qubell's visual treatment or story.

If you can inspect the reference, explain the specific differences your proposal establishes. If you cannot inspect it visually, say so; do not invent an audit. Do not put competitor comparisons or competitor branding into the finished Qubell website.

We need meaningful change in composition, typography, visual motifs, color relationships, imagery, motion, and copy. A different accent color on the same layout will not meet the brief. Avoid a generic template of a centered headline, floating phone, repeated feature cards, gradient blobs, and invented testimonials.

Keep the **Qubell** name. You may evolve its visual identity and propose a refreshed wordmark treatment. The existing layout, teal palette, phone illustration, receipt motif, and decorative shapes are context, not mandatory design constraints. Retain recognizable functional conventions when they help people use the product.

Be more expressive on marketing pages; make the guest screen reassuring and instantly readable, the cashier interface fast under pressure, and the owner workspace clear and useful. They must still feel like one product family.

### 2. What Qubell actually is

Qubell is a browser-based order pickup pager for restaurants, cafes, takeaway counters, bakeries, dessert shops, juice shops, and food courts.

The customer orders through the restaurant's normal process. Staff record the receipt/order number in Qubell. The customer opens a guest page using a QR code, sees their order status and how many orders are ahead, and can enable alerts. Staff mark the order ready. The customer collects it, and staff mark it collected.

It replaces some of the shouting and physical pager handling around pickup. It supports Arabic and English, restaurant branding, multiple branches, cashier workflows, owner reports, and an open interactive demo.

**It is not an online food ordering app.** Do not invent menus, food selection, baskets, checkout, payment processing, delivery maps, table reservations, kitchen recipes, inventory, loyalty points, or customer accounts. Guests do not enter their name, phone number, or email. There is no implemented preparation ETA or cooking countdown.

The current commercial flow is **Try it now** or **Talk to us**. There is no self-service restaurant signup, subscription checkout, public pricing configuration, or billing dashboard in this application. Do not invent pricing, customer logos, testimonials, usage figures, hardware offers, or ready-made POS integrations.

### 3. People, roles, and public routes

| Surface | Person and purpose | Public URL pattern |
|---|---|---|
| Landing | Restaurant prospect learning about Qubell | `qubell.store/` |
| Restaurant finder | Staff/owner choosing their restaurant and sign-in role | `qubell.store/login` |
| Open demo | Prospect trying cashier actions with a live guest preview | `qubell.store/demo?start=1`, then `/demo` |
| Demo guest | Guest screen for an isolated demo order | `qubell.store/demo/o/{token}` |
| Cashier login | Branch staff signing in | `{restaurant}.qubell.store/counter/login` |
| Cashier board/history | Branch staff operating orders | `/counter`, `/counter/history` on that restaurant host |
| Guest order | Customer following one order, without login | `/o/{token}` on that restaurant host |
| Branch QR lookup | Customer entering a receipt number after scanning a permanent branch QR | `/b/{branchId}` on that restaurant host |
| Owner login | Restaurant owner signing in | `/owner/login` on that restaurant host |
| Owner workspace | Orders, reports, branding, branches | `/owner`, `/owner/reports`, `/owner/branding`, `/owner/branches` |
| Platform admin | Qubell operator managing restaurant accounts | `admin.qubell.store`, with `/login`, `/restaurants`, `/owners`, `/branches` |

“Client page” means the **guest/customer phone experience**. “Restaurant page” includes **both the cashier and owner workspaces**. These have different permissions and should not be blended into one imaginary role.

Restaurants are isolated tenants. A branch cashier operates their branch. An owner sees their restaurant's branches. Never expose another restaurant's data. Internal Next.js `/t/[tenant]` and `/admin` directory paths are implementation details, not navigation destinations.

### 4. Landing page: redesign the story and composition

The goal is to make a restaurant owner quickly understand the product and want to try the real demo.

The current landing has a logo/navigation, language control, sign-in links, a receipt-and-phone hero, a four-step explanation, benefits, venue examples, a branding preview, a sample owner/report area, a language preview, cancellation/undo explanation, setup copy, FAQ, and contact footer. Its English headline is currently “From receipt to ready.”

**This list is an inventory, not a required wireframe.** You may replace the headline, reorder or combine sections, remove repetition, and invent a new visual storytelling approach. Do not reconstruct the current page section by section with different colors.

Preserve these visitor outcomes:

- Understand what happens between receiving an order and handing it over.
- Understand the relationship between staff actions and the customer's phone.
- See the real queue-count concept, readiness state, and Arabic/English support.
- Understand that the guest uses a browser without creating an account.
- See restaurant identity and multi-branch oversight as useful capabilities.
- Reach the open demo easily from both desktop and mobile.
- Find staff sign-in and a contact path without confusing them with the demo.

The main CTA is **“Try it now” / “جرّب الآن”**, linking to `/demo?start=1`. Include a Demo navigation link. Keep **Talk to us** as a secondary action using `mailto:info@qubell.store`. Do not invent a WhatsApp number or a sales booking URL.

The landing must stay cacheable. Loading or prefetching the landing must not create a demo session; session creation happens through the dedicated demo start flow.

Product illustrations should show truthful Qubell states. You may use an original interactive scene or sequence if it explains the product, but avoid making a generic floating smartphone the entire visual idea. Do not fabricate restaurant testimonials or real operating statistics. Clearly label example reports and sample restaurants.

Some current marketing copy describes POS connection more broadly than the code supports. Do not repeat “works with every POS” as a verified feature. Explain the existing manual/automatic numbering workflow accurately, and present integration discussions as a contact topic when needed.

### 5. Open demo: cashier and guest together

The demo is a critical conversion experience, not a static screenshot carousel.

- No login. It starts an isolated session lasting approximately 30 minutes with a maximum of 20 created orders.
- Show a working cashier area **and a separate small phone simulator on the same page**.
- On desktop, both should be visible together. On phones, arrange them naturally without squeezing a desktop layout into the viewport. Keep their relationship obvious.
- The simulator uses the actual guest UI. Creating an order selects that order in the preview. Marking it ready updates the preview. A selector can revisit other demo orders.
- Before an order exists, show a helpful empty phone state and a short instruction to create one.
- Include manual receipt entry, ready, undo ready, collected, collection undo, cancel, and history behavior.
- Include QR display and **“No second phone? Open the guest page”**, so the guest experience can open in a real tab.
- Include Back to Qubell, End demo, language/theme controls, limits, expiry, start failure, and restart states.
- Ending or expiring the session revokes its cashier access and guest links.

The demo polls about every three seconds and does not send real Web Push notifications. It may demonstrate user-activated in-page sound. Its data is isolated from real restaurants, orders, accounts, and reports. Preserve that distinction in any implementation.

### 6. Guest/customer phone experience

Design this as a calm, glanceable page someone can understand while standing in a busy cafe. It is not a customer dashboard full of navigation.

Core content:

- Restaurant name and identity area.
- A very prominent receipt/order number.
- The current order status and useful next instruction.
- Queue position while preparing, when available.
- Follow/alert controls and honest feedback about notification support.
- Arabic/English and light/dark controls.
- A restrained Qubell attribution where appropriate.

The restaurant can configure a primary color, optional secondary color, and default language. Qubell's shell and the restaurant's identity must coexist clearly. The current guest component displays restaurant initials; logo upload exists in owner settings, but the uploaded logo is not currently wired into this guest header. You may propose a logo slot with an initials fallback, but identify the wiring as an implementation gap.

#### Guest states

| State | Information and behavior to preserve |
|---|---|
| Loading/checking | Clear progress without falsely displaying an order or zero queue |
| Preparing, alerts off | Order number, preparing status, available queue count, Follow my order |
| Preparing, alerts enabled | Same order information, notification feedback, Stop alerts control |
| Queue progression | Examples: 3 orders ahead, 2, 1, then “You're next” |
| Ready | Strong visual change, prominent number, instruction to collect at the counter, enabled alert behavior |
| Collected | Completion message; optional review link only if configured |
| Unavailable/expired link | Understandable explanation and instruction to ask the counter |
| Offline/temporary failure | Retry and connection feedback; distinguish last-known information from a fresh update |
| Cancelled | See the capability limitation below; do not promise access to revoked order details |

**Queue rules:** count earlier orders still in `PREPARING` within the same branch, ordered by their creation sequence. Receipt numbers are labels, not queue positions. Earlier ready, collected, or cancelled orders do not count. Zero means “You're next,” not “Your order is ready.” An unavailable count should be omitted, not displayed as zero. Undoing an earlier order's ready state can increase the count again. Do not turn this into an estimated number of minutes or a falsely exact progress percentage.

**Alerts:** the customer explicitly taps Follow my order. This user gesture enables sound and initiates notification permission/subscription when supported. Do not request browser permission or autoplay sound on page load. Design setting-up, enabled, denied, unsupported, and failed states with a useful keep-the-page-open/sound fallback. Browser and device capabilities vary; do not promise background notifications or sound on every phone. A reload may retain a push subscription while audio needs another user tap.

The current Ready-state button **“On my way” stops alerts only**. It does not tell the cashier the customer is approaching and does not mark the order collected. If you improve its wording, preserve its actual function. Guests never change order status.

Ready should take visual priority immediately, including when a game is open. Existing behavior includes a tab-title update, focus/scroll to readiness, sound when enabled, and best-effort vibration. Motion must respect reduced-motion preferences.

Normal guest links expire after approximately 24 hours and can be revoked sooner. Cancelling a real order revokes its guest access; the real API can return unavailable instead of a readable cancelled order. An explicit cancelled screen exists in the component and can occur in the demo. Design gracefully for both, without weakening revocation.

#### Optional waiting games

The existing Preparing screen has a collapsible waiting-games area:

- **Memory Match:** match card pairs; moves/progress; completion and replay.
- **Catch It:** a short timed tapping game with score, time remaining, completion, and replay.

Keep these optional and secondary. Pause inactive games and remove them from the active experience when the order leaves Preparing. Do not introduce accounts, rewards, advertising, leaderboards, or a game-first interface.

#### Permanent branch QR lookup

The stable `/b/{branchId}` page shows restaurant/branch identity, a numeric receipt field, and View my order. It looks up an active Preparing or Ready order in the branch's current numbering run and opens its guest link.

Design invalid/empty input, lookup pending, not found, unavailable branch, rate limit, connection failure, and success. This is different from a per-order QR, which opens that order directly. Never add a customer account step or a public list of everybody's orders.

### 7. Cashier workspace

The cashier uses this repeatedly during a rush. Prioritize readable numbers, decisive actions, predictable placement, touch use, and fast recovery from mistakes. Decorative motion must not delay an operation.

#### Sign-in and shell

Branch staff sign in with their identifier and password. The shell identifies the restaurant/branch, provides language/theme controls and sign out, and communicates connection/reconnecting state. The root restaurant finder accepts a restaurant slug and Owner/Counter role, then routes to the appropriate tenant sign-in.

#### Active board and order creation

- A prominent New order action. The current desktop shortcut is `N` outside an input or dialog.
- Preparing and Ready groups with counts. Cards show the receipt number, status, creation time, and valid actions.
- **Automatic numbering:** New order assigns the next number and opens the QR slip.
- **Manual numbering:** enter a valid positive numeric receipt number, then generate the order/QR. Preserve existing validation and unavailable-number errors.
- Numbering mode is a restaurant configuration chosen by the platform operator; do not add a cashier mode switch without an explicitly approved feature change.
- Include pending states and duplicate-submission prevention. A retry after a lost response must not create a second order.
- If order creation succeeds but QR retrieval fails, show that the order exists and offer QR retry; do not tell the user to create it again.

#### Order lifecycle and actions

| Current state | Cashier action | Result |
|---|---|---|
| Preparing | Mark ready | Ready; alert delivery starts where configured |
| Preparing | Show QR | Per-order QR slip |
| Preparing or Ready | Cancel, with confirmation | Cancelled; retained in history; guest access revoked |
| Ready | Collected | Collected; moves to history |
| Ready | Undo ready | Preparing |
| Recently collected | Undo collection | Ready, only within the 180-second window |

Cancel has no undo. Collection undo is unavailable at or beyond 180 seconds. Its countdown is an **undo window**, never a preparation estimate.

QR slips show the receipt number, a scannable QR, scan instructions, Open guest page, Print, and Close. Preserve QR quiet space, contrast, and print readability.

History is paginated and contains collected/cancelled orders with relevant completion times and available collection undo. Automatic numbering reset is confirmed, starts the next numbering run at 1, and keeps history. Active orders and still-undoable collections can block reset; show a useful explanation.

Handle empty board/history, initial loading, disconnected/reconnecting, request failure, an order changed by another cashier, stale revision, unavailable number, and a now-invalid action. The real cashier uses SignalR with polling fallback. Do not require routine manual refresh.

### 8. Restaurant owner workspace

Owner navigation currently contains **Orders, Reports, Branding, Branches**, plus language/theme and sign out. Redesign its information hierarchy while preserving role boundaries.

#### Orders

Read-only oversight of the restaurant's orders across branches. Filter by one/all branches and one/all four statuses. Show receipt number, branch, status, and creation time with pagination. The current view refreshes periodically, approximately every 15 seconds. The owner does not operate Ready/Collected/Cancel from this screen.

#### Reports

Provide Today, Last 7 days, and Last 30 days; one/all branches; the date range and restaurant timezone; and CSV export.

Available per-branch metrics:

- Orders created, collected, cancelled, and active.
- Average and median preparation duration.
- Average and median pickup wait after readiness.

Clearly distinguish preparation performance from time a guest takes to collect. Missing duration data is unavailable, not zero. You may visualize these real aggregates, but do not invent revenue, profit, popular dishes, customer demographics, hourly series, or percentage trends that the API does not provide.

Include loading, empty period, no matching branch, export pending/failure, and normal error states.

#### Branding

Configure primary color, optional secondary color, and default Arabic/English language. Upload a PNG/JPEG logo up to 2 MB. Show validation, saving, success, and failure feedback.

A clear preview is a welcome design improvement. Distinguish what settings already support from the guest-logo display gap described above. Keep status colors understandable and text readable under different restaurant colors and both themes.

#### Branches

List branches and their availability/archive status. Owners can manage a branch review URL, reset its password, and preview/print/download its permanent QR when available. Review links are offered to guests only after collection. Include password dialog outcomes and QR errors.

Owners do not currently create/archive restaurants or branches; platform administrators provision them. Do not add nonfunctional “Add branch” or subscription-upgrade flows. Give an appropriate empty-state explanation.

### 9. Platform admin: context and secondary scope

Keep the system understandable, but prioritize the requested landing, guest, cashier, and owner work. Provide an admin component/screen mapping; do not spend the main design effort on admin at their expense.

Admin uses email/password login; the former authenticator-code step has been removed. Platform operators manage restaurants, owner accounts, and branches, including creation, supported editing, account/branch password resets, owner disabling, restaurant/branch archive and restore, numbering configuration, and branch QR access.

The existing standalone admin branch view has a limitation: it can rely on branches known on that device/manual branch ID instead of a complete server-side directory. Do not portray a complete searchable branch directory as already shipped. Label improvements needing new API support separately.

For all authenticated surfaces, account for incorrect credentials, throttling/lockout, session expiry, unavailable tenant, and forbidden role. No guest sign-in, invented social login, or invented self-service password recovery.

### 10. Shared visual system, language, and responsive behavior

Create one deliberate design system: typography, spacing, page grids, surfaces, borders, elevation, icons, buttons, fields, dialogs, tabs/navigation, status indicators, tables/cards, feedback, and motion. Explain how Qubell branding and tenant branding coexist.

Choose typography that handles Arabic and Latin with equally good legibility and character. Provide concrete type/spacing/color tokens and practical font choices, not just mood adjectives. Existing teal/navy is optional; status meaning and contrast are not.

Use polished, natural English and Arabic. Example labels are Try it now / جرّب الآن, Preparing / قيد التحضير, Ready / جاهز للاستلام, and You're next / طلبك التالي. These are starting points; refine copy appropriately. Handle Arabic plural forms correctly. Avoid awkward literal translations, broken Arabic, and placeholder question marks.

Arabic is true RTL, not left-to-right layouts with right-aligned text. Mirror navigation and directional behavior where appropriate. Keep order numbers, URLs, emails, and other directional strings isolated and readable. Test long restaurant names, long numbers, and larger text.

Design guest, cashier, owner, and demo in English/Arabic and light/dark. The current landing is mainly light-oriented; propose its intended theme behavior explicitly rather than assuming its existing styles already support every variant.

Responsive expectations:

- Real mobile layouts at 320, 360, 390, and 430 px widths; tablet around 768 px; desktop around 1440 px.
- Show representative designs at **390 × 844** and **1440 × 1000**, with key smaller-width cases checked.
- No horizontal overflow, cropped primary actions, unreadable reduced desktop tables, or tiny desktop screens inside mobile frames.
- Cashier group navigation, owner reports/tables, dialogs, and demo simulator need intentional mobile arrangements.
- For long mobile pages, show normal-scale viewport captures or clearly labeled scroll continuations. Never shrink an entire long page into one tiny phone screenshot.

Accessibility: adequate contrast including 4.5:1 for normal text, roughly 44 px minimum touch targets, clear keyboard focus, semantic headings, labeled inputs, understandable errors, dialog focus management/Escape, status announcements, reduced motion, and readable zoom. Status must not depend on color alone. Do not hide essential actions behind hover.

### 11. Creative exploration and final deliverables

Start with **three genuinely different creative directions**. Give each a concise name, visual thesis, typography/color approach, hero composition, distinctive motif, and explanation of how it would extend to the guest and cashier screens. These must differ in structure and character, not just palette. Do not imitate Dorak in any direction.

You may explore ideas such as hospitality expressed through editorial typography, a custom visual language for the handoff between staff and guest, or an unusually clear live product narrative. Those are optional prompts, not imposed art direction. Bring your own stronger ideas.

Recommend one direction, explain the tradeoffs briefly, and develop it fully unless I explicitly ask to choose first. Proceed with sensible assumptions; identify only questions that would truly block the design.

Deliver:

1. A short product understanding and chosen creative direction, including concrete differentiation from the reference.
2. A sitemap and role boundaries covering the routes above.
3. A reusable design system with practical tokens and components.
4. A complete landing page with original structure, realistic product visuals, English/Arabic copy, and mobile/desktop designs.
5. Guest designs for preparing and queue progression, alerts, ready, collected/review, unavailable and connection errors, branch lookup, and waiting games.
6. Cashier designs for board, both numbering modes, QR/print, confirmation dialogs, history/undo, reset restrictions, and connection/error states.
7. Owner designs for orders, reports, branding, branches, and their empty/loading/error states; sign-in/finder screens consistent with the identity.
8. The public demo showing both cashier and the real redesigned guest preview, including mobile behavior and expiry/limit states.
9. An interactive prototype if the tool supports it. Otherwise supply an explicit interaction specification and be honest about what is static. Clearly label mock data and simulated behavior.
10. An implementation handoff: page/component mapping, responsive/RTL/theme rules, state matrix, exact action behavior, and a separate list of proposals that require capabilities beyond the current app.

Use a fictional sample restaurant such as **Layali Cafe / مقهى ليالي**, branches such as Abdoun and Sweifieh, and ordinary receipt numbers. Keep sample information consistent across screens. Use placeholder guest tokens and nonfunctional sample QR data in public design artifacts; never include credentials or live bearer links.

Demonstrate this coherent journey: landing → Try it now → demo cashier and empty phone → create four orders → select the fourth guest order with 3 ahead → mark predecessors ready so it shows 2, 1, then You're next → mark the selected order ready → guest sees collection instruction → cashier marks collected → guest sees completion. Include a separately labeled example with a configured review link. Queue position and order status must remain distinct throughout.

### 12. Implementation context, if you have repository access

The existing application uses Next.js 16 App Router, React 19, TypeScript, Tailwind CSS 4, next-intl, TanStack Query, React Hook Form/Zod, Lucide icons, and the Microsoft SignalR client. The backend is .NET 10 with PostgreSQL 18, separate workers, and existing API contracts. Consult pinned repository versions rather than installing newer packages.

Relevant source locations:

| Area | Files/directories |
|---|---|
| Landing | `web/src/app/(marketing)/page.tsx`, its `_components/` directory |
| Guest | `web/src/features/guest/components/GuestOrderPage.tsx`, `BranchLookupPage.tsx`, waiting-game components, and guest hooks |
| Cashier | `web/src/features/counter/components/` and its hooks/API adapter |
| Owner | `web/src/features/owner/components/` |
| Demo | `web/src/features/demo/components/DemoBoard.tsx` |
| Sign-in | `web/src/features/auth/components/` |
| Admin | `web/src/features/admin/components/` |
| Shared UI | `web/src/shared/ui/` |
| Styling | `web/src/styles/tokens.css`, `globals.css`, `guest.css`, `landing.css` |
| Languages | `web/src/i18n/messages/ar.json`, `en.json` |
| Host routing | `web/src/proxy.ts`, `web/src/shared/lib/hosts.ts` |
| API types | `web/src/shared/api/schema.d.ts` — generated; do not hand-edit |
| Browser journeys | `web/e2e/` |

Read repository instructions before editing. Keep the established feature architecture and business logic. Preserve authentication, CSRF protection, tenant boundaries, real guest Web Push, isolated demo behavior, order revisions/idempotency, static branch QR, and public-origin handling. Local HTTPS is `https://qubell.localhost:3443`; generated guest links must retain the configured origin and port.

Do not migrate the framework, replace the backend, create invented endpoints, install unapproved packages, or deploy as part of a visual redesign. Reuse the guest component in the demo rather than maintaining a separate imitation. Verify any implementation with relevant lint, typecheck, build, existing behavior tests, and mobile/RTL/theme journeys. Do not report tests or screenshots you did not actually run or capture.

### 13. Definition of a successful redesign

The result should be recognizable as Qubell even with the wordmark covered. Explain which specific choices make that possible; do not merely call it “unique.” Check the reference resemblance across structure, headline/story, imagery, typography, palette, components, and motion.

A guest should immediately understand their order number, current status, and next action. A cashier should complete routine actions without hunting. An owner should understand branch activity and available reports without fictional analytics. Mobile screenshots should look like usable phone interfaces. Arabic should feel designed, not retrofitted.

Before delivering, check that every required surface and critical state is accounted for, the real product behavior is intact, and any speculative improvements are labeled. Do not stop after a hero section, a moodboard, a renamed template, or a single happy-path phone screen. Deliver the complete, coherent redesign described here.

## PROMPT END

---

## Evidence and usage notes

- Product behavior was mapped from the Qubell routes, components, services, API models, translations, and project documentation listed above. Existing UI structure is descriptive; the prompt deliberately gives the designer freedom to replace it.
- [Dorak's public landing page](https://dorakjo.com/) was read on 2026-11-12 for its published content and section sequence. That text inspection supports the contrast reference; it is not a pixel-level visual audit. The user's stated concern about visual resemblance is the reason for the redesign.
- This file does not introduce application features, change product code, or authorize deployment. No target-model execution or generated-design quality score is claimed.
- If supplying old screenshot atlases, label them as historical visual references. The current source and the behavior described here take precedence over outdated screens.
