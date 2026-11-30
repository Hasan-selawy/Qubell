---
name: Qubell
description: The Call, the visual world of Qubell's public landing page. Scoped to the marketing surface only.
colors:
  shout: "#ffd84a"
  shout-idle: "#e6b512"
  shout-ink: "#111418"
  shout-muted: "#4a3f12"
  bell: "#14bba6"
  bell-hover: "#2fd0bb"
  bell-ink: "#111418"
  ink-hover: "#2a3038"
  bg: "#f3f5f4"
  bg-2: "#e6ebe9"
  fg: "#111418"
  muted: "#4a5451"
  line: "#c3cbc8"
  whisper: "#cfd6d3"
  focus: "#111418"
  bg-dark: "#111418"
  bg-2-dark: "#1a1f24"
  fg-dark: "#eef1f0"
  muted-dark: "#a7b1ad"
  line-dark: "#39424a"
  whisper-dark: "#262d33"
  focus-dark: "#ffd84a"
typography:
  shout:
    fontFamily: "Alexandria, Rubik, system-ui, sans-serif"
    fontSize: "clamp(1.6rem, 4.4vw, 4.4rem) to clamp(5rem, 17vw, 17rem)"
    fontWeight: 900
    lineHeight: 1
    fontVariation: "wght 900 calling, 700 idle, 100 quiet"
  display:
    fontFamily: "Alexandria, Rubik, system-ui, sans-serif"
    fontSize: "clamp(2.75rem, 7vw, 6rem)"
    fontWeight: 900
    lineHeight: 1.04
    letterSpacing: "-0.03em"
  headline:
    fontFamily: "Alexandria, Rubik, system-ui, sans-serif"
    fontSize: "clamp(2.75rem, 6.2vw, 5.75rem)"
    fontWeight: 800
    lineHeight: 1.04
    letterSpacing: "-0.03em"
  headline-hush:
    fontFamily: "Alexandria, Rubik, system-ui, sans-serif"
    fontSize: "clamp(2.5rem, 5.6vw, 5.25rem)"
    fontWeight: 800
    lineHeight: 1.12
    letterSpacing: "-0.03em"
  headline-section:
    fontFamily: "Alexandria, Rubik, system-ui, sans-serif"
    fontSize: "clamp(2.125rem, 4.4vw, 4rem)"
    fontWeight: 800
    lineHeight: 1.1
    letterSpacing: "-0.03em"
  title-station:
    fontFamily: "Alexandria, Rubik, system-ui, sans-serif"
    fontSize: "clamp(1.75rem, 3vw, 2.75rem)"
    fontWeight: 250
    lineHeight: 1.2
  title-point:
    fontFamily: "Alexandria, Rubik, system-ui, sans-serif"
    fontSize: "clamp(1.375rem, 2.2vw, 1.875rem)"
    fontWeight: 700
    lineHeight: 1.25
  title-question:
    fontFamily: "Alexandria, Rubik, system-ui, sans-serif"
    fontSize: "clamp(1.0625rem, 1.6vw, 1.25rem)"
    fontWeight: 600
    lineHeight: 1.4
  lead:
    fontFamily: "Rubik, system-ui, -apple-system, Segoe UI, sans-serif"
    fontSize: "clamp(1.0625rem, 1.4vw, 1.25rem)"
    fontWeight: 400
    lineHeight: 1.6
  body:
    fontFamily: "Rubik, system-ui, -apple-system, Segoe UI, sans-serif"
    fontSize: "1.0625rem"
    fontWeight: 400
    lineHeight: 1.6
  label:
    fontFamily: "Alexandria, Rubik, system-ui, sans-serif"
    fontSize: "1.0625rem"
    fontWeight: 700
    lineHeight: 1
  label-small:
    fontFamily: "Alexandria, Rubik, system-ui, sans-serif"
    fontSize: "0.9375rem"
    fontWeight: 600
    lineHeight: 1
  caption:
    fontFamily: "Rubik, system-ui, -apple-system, Segoe UI, sans-serif"
    fontSize: "0.875rem"
    fontWeight: 400
    lineHeight: 1.6
rounded:
  focus: "6px"
  frame: "20px"
  pill: "999px"
