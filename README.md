# Molten Revolver At the Gates of Dawn

> A Weird West 2D top-down bullet hell shooter where you play as a cowboy fighting a variety of enemies, from bandits and wolves to aliens and zombies.

Name: Aleks Güney Demircan · Student No: 2504040219 · GitHub: akvel2  
Unity version: 6000.3.11f1  
Figma board: https://www.figma.com/design/gzbNICmm8QDDPUgKIZJMG7

## 1. Concept

The player is a lone cowboy fighting in classic western locations with 19th-century firearms. The enemies are both ordinary western threats, such as bandits and wolf packs, and supernatural ones, such as aliens and zombies. Every level throws waves of enemies at the player, and their gunfire fills the screen with bullets. The goal is to survive every wave of the level, picking up new weapons and power-ups along the way.

**Current build:** a greybox prototype. On a black background, the player is a white square that hunts white triangles by shooting white circles. The triangles come in waves and chase the player; touching one costs health. The full UI flow around it works: Splash, Main Menu, Settings, the game with its HUD, Pause and the end screen.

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
| ESC               | Pause / Resume (closes Settings first if it is open) |
| R                 | Restart (on the end screen) |

## 4. UI Vision

- **Feel:** dusty and tense, like a worn wanted poster. The UI is printed-paper western on the surface, and the sickly green of the supernatural will show up only where something alien is involved.
- **Inspirations:**
  - Old western print ephemera (wood-type posters, matchbox and tobacco labels, enamel signs): heavy Tuscan-style lettering for the title and every menu item, and torn parchment sheets for the Settings and Pause panels.
  - Pulp sci-fi comics: the "Saucer Green" accent, kept for everything alien once the greybox gets real art.
  - Planned: the Game Over screen styled as a wanted poster, with a stamp for the result.
- **How it helps the player:**
  - The HUD stays at the edges of the screen, so the middle stays clear for dodging bullets.
  - Health, the current wave and the score can each be read at a glance.
  - Colour has a fixed meaning: red means danger, damage or losing; brass means score and rewards; green means something alien.

## 5. Style Guide

|                      |                                                                                       |
|----------------------|---------------------------------------------------------------------------------------|
| Font(s)              | Rye (title, every button and menu label, panel titles, banners), Zilla Slab (HUD numbers, version text) |
| Colours              | #EDE2C8 Parchment (Main Menu background, text on dark) · #231A16 Gunsmoke (menu text, dim overlays) · #B3262A Wanted Red ("REVOLVER", loading bar, slider fill) · #D3A23D Brass (hover, splash subtitle, slider handle) · #9FBF4E Saucer Green (reserved for aliens). Black for the Splash and the greybox game. |
| Button style         | No box: black Rye text, letter-spaced. Turns Brass on hover, punches on click with a revolver shot at a random pitch. Back is bold and set apart below the list. |
| Panels               | Torn parchment sheet over a dark dim. Pops and fades in, closes faster. |
| Reference resolution | 1920 × 1080, Match 0.5                                                                |

## 6. Project Structure

```
Assets/
  Scenes/    Splash, MainMenu, Game
  Scripts/   one script per class; Editor/ holds the scene builder
  Art/UI/    UI sprites (parchment panel, loading bar, slider handle, button sprites)
  Art/Game/  greybox sprites (square, triangle, circle) and an unlit sprite material
  Fonts/     Rye, Zilla Slab and their TMP font assets
  Prefabs/   TextButton, SettingsPanel, StyledButton (+ Secondary); Game/: Bullet, Enemy
  Audio/     WildWestIntro, GunshotRevolver
  DOTween/   left where it installed itself
  Resources/      DOTween settings
  Settings/       URP renderer and pipeline settings (Unity default)
  TextMesh Pro/   TMP essentials
```

- Scenes in Build order: 0 Splash · 1 MainMenu · 2 Game
- Tools → Molten Revolver in the Unity menu rebuilds the Splash, Main Menu and Game scenes.

## 7. Screen List

