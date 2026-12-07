# Design kit · OpenDot

All files are local, editable original vector graphics. Existing docs/design assets and home demo remain unchanged. This kit extends the orbital character family with additional state expressions and a recommendation-focused offline preview. It is a proposed visual direction, not a rendered native app.

- [Preview](preview.html): open after cloning the repo. Theme, language, menu, mascot state and mock recommendation details change locally. No data transmission, no real execution. 
- [Tokens JSON](tokens.json) and [CSS](tokens.css): consistent colors, spacing, typography. [UI specification](../UI_UX.md).
- Brand: [mark](assets/brand/mark.svg), [app icon](assets/brand/app-icon.svg), [dark wordmark](assets/brand/wordmark-dark.svg), [light wordmark](assets/brand/wordmark-light.svg). SVG source, not compiled Windows ICO; build pipeline must rasterize/verify 16–256px.
- State assets (full mascot and compact emoticon):
  
| State | Mascot | Emoticon |
|---|---|---|
| idle | [SVG](assets/mascot/idle.svg) | [SVG](assets/emoticons/idle.svg) |
| thinking | [SVG](assets/mascot/thinking.svg) | [SVG](assets/emoticons/thinking.svg) |
| working | [SVG](assets/mascot/working.svg) | [SVG](assets/emoticons/working.svg) |
| dreaming | [SVG](assets/mascot/dreaming.svg) | [SVG](assets/emoticons/dreaming.svg) |
| success | [SVG](assets/mascot/success.svg) | [SVG](assets/emoticons/success.svg) |
| approval | [SVG](assets/mascot/approval.svg) | [SVG](assets/emoticons/approval.svg) |
| error | [SVG](assets/mascot/error.svg) | [SVG](assets/emoticons/error.svg) |
| offline | [SVG](assets/mascot/offline.svg) | [SVG](assets/emoticons/offline.svg) |

- Navigation and actions: [home](assets/icons/home.svg) · [sparkles](assets/icons/sparkles.svg) · [chat](assets/icons/chat.svg) · [history](assets/icons/history.svg) · [projects](assets/icons/projects.svg) · [memory](assets/icons/memory.svg) · [automation](assets/icons/automation.svg) · [skills](assets/icons/skills.svg) · [activity](assets/icons/activity.svg) · [settings](assets/icons/settings.svg) · [check](assets/icons/check.svg) · [approval](assets/icons/approval.svg) · [error](assets/icons/error.svg) · [offline](assets/icons/offline.svg) · [dream](assets/icons/dream.svg) · [link](assets/icons/link.svg) · [send](assets/icons/send.svg) · [bell](assets/icons/bell.svg) · [pause](assets/icons/pause.svg) · [close](assets/icons/close.svg) · [folder](assets/icons/folder.svg) · [search](assets/icons/search.svg) · [lightbulb](assets/icons/lightbulb.svg) · [chevron](assets/icons/chevron.svg). [Sprite](assets/icons/sprite.svg).
- Icons use currentColor when inline/sprite; standalone img uses its own default color. Use accessible label for action icons. Mascot is decorative if status text already present. Do not represent execution using animation alone.
- No external dependencies, font files, corporate information or proprietary assets included. In production verify visual rendering and WCAG contrast with actual runtime; generate ICO/PNG sizes using approved local tools.