spacing:
  gutter: "clamp(16px, 4vw, 48px)"
  container: "1360px"
  chip-gap: "10px"
  cluster: "12px"
  stack: "24px"
  section: "clamp(72px, 12vh, 140px)"
  hush: "clamp(96px, 16vh, 176px) clamp(64px, 10vh, 112px)"
  close: "clamp(80px, 14vh, 160px)"
components:
  button-ink:
    backgroundColor: "{colors.shout-ink}"
    textColor: "{colors.shout}"
    typography: "{typography.label}"
    rounded: "{rounded.pill}"
    padding: "0 28px"
    height: "56px"
  button-ink-hover:
    backgroundColor: "{colors.ink-hover}"
    textColor: "{colors.shout}"
  button-ink-small:
    backgroundColor: "{colors.shout-ink}"
    textColor: "{colors.shout}"
    rounded: "{rounded.pill}"
    padding: "0 20px"
    height: "44px"
  button-ready:
    backgroundColor: "{colors.bell}"
    textColor: "{colors.bell-ink}"
    typography: "{typography.label}"
    rounded: "{rounded.pill}"
    padding: "0 32px"
    height: "64px"
  button-ready-hover:
    backgroundColor: "{colors.bell-hover}"
    textColor: "{colors.bell-ink}"
  button-line:
    textColor: "{colors.fg}"
    typography: "{typography.label}"
    rounded: "{rounded.pill}"
    padding: "0 28px"
    height: "56px"
  chip-truth:
    textColor: "{colors.fg}"
    typography: "{typography.label-small}"
    rounded: "{rounded.pill}"
    padding: "10px 20px"
  footage-frame:
    backgroundColor: "{colors.bg-2}"
    rounded: "{rounded.frame}"
  footage-toggle:
    textColor: "{colors.muted}"
    rounded: "{rounded.pill}"
    size: "44px"
  faq-row:
    textColor: "{colors.fg}"
    typography: "{typography.title-question}"
    padding: "16px 0"
    height: "72px"
  nav:
    textColor: "{colors.shout-ink}"
    height: "76px"
---

# Design System: Qubell

