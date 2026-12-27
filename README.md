# Cheats for Triforge

A cheat menu you open while you play [Triforge](https://github.com/Lejiww/Triforge), the PC port of *The Legend of Zelda: A Link to the Past*. Everything is off until you turn it on.

![The cheat menu](docs/1-cheats.png)

## Install

It is made for Triforge 1.0.4 or newer, with your own copy of the game already added in the launcher.

1. Open Triforge's launcher and go to **Browse**.
2. Find **Cheats** and press **Install…**
3. Tick your profile, then press **Install in 1 profile**.

**To update:** open your profile's mods in the launcher and press **Update** next to Cheats, or **Update all**.

**Without Browse:** download the `.tfmod` file from the [latest release](https://github.com/rages4calm/Triforge-Cheats/releases/latest). In the launcher, go to **My mods**, press **+ Add a .tfmod**, choose the file, then press **Install…** next to Cheats.

## Open the menu

- Keyboard: **K**
- Controller: **left trigger** (LT, L2 or ZL)

You can give it any other free key or button, or two held together: open the menu, go to **Change what opens it** at the bottom, choose a line and press what you want. If you pick something the game needs, it tells you. The mod cannot see what your other mods use, so if two things open at once, change it here.

**With the [Keybind Manager](https://github.com/Ficus117/TriforgeKeybinder) mod by Ficus117**, it is also in **Options > Controls > Keybinds**, next to the game's keys and those of your other mods, and anything that clashes is shown in red. You do not need that mod to use this one.

The menu is also in the game under **Options > Mods > Cheats**.

## The cheats

**Health and supplies:** never get hurt, endless magic, endless bombs, endless arrows, full wallet, endless small keys, fill everything up.

**Moving:** walk through walls, walk and swim faster (up to x 3), dash at once, never a bunny, no knockback.

**Fighting:** hit harder (x 2, x 4 or one hit), sword beams always, spin attack at once, enemies always drop something, freeze everyone, beat every enemy on screen.

**Items and equipment:** choose every item, sword, shield, tunic, glove, bottle and heart, or press "Give me everything".

**Dungeons, pendants and crystals:** maps, compasses, big keys, small keys, and each pendant and crystal.

**Travel:** go to the dungeons and main places of both worlds, or back to a spot you marked.

| Items and equipment | Travel | Pendants and crystals |
|---|---|---|
| ![Items and equipment](docs/2-items-and-equipment.png) | ![Travel](docs/3-travel.png) | ![Pendants and crystals](docs/4-pendants-and-crystals.png) |

## Your story stays safe

The game was made to be played in one order. This mod looks after the parts that would go wrong when you have things early:

- Zelda and the priest stay where they should be, even if you already have a better sword.
- A gift from the story never replaces something better that you have.
- A boss you have not beaten still gives you his pendant or crystal, even if you gave it to yourself before.
- If you visit a Dark World dungeon before you beat Agahnim and die there, you stay in the Dark World as you should.
- Some items, the pendants and crystals, and Travel stay locked until Zelda is safe in the Sanctuary, because the escape could not go on with them.

## Good to know

- What you give yourself is saved with your game. Make a copy of your save first if you want to keep it as it was.
- Achievements still count. Turn them off in the options if you do not want them.
- One hit does not work on bosses: they take up to 4 times the damage. Agahnim and Ganon fight as usual.
- Walk through walls can take you to a place with no way out. Use Travel to come back.
- Without the Moon Pearl, Link is a bunny in the Dark World. The Magic Mirror takes him back, or turn on "Never a bunny".
- Playing online, only the host can cheat, unless the host allows everyone.
- In Hyrule Below, the tower of a hundred floors, the cheats take a rest: enjoy the climb, and find them as you left them when you come out.

**Not tested yet:** playing online with other people, a whole game from start to end with cheats on, every boss with extra hit power, the Randomizer, and anything other than Windows. If something goes wrong, please [open an issue](https://github.com/rages4calm/Triforge-Cheats/issues).

## Build it yourself

You need Windows, the [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) and Triforge installed.

```
dotnet publish -p:PublishProfile=Triforge
```

The first time, a window asks where Triforge is. The mod's file is then in `.triforge\Packages`.

## License

The mod is under the [MIT License](LICENSE). The build files come from Triforge's mod template, by Lejiww: see [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).

This is a fan-made mod. It is not made or approved by Nintendo or by Triforge's author. It holds no game files: no ROM, and nothing taken from one.
