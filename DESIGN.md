---
name: Qubell
description: The Call, the visual world of Qubell's public landing page. Scoped to the marketing surface only.
colors:
  shout: "#14bba6"
  shout-idle: "#129d8e"
  shout-ink: "#0b1220"
  shout-muted: "#0d3038"
  bell: "#d7f5f0"
  bell-hover: "#ffffff"
  bell-ink: "#0b1220"
  ink-hover: "#2a3038"
  bg: "#f3f5f4"
  bg-2: "#e6ebe9"
  fg: "#0b1220"
  muted: "#4a5451"
  line: "#c3cbc8"
  whisper: "#cfd6d3"
  focus: "#0b1220"
  bg-dark: "#0b1220"
  bg-2-dark: "#141d2f"
  fg-dark: "#eef1f0"
  muted-dark: "#a7b1ad"
  line-dark: "#39424a"
  whisper-dark: "#262d33"
  focus-dark: "#14bba6"
typography:
  shout:
    fontFamily: "Alexandria, Rubik, system-ui, sans-serif"
    fontSize: "clamp(1.6rem, 4.4vw, 4.4rem) to clamp(5rem, 17vw, 17rem)"
    fontWeight: 200
    lineHeight: 1
    fontVariation: "wght 200 calling and idle, 100 quiet"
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
> The landing page shares Qubell teal (#14bba6), navy (#0b1220) and the Rubik reading face with the guest, counter, owner and admin surfaces. The shared brand colours come from `web/src/styles/tokens.css`. The landing page uses Alexandria for display type.

## Overview

**Creative North Star: "The Call"**

The page is a cashier calling order numbers across a rush-hour counter. It opens with a full-bleed Qubell teal field and a band of thin Arabic and English order numbers. Each takes a turn in navy, then falls back. Ready changes the hero to the quiet theme surface in one frame. The closing demo section returns to Qubell teal.

Alexandria sets the weight hierarchy for headlines, labels and station titles. Decorative order numbers stay thin and change colour as each one is called. Real app footage sits in rounded frames with captions and playback controls underneath. Generous section padding gives each section room.

The world rejects the category default of a headline beside a phone mockup, logo strips, and feature cards. There are no cards anywhere on the page; grouping is done with ink rules and pills.

**Key Characteristics:**
- The hero and close use Qubell teal. Quiet sections use cool off-white in light mode and navy in dark mode.
- Weight is volume: Alexandria variable from 100 to 900, with weight changes as the main state signal.
- Pale mint and a navy outline distinguish the Ready action on teal.
- Real app footage in 20px frames; every control and chip is a full pill.
- State swaps are instant colour changes; only weight is allowed to glide.
- Arabic-first, RTL-native, logical properties throughout.

## Colors

Qubell teal and navy anchor the page. Cool neutrals carry the quieter sections.

### Primary
- **Qubell Teal** (`shout`) fills the initial hero and closing section. It also supplies the ink buttons' text and the dark theme's quiet focus ring.
- **Idle Teal** (`shout-idle`) mixes teal with navy for the decorative order numbers between their turns.
- **Qubell Navy** (`shout-ink`) supplies headings, ink button fills and focus outlines on teal.
- **Deep Teal** (`shout-muted`) supplies supporting text on teal.
- **Ink Lift** (ink-hover): the ink button's hover fill.

### Secondary
- **Pale Mint** (`bell`) fills the Ready button. Navy supplies its label and outline.
- **White** (`bell-hover`) is the Ready button's hover fill.

### Neutral
- **Counter Paper** (bg): the quiet page ground, and the hero ground after Ready.
- **Shelf Grey** (bg-2): the empty footage frame behind a loading video.
- **Quiet Ink** (fg): body text, headings, chip borders and the 3px rules on the quiet planes.
- **Low Voice** (muted): secondary prose, inactive station titles, FAQ answers, footage captions.
- **Hairline** (line): the 3px journey axis and 1px FAQ dividers.
- **Whisper** (whisper): the shouted numbers after Ready, at weight 100.
- **Dark theme** uses navy and light text on quiet sections, with a teal focus ring. The teal hero and close use navy text in both themes.

### Named Rules
**The Two Volumes Rule.** The initial hero and closing section use Qubell teal. Quiet sections use the theme surface. Pale mint identifies the Ready interaction within the hero.

**The Hard Swap Rule.** Colour and background changes between states are instant: no colour transitions and no opacity cross-fades when a state flips. The only opacity change on the page is the scroll-linked recession of the shout field as the hero leaves the viewport.

## Typography

**Display Font:** Alexandria, variable 100 to 900, self-hosted in Arabic, Latin and Latin Extended subsets (with Rubik, system-ui fallback)
**Body Font:** Rubik, 400 to 700 (with system-ui, -apple-system, Segoe UI fallback)

**Character:** Alexandria is the voice: everything that speaks (headings, buttons, chips, questions, station titles, kitchen names) is set in it, and its weight axis is the volume knob. Rubik is the reading face for prose, kept steady so the voice can move.

### Hierarchy
- **Shout** uses weight 200 for calling and idle, then weight 100 in the quiet hero. The decorative number row changes colour over a 7.2s cycle.
- **Display** (900, clamp(2.75rem, 7vw, 6rem), 1.04): the closing headline only. The loudest set text on the page, max 16ch.
- **Headline** (800, clamp(2.75rem, 6.2vw, 5.75rem), 1.04): the hero h1.
- **Hush headline** (200 then 800, clamp(2.5rem, 5.6vw, 5.25rem), 1.12): two stacked lines after the hero, a muted whisper line over a full-weight line. Max 18ch, centred.
- **Section headline** (800, clamp(2.125rem, 4.4vw, 4rem), 1.1): every h2, max 20ch.
- **Station title** (250 inactive in Low Voice, 800 active in Quiet Ink; clamp(1.75rem, 3vw, 2.75rem); 1.2): journey stations. Weight is the active marker.
- **Point title** (700, clamp(1.375rem, 2.2vw, 1.875rem), 1.25): the counter points list.
- **Question** (600 closed, 800 open; clamp(1.0625rem, 1.6vw, 1.25rem); 1.4): FAQ triggers.
- **Lead** (Rubik 400, or 500 on teal; clamp(1.0625rem, 1.4vw, 1.25rem); 1.6): intro paragraphs, max 34rem.
- **Body** (Rubik 400, 1.0625rem, 1.6): all other prose, 32 to 44rem measures.
- **Label** (Alexandria 700, 1.0625rem, line-height 1; small 0.9375rem): buttons; chips use 600 at 0.9375rem.
- **Caption** (Rubik 400, 0.875rem): footage captions and the sample-restaurant note.

### Named Rules
**The Weight Is Volume Rule.** Statements use weight 800, labels use 700, and questions use 600. An active station gets heavier. The decorative numbers remain thin during the call and drop to weight 100 when the hero quiets.

**The Two Voices Rule.** Alexandria speaks, Rubik reads. Never set running prose in Alexandria, and never set a heading, button or chip in Rubik.

**The Script-Aware Leading Rule.** English headings tighten to -0.03em tracking; Arabic headings get no tracking and open their leading (1.25 for the hero and close, 1.3 for section headings) so stacked marks never collide.

## Layout

One centred container (1360px max) with a fluid gutter (clamp(16px, 4vw, 48px)). Sections breathe with clamp(72px, 12vh, 140px) block padding; the hush and close run larger. Inside sections the rhythm is a 24px stack, 12px between controls, 10px between chips.

The hero is a full-viewport (100svh) grid: nav on top, then copy anchored bottom-start beside a tall footage column (min(68svh, 700px) high, at the phone clip's 540:1168 ratio). The shout field is absolutely positioned behind both and clipped by the hero.

"How it works" is one axis: a list of stations along a 3px ruled line at the inline start, each 78svh tall, beside a sticky full-height stage that swaps to the active station's clip. Two small stills and a caption at the end show restaurant branding. Counter points sit in two columns, each under a 3px ink rule.

The nav links hide at 1080px. At 860px the hero stacks footage under its copy, the shout voices sit above the headline and beside the footage, and the hero buttons stretch full width. The journey stage sticks to the top at 52svh with 48svh stations beneath it. The branding caption can wrap above the stills. The nav button narrows its padding at 420px.

All placement uses logical properties (inline-start, padding-inline, margin-block), so Arabic RTL mirrors without overrides.

## Elevation & Depth

The teal and neutral surfaces give the page depth. Three-pixel rules guide the eye, and the footage frames and Ready button cast shadows.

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
- **Ink (primary)** uses navy with teal text, 56px tall with 28px inline padding. It carries the demo link, including the smaller nav version. The quiet dark hero uses teal with navy text.
- **Ready (signature):** Bell fill with Counter Ink text, 64px tall, 32px padding, 1.1875rem, a bell-ring icon, and the Ready press shadow. Exactly one per page, in the hero.
- **Line (secondary):** transparent with a currentColor 2px border; inherits the plane's ink. Used for "bring back the rush" and the contact action.
- **Hover:** fill steps (Ink Lift, Bright Bell) or a 10% currentColor wash for Line. Hover rules apply only on hover-capable devices.
- **Active:** translateY(1px) scale(0.98) over 160ms on cubic-bezier(0.16, 1, 0.3, 1).
- **Focus** uses a 3px navy outline on teal and light surfaces and a teal outline on quiet navy surfaces.

### Chips
- **Style:** the hush "truths": transparent pills with a 2px Quiet Ink border, Alexandria 600 at 0.9375rem, 10px by 20px padding, wrapped and centred with 10px gaps.
- **State:** static statements, not filters. No selected state.

### Footage
Real app screen recordings, muted, inline and looping, never autoplaying under reduced motion.
- **Frame** uses a 20px radius, Shelf Grey behind the poster, the footage lift shadow, and video covering the clip's aspect ratio (540:1168 phone, 1280:890 counter). The branding stills use a 4:3 crop with 12px corners.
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
- **Do** use Qubell teal (#14bba6) and navy (#0b1220) for the hero, close and primary controls.
- **Do** use pale mint and navy for the Ready button.
- **Do** keep order numbers thin. Use Alexandria's weight axis for headings, labels and station emphasis.
- **Do** swap colours and clips instantly on state change; let only font weight glide (900ms on the shout field, 600ms on station titles).
- **Do** show real Qubell footage in 20px frames with the caption and a pausable control beneath, and label sample restaurants as samples.
- **Do** make every control and chip a full pill, at least 44px tall.
- **Do** open Arabic heading leading to 1.25 to 1.3 and keep English headings at -0.03em tracking.
- **Do** honour prefers-reduced-motion: stop the shout cycle and the recession, drop weight transitions, and never autoplay footage.

### Don't:
- **Don't** put footage inside a device bezel or phone mockup, and don't build the hero as a headline beside a mockup.
- **Don't** introduce cards, logo strips or feature-card grids; group with 3px ink rules and pills instead.
- **Don't** cross-fade or transition colour between states; the only opacity change is the scroll-linked recession of the shout field.
- **Don't** set prose in Alexandria or headings and buttons in Rubik.
- **Don't** add shadows to anything other than footage frames and the Ready key.
- **Do** use the shared brand colour tokens and keep marketing typography scoped to the landing page.