> **Scope.** This file records "The Call", the visual world of the public landing page only (`web/src/app/(marketing)/`, styled by `web/src/styles/landing.css` and `landing-fonts.css`). Every token lives on the `.call` root and is redefined under `[data-theme="dark"] .call`; nothing here leaks into the rest of the app.
>
> The product surfaces (guest, counter, owner, admin) run on a separate, older system called "Line & Bell": `web/src/styles/tokens.css`, `line-bell.css`, `guest.css`, `kitchen.css`, set in Changa and Rubik with the Qubell teal (#14bba6) as a fill under navy text (#0b1220). It is not documented here. The two systems share exactly two things: the teal bell colour and Rubik as the reading face.

## Overview

**Creative North Star: "The Call"**

The page is a cashier calling order numbers across a rush-hour counter. It opens at full volume: a full-bleed signal-yellow field with order numbers in Arabic and English shouted across it at weight 900, each one taking its turn to flare dark and then fall back. One tap on the teal Ready button drops every voice to a hairline whisper and drains the yellow to off-white in a single frame. The rest of the page lives in that quiet, and the close returns to yellow for one last loud moment around the demo button.

Volume is carried by type weight, not by colour or size alone. Alexandria is a single variable face from 100 to 900, and the system uses its whole range as a volume dial: 900 for shouting, 800 for statements, 700 for labels, 100 to 250 for whispers and inactive states. Proof is real Qubell footage filmed from the running app, shown in plain rounded frames with no device bezels and with its caption and play control on the line beneath. Density is low and theatrical: very large type, generous section padding, one idea per viewport.

The world rejects the category default of a headline beside a phone mockup, logo strips, and feature cards. There are no cards anywhere on the page; grouping is done with ink rules and pills.

**Key Characteristics:**
- Two volumes: loud planes in signal yellow, quiet planes in cool off-white.
- Weight is volume: Alexandria variable from 100 to 900, with weight changes as the main state signal.
- Teal appears only on the Ready action.
- Real app footage in 20px frames; every control and chip is a full pill.
- State swaps are instant colour changes; only weight is allowed to glide.
- Arabic-first, RTL-native, logical properties throughout.

## Colors

A two-volume palette: one hot signal yellow for the loud planes, a cool grey-green neutral family for the quiet ones, and a single teal kept for the bell.

### Primary
- **Signal Yellow** (shout): the loud plane. Fills the hero at rest and the closing section, and is the text colour on every ink button, so the call to action always carries the shout with it. Also the `::selection` fill and the dark-theme focus ring.
- **Idle Yellow** (shout-idle): the shouted numbers between their turns. A darker step of the same yellow, deliberately low-contrast against Signal Yellow because the field is decoration and is hidden from assistive tech.
- **Counter Ink** (shout-ink): the cool near-black that reads on yellow. Hero and close text, the flaring shout, ink button fill, and the focus ring inside loud planes.
- **Mustard Shade** (shout-muted): secondary text on yellow (hero lead, footage captions in the loud hero, close lead). Never used on the quiet planes.
- **Ink Lift** (ink-hover): the ink button's hover fill.

### Secondary
- **The Bell** (bell): Qubell teal. Fills the Ready button and nothing else on the page. Text on it is Counter Ink (bell-ink).
- **Bright Bell** (bell-hover): Ready button hover fill.

### Neutral
- **Counter Paper** (bg): the quiet page ground, and the hero ground after Ready.
- **Shelf Grey** (bg-2): the "your kitchen" band and the empty footage frame behind a loading video.
- **Quiet Ink** (fg): body text, headings, chip borders and the 3px rules on the quiet planes.
- **Low Voice** (muted): secondary prose, inactive station titles, FAQ answers, footage captions.
- **Hairline** (line): the 3px journey axis and 1px FAQ dividers.
- **Whisper** (whisper): the shouted numbers after Ready, at weight 100.
- **Dark theme** (bg-dark, bg-2-dark, fg-dark, muted-dark, line-dark, whisper-dark): the same roles on a near-black ground. The focus ring turns Signal Yellow (focus-dark). The loud planes do not change in dark theme: yellow stays yellow and Counter Ink stays its text.

### Named Rules
**The Two Volumes Rule.** Signal Yellow belongs only to loud planes: the hero at rest and the close. Everything between them is quiet ground. Never tint a quiet section yellow or use yellow as an accent inside one.

**The Bell Is Earned Rule.** Teal (#14bba6) marks the single action that makes the room quiet. It is never decoration, never text colour, never a border, and never a second button.

**The Hard Swap Rule.** Colour and background changes between states are instant: no colour transitions and no opacity cross-fades when a state flips. The only opacity change on the page is the scroll-linked recession of the shout field as the hero leaves the viewport.

## Typography

**Display Font:** Alexandria, variable 100 to 900, self-hosted in Arabic, Latin and Latin Extended subsets (with Rubik, system-ui fallback)
**Body Font:** Rubik, 400 to 700 (with system-ui, -apple-system, Segoe UI fallback)

**Character:** Alexandria is the voice: everything that speaks (headings, buttons, chips, questions, station titles, kitchen names) is set in it, and its weight axis is the volume knob. Rubik is the reading face for prose, kept steady so the voice can move.

### Hierarchy
- **Shout** (900 calling, 700 idle, 100 quiet; clamp(1.6rem, 4.4vw, 4.4rem) up to clamp(5rem, 17vw, 17rem); line-height 1): the decorative order-number field in the hero. Eight voices at fixed positions, each with its own size and turn in a 7.2s cycle.
- **Display** (900, clamp(2.75rem, 7vw, 6rem), 1.04): the closing headline only. The loudest set text on the page, max 16ch.
- **Headline** (800, clamp(2.75rem, 6.2vw, 5.75rem), 1.04): the hero h1.
- **Hush headline** (200 then 800, clamp(2.5rem, 5.6vw, 5.25rem), 1.12): two stacked lines after the hero, a muted whisper line over a full-weight line. Max 18ch, centred.
- **Section headline** (800, clamp(2.125rem, 4.4vw, 4rem), 1.1): every h2, max 20ch.
- **Station title** (250 inactive in Low Voice, 800 active in Quiet Ink; clamp(1.75rem, 3vw, 2.75rem); 1.2): journey stations. Weight is the active marker.
- **Point title** (700, clamp(1.375rem, 2.2vw, 1.875rem), 1.25): the counter points list.
- **Question** (600 closed, 800 open; clamp(1.0625rem, 1.6vw, 1.25rem); 1.4): FAQ triggers.
- **Lead** (Rubik 400, or 500 on yellow; clamp(1.0625rem, 1.4vw, 1.25rem); 1.6): intro paragraphs, max 34rem.
- **Body** (Rubik 400, 1.0625rem, 1.6): all other prose, 32 to 44rem measures.
- **Label** (Alexandria 700, 1.0625rem, line-height 1; small 0.9375rem): buttons; chips use 600 at 0.9375rem.
- **Caption** (Rubik 400, 0.875rem): footage captions and the sample-restaurant note.

### Named Rules
**The Weight Is Volume Rule.** State and emphasis are expressed by moving along the weight axis: shout 900, statement 800, label 700, question 600, whisper 100 to 250. An active or open item gets heavier; an inactive one gets lighter and muted. Do not signal state with a new colour where a weight change will do.

**The Two Voices Rule.** Alexandria speaks, Rubik reads. Never set running prose in Alexandria, and never set a heading, button or chip in Rubik.

**The Script-Aware Leading Rule.** English headings tighten to -0.03em tracking; Arabic headings get no tracking and open their leading (1.25 for the hero and close, 1.3 for section headings) so stacked marks never collide.

## Layout

One centred container (1360px max) with a fluid gutter (clamp(16px, 4vw, 48px)). Sections breathe with clamp(72px, 12vh, 140px) block padding; the hush and close run larger. Inside sections the rhythm is a 24px stack, 12px between controls, 10px between chips.

The hero is a full-viewport (100svh) grid: nav on top, then copy anchored bottom-start beside a tall footage column (min(68svh, 700px) high, at the phone clip's 540:1168 ratio). The shout field is absolutely positioned behind both and clipped by the hero.

"How it works" is one axis: a list of stations along a 3px ruled line at the inline start, each 78svh tall, beside a sticky full-height stage that swaps to the active station's clip. "Your kitchen" is a four-column staggered row (even items drop by clamp(24px, 6vw, 88px)). Counter points sit in two columns, each under a 3px ink rule.

Breakpoints: at 1080px the nav links hide. At 860px everything goes single column: the hero drops its min-height and stacks footage under copy, shout voices are repositioned above the headline and beside the footage (two are hidden), hero buttons stretch full width, the journey stage sticks to the top at 52svh with stations at 48svh beneath it, and the kitchen row becomes a horizontal scroll-snap strip of 68vw items. At 420px the nav button narrows its padding.

All placement uses logical properties (inline-start, padding-inline, margin-block), so Arabic RTL mirrors without overrides.

## Elevation & Depth

Flat by default. Depth comes from plane colour (yellow loud planes, Counter Paper quiet, Shelf Grey band) and from 3px ink rules, not from layered surfaces. Shadows are reserved for objects that stand in front of the page: the footage frames and the Ready button.

### Shadow Vocabulary
- **Footage lift** (`box-shadow: 0 24px 60px -24px rgb(17 20 24 / 0.45), 0 4px 14px -6px rgb(17 20 24 / 0.25)`; dark: `0 24px 60px -24px rgb(0 0 0 / 0.7), 0 4px 14px -6px rgb(0 0 0 / 0.5)`): every footage frame.
- **Ready press** (`box-shadow: 0 10px 24px -10px rgb(17 20 24 / 0.55)`): the Ready button only, so it reads as a physical key.

### Named Rules
**The Footage Floats Rule.** Only real footage and the Ready key cast a shadow. Text blocks, chips, rules and sections sit flat on their plane.

## Shapes

Two corners and a rule. Footage frames round to 20px and clip their video. Every control, chip, toggle and the skip link is a full pill (999px). Focus rings use a small 6px radius with a 3px outline offset by 3px. Grouping lines are straight 3px ink rules (station axis, point tops) or 1px hairlines (FAQ). There are no boxed cards, no device bezels, and no decorative shapes besides the brand logo, which is drawn as a CSS mask filled with currentColor so it takes the plane's ink.

### Named Rules
**The Two Corners Rule.** 20px for footage, pill for anything you can press or read as a tag. Nothing else on the page is rounded.

## Components

### Buttons
Heavy, pressable pills set in the voice face.
- **Shape:** full pill (999px), 2px transparent border so outline variants keep the same box.
- **Ink (primary):** Counter Ink fill with Signal Yellow text, 56px tall, 28px inline padding. Carries the demo link everywhere. Small size (44px, 20px padding) in the nav. On the quiet hero in dark theme it inverts to yellow fill with ink text.
- **Ready (signature):** Bell fill with Counter Ink text, 64px tall, 32px padding, 1.1875rem, a bell-ring icon, and the Ready press shadow. Exactly one per page, in the hero.
- **Line (secondary):** transparent with a currentColor 2px border; inherits the plane's ink. Used for "bring back the rush" and the contact action.
- **Hover:** fill steps (Ink Lift, Bright Bell) or a 10% currentColor wash for Line. Hover rules apply only on hover-capable devices.
- **Active:** translateY(1px) scale(0.98) over 160ms on cubic-bezier(0.16, 1, 0.3, 1).
- **Focus:** 3px outline in the plane's focus colour (Counter Ink on loud planes and light quiet planes, Signal Yellow in dark theme).

### Chips
- **Style:** the hush "truths": transparent pills with a 2px Quiet Ink border, Alexandria 600 at 0.9375rem, 10px by 20px padding, wrapped and centred with 10px gaps.
- **State:** static statements, not filters. No selected state.

### Footage
Real app screen recordings, muted, inline and looping, never autoplaying under reduced motion.
- **Frame:** 20px radius, Shelf Grey behind the poster, Footage lift shadow, video covering the frame. Aspect ratio follows the clip (540:1168 phone, 1280:890 counter, 32:27 cropped kitchen; 15:14 for Arabic kitchens).
- **Bar:** caption and a 44px round play/pause toggle on one line under the frame. The toggle is a currentColor 2px inset ring that fills with a 12% wash on hover.

### Navigation
- **Style:** 76px bar (64px under 860px) on the hero plane, inheriting its ink. Logo mask (116 by 34px, 96 by 28px on phones), three text links in Rubik 500 with 28px gaps, then the language switch, sign in, and a small Ink button pushed to the inline end.
- **States:** links underline on hover with a 2px decoration offset 0.22em. Links hide at 1080px; sign in hides at 860px.

### Journey Station (signature)
One order followed down one axis. Each station is a list item on the 3px Hairline axis; the active one gets a 3px Quiet Ink segment over the middle 60% of its axis, a title that moves from 250 to 800 weight, and swaps the sticky stage to its clip instantly.

### Counter Point
A definition pair under a 3px Quiet Ink top rule: Alexandria 700 title, Rubik body in Low Voice, 12px apart, 24px below the rule.

### FAQ Row
A full-width disclosure button (min 72px) in Alexandria 600 with a plus or minus icon at the inline end, a 1px Hairline under each row, and the answer in Low Voice with 24px bottom padding. Opening a row raises its question to 800 weight. One row open at a time; the first opens by default.

## Do's and Don'ts

### Do:
- **Do** keep Signal Yellow (#ffd84a) to the loud planes, the hero at rest and the close, with Counter Ink (#111418) text on it.
- **Do** use the Ready button's teal (#14bba6) for the single action that makes the room quiet, and nowhere else.
- **Do** express state and emphasis by weight on Alexandria's axis: 900 shout, 800 statement, 100 to 250 whisper.
- **Do** swap colours and clips instantly on state change; let only font weight glide (900ms on the shout field, 600ms on station titles).
- **Do** show real Qubell footage in 20px frames with the caption and a pausable control beneath, and label sample restaurants as samples.
- **Do** make every control and chip a full pill, at least 44px tall.
- **Do** open Arabic heading leading to 1.25 to 1.3 and keep English headings at -0.03em tracking.
- **Do** honour prefers-reduced-motion: stop the shout cycle and the recession, drop weight transitions, and never autoplay footage.

### Don't:
- **Don't** put footage inside a device bezel or phone mockup, and don't build the hero as a headline beside a mockup.
- **Don't** introduce cards, logo strips or feature-card grids; group with 3px ink rules and pills instead.
- **Don't** cross-fade or transition colour between states; the only opacity change is the scroll-linked recession of the shout field.
- **Don't** use teal as text, borders, decoration or a second button.
- **Don't** set prose in Alexandria or headings and buttons in Rubik.
- **Don't** add shadows to anything other than footage frames and the Ready key.
- **Don't** bring Line & Bell tokens (Changa, navy #0b1220, its surface greys) onto the landing page, or carry The Call's yellow and Alexandria into the product surfaces without a deliberate system change.
