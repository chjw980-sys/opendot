# OpenDot design system

기존 행성형 시각 자산과 호환되도록 Lavender/Midnight 계열을 계승한다. 새 [토큰 JSON](design/tokens.json)과 [CSS](design/tokens.css)를 단일 소스로 사용한다. 앱에 적용할 때 정해진 토큰 이름을 유지하고 임의 색을 추가하지 않는다.

| 토큰 | Dark | Light |
|---|---|---|
| bg | #101019 | #F6F5FA |
| surface | #1B1B28 | #FFFFFF |
| raised | #252336 | #F0EDF7 |
| border | #363348 | #DAD6E5 |
| text | #F1EDF9 | #252337 |
| muted | #B2ABC4 | #625D73 |
| accent | #B8A5FF | #6748C5 |
| primary | #A78BFA | #6946C9 |
| on-primary | #211439 | #FFFFFF |
| success | #6EE7B7 | #087657 |
| warning | #FCD34D | #785000 |
| danger | #FCA5A5 | #AD2636 |
| info | #93C5FD | #1D53A1 |

- Font: local licensed Pretendard if available; otherwise Segoe UI, Malgun Gothic, system sans. No bundled fonts/CDN. Body 14–16, caption 13, section 20, hero 32px; line height 1.5–1.6.
- Spacing 4/8/12/16/24/32/48; radius 8/12/16/24. Main CTA 40–44px; touch target 44 where practical. Input 44px. Focus ring 2px + offset.
- Icon: 24×24 viewBox, 1.8px stroke, rounded cap/join, currentColor; 16/20/24 render sizes. Use local original SVG set; no emojis as primary action icons. Status face/emoticon set is vector art.
- App icon: same orbital mark at 16/24/32/48/256px; never redraw independently. Wordmark on dark/light separate.
- Component states: button (default/hover/focus/pressed/disabled/loading), text field (empty/filled/invalid/disabled), card (default/hover/selected), dialog (confirmation/approval/error), list (loading/empty/error/success). Buttons must indicate actual pending state. No nested interactive controls.
- Contrast target: WCAG AA 4.5:1 normal text, 3:1 large text and actionable boundaries; test actual compositions. Color is not sole state indicator.
- i18n: keys not hard-coded in product UI; plural/date/time locale-aware; allow text expansion; no clipping Korean IME. System theme defaults, manual overrides persist.
- Motion: respect OS reduced motion and a manual disable option. No infinite decorative high-frequency animation. 
- Asset use: [asset index](design/README.md). Test exact paths, SVG XML validity, color contrast, high DPI; screenshots are not evidence of functionality.