| # | Screen          | What's on it                                         | Goes to                    | Status     |
|---|-----------------|------------------------------------------------------|----------------------------|------------|
| 1 | Splash          | Title scales and fades in, red loading bar           | Main Menu (auto)           | Done       |
| 2 | Main Menu       | Breathing title, Play, Settings, Quit                | Game, Settings             | Done       |
| 3 | Settings        | Master, music and effects volume sliders; music, screen shake and fullscreen toggles; quality selector; Back | Main Menu / Pause | Done |
| 4 | Game HUD        | Health, wave counter, score, wave banner (Esc pauses) | Pause, end screen         | In Unity (greybox) |
| 5 | Pause           | Resume, Settings, Main Menu                          | Game, Settings, Main Menu  | Done       |
| 6 | Game Over / Win | "YOU DIED" or "YOU SURVIVED", score, R to restart, Esc for Main Menu | Game, Main Menu | In Unity (greybox; wanted-poster version planned) |

Status: Planned / Wireframed / In Unity / Done

## 8. Juice List

| #  | Where                        | Effect                              | Trigger               | DOTween                          | Status |
|----|------------------------------|-------------------------------------|-----------------------|----------------------------------|--------|
| 1  | All menu buttons             | Punch scale                         | Click                 | DOPunchScale                     | Done   |
| 2  | Main Menu title              | Breathing                           | Always (loop)         | DOScale + Yoyo                   | Done   |
| 3  | Splash title                 | Scale up + fade in                  | Scene start           | DOScale (OutBack), DOFade        | Done   |
| 4  | Splash loading bar           | Fills left to right                 | After the title       | DOFillAmount                     | Done   |
| 5  | Splash title and bar         | Punch                               | Bar is full           | DOPunchScale                     | Done   |
| 6  | Splash → Main Menu → Game    | Fade to black, fade in              | Scene change          | DOFade                           | Done   |
| 7  | Settings and Pause panels    | Pop + fade in, faster close         | Open / close          | DOScale (OutBack), DOFade        | Done   |
| 8  | Menu text                    | Colour change (black → Brass)       | Hover                 | —                                | Done   |
| 9  | Buttons and shooting         | Revolver shot at a random pitch     | Click / fire          | —                                | Done   |
| 10 | Score and health text        | Pop                                 | Value changes         | DOPunchScale                     | Done   |
| 11 | Wave banner                  | Fade in, hold, fade out             | New wave              | DOFade (Sequence)                | Done   |
| 12 | Enemies                      | Pop in / shrink out                 | Spawn / death         | DOScale                          | Done   |
| 13 | Player                       | Blink + camera shake                | Takes a hit           | DOFade (loop), DOShakePosition   | Done   |
| 14 | End screen                   | Fade in                             | Round ends            | DOFade                           | Done   |

## 9. Playtest

(Filled in class on 17 December.)
- Tester: [name]
- What confused them:
- What they liked:
- What I changed after the test:

## 10. AI Use

- Claude (Anthropic): planning the milestones as task lists; building the Figma board (style guide, screen flow, wireframes); turning my button SVG into Unity sprites; writing the Unity scripts and the editor tool that builds the Splash, Main Menu, Settings, Pause and greybox Game scenes; and drafting and updating this README.

## 11. Credits & Licences

| Asset | Author | Link | Licence |
|-------|--------|------|---------|
| Rye (font) | Nicole Fally | https://fonts.google.com/specimen/Rye | SIL Open Font License 1.1 |
| Zilla Slab (font) | Typotheque for Mozilla | https://fonts.google.com/specimen/Zilla+Slab | SIL Open Font License 1.1 |
| DOTween (HOTween v2) | Demigiant | https://dotween.demigiant.com | Free version, Demigiant licence |
| "Wild West #1", used as WildWestIntro.wav (music) | danlucaz (Daniel Lucas) | https://freesound.org/people/danlucaz/sounds/569894/ | CC0 1.0 |
| "Two western movie style gun shots with ricochets", trimmed to one shot as GunshotRevolver.wav (sound effect) | YleArkisto | https://freesound.org/people/YleArkisto/sounds/410372/ | CC BY 4.0 |
| "Old Paper Sheet Isolated" (iStock #456106063), used as UI_Panel_Settings.png | robynmac | https://www.istockphoto.com/photo/old-paper-sheet-isolated-gm456106063-30713220 | iStock Standard License |
