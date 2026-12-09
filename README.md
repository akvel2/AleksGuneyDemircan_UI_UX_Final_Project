# Molten Revolver At the Gates of Dawn

> A Weird West 2D top-down bullet hell shooter where you play as a cowboy fighting a variety of enemies, from bandits and wolves to aliens and zombies.

Name: Aleks Güney Demircan · Student No: 2504040219 · GitHub: akvel2  
Unity version: 6000.3.11f1  
Figma board: https://www.figma.com/design/gzbNICmm8QDDPUgKIZJMG7

## 1. Concept

The player is a lone cowboy fighting in classic western locations with 19th-century firearms. The enemies are both ordinary western threats, such as bandits and wolf packs, and supernatural ones, such as aliens and zombies. Every level throws waves of enemies at the player, and their gunfire fills the screen with bullets. The goal is to survive every wave of the level, picking up new weapons and power-ups along the way.

## 2. Core Mechanic

- **The player:** moves around the arena, dodges enemy bullets and shoots back at the waves of enemies.
- **Win when:** every wave of the level is survived.
- **Lose when:** the player's health runs out.

## 3. Controls

| Key / Input       | Action |
|-------------------|--------|
| W / A / S / D     | Move   |
| Mouse             | Aim    |
| Left Mouse Button | Shoot  |
| ESC               | Pause  |

## 4. UI Vision

- **Feel:** dusty and tense, like a worn wanted poster. The UI is printed-paper western on the surface, and the sickly green of the supernatural shows up only where something alien is involved.
- **Inspirations:**
  - Old western print ephemera (wood-type posters, matchbox and tobacco labels, enamel signs): heavy Tuscan-style lettering for titles, red blocks with cream double frames for buttons, ribbon banners for panel headers.
  - Pulp sci-fi comics: the halftone texture and the "Saucer Green" accent that marks everything alien.
  - The Game Over screen is styled as a wanted poster, with a stamp for the result.
- **How it helps the player:**
  - The HUD stays at the edges of the screen, so the middle stays clear for dodging bullets.
  - Health, the current wave and the score can each be read at a glance.
  - Colour has a fixed meaning: red means danger, damage or losing; brass means score and rewards; green means something alien.

## 5. Style Guide

|                      |                                                                                       |
|----------------------|---------------------------------------------------------------------------------------|
| Font(s)              | Rye (titles, panel headers, result stamps), Zilla Slab (body, buttons, HUD numbers)   |
| Colours              | #EDE2C8 Parchment (panels, text on dark) · #231A16 Gunsmoke (backgrounds, outlines, body text) · #B3262A Wanted Red (primary buttons, damage, Lose) · #D3A23D Brass (score, hover, Win) · #9FBF4E Saucer Green (aliens only) |
| Button style         | Red slab with a thick Gunsmoke outline, a cream inner line and a hard drop shadow; 9-sliced. Hover turns brass, pressed loses the shadow. |
| Reference resolution | 1920 × 1080, Match 0.5                                                                |

## 6. Project Structure

```
Assets/
  Scenes/    Splash, MainMenu, Game
  Scripts/
  Art/UI/
  Fonts/
  Prefabs/
  Audio/
  Plugins/   DOTween (left where it installs itself)
```

- Scenes in Build order: 0 Splash · 1 MainMenu · 2 Game

## 7. Screen List

| # | Screen          | What's on it                                         | Goes to                    | Status     |
|---|-----------------|------------------------------------------------------|----------------------------|------------|
| 1 | Splash          | Logo, game title, loading bar                        | Main Menu (auto)           | Wireframed |
| 2 | Main Menu       | Breathing title, Play, Settings, Quit, key art       | Game, Settings             | In Unity   |
| 3 | Settings        | Volume slider, music toggle, quality dropdown, Back  | Main Menu / Pause          | Wireframed |
| 4 | Game HUD        | Health, wave counter, score, Pause button            | Pause, Game Over / Win     | Wireframed |
| 5 | Pause           | Resume, Settings, Main Menu                          | Game, Settings, Main Menu  | Wireframed |
| 6 | Game Over / Win | Result (Win or Lose), score, waves survived, Restart, Main Menu | Game, Main Menu | Wireframed |

Status: Planned / Wireframed / In Unity / Done

## 8. Juice List

| # | Where             | Effect                         | Trigger              | DOTween                    | Status  |
|---|-------------------|--------------------------------|----------------------|----------------------------|---------|
| 1 | Main Menu buttons | Punch scale                    | Click                | DOPunchScale               | Done    |
| 2 | Title             | Breathing                      | Always (loop)        | DOScale + Yoyo             | Done    |
| 3 | Splash bar        | Fill, then punch               | Scene start          | DOFillAmount, DOPunchScale | Planned |
| 4 | Score text        | Pop                            | Score changes        | DOPunchScale               | Planned |
| 5 | Game Over panel   | Scale in + fade                | Game ends            | DOScale, DOFade            | Planned |
| 6 | Health display    | Shake                          | Player takes a hit   | DOShakePosition            | Planned |
| 7 | Wave banner       | Slides in, then out            | New wave starts      | DOAnchorPos                | Planned |

## 9. Playtest

(Filled in class on 17 December.)
- Tester: [name]
- What confused them:
- What they liked:
- What I changed after the test:

## 10. AI Use

- Claude (Anthropic): planning the milestone as a task list, building the Figma board (style guide, screen flow, wireframes), DOTween starter code for the button punch and title breathing, and drafting this README.

## 11. Credits & Licences

| Asset | Author | Link | Licence |
|-------|--------|------|---------|
| Rye (font) | Nicole Fally | https://fonts.google.com/specimen/Rye | SIL Open Font License 1.1 |
| Zilla Slab (font) | Typotheque for Mozilla | https://fonts.google.com/specimen/Zilla+Slab | SIL Open Font License 1.1 |
| DOTween (HOTween v2) | Demigiant | https://dotween.demigiant.com | Free version, Demigiant licence |
