# The Knock at 302

*On the monitor, you can see who's at the door. From the hallway, you can hear what's on the other side.*

![A figure at the door of apartment 302 on camera K04](Screenshots/K04.png)

**[Download for Windows x64](https://github.com/CypherAli/The-Knock-at-302/releases/download/v16.0.0/The-Knock-at-302-Windows-x64-v16.0.0.zip)** · [Release notes](https://github.com/CypherAli/The-Knock-at-302/releases/tag/v16.0.0) · [Vietnamese guide](B2_16.txt)

It's past midnight in Hanoi. You're the night guard at Block B2, an aging apartment building with eight floors, thirty-two flats and twelve security cameras. A woman stands outside apartment 302. She keeps knocking.

Record what you see on K04. Leave the desk, take your flashlight upstairs and look for the mark at the foot of the door. On the way back, listen for footsteps.

**The Knock at 302** is a first-person horror game set over a single night shift. The current build has Vietnamese in-game text. This English guide covers the full investigation.

## Your first shift

Extract the entire Windows ZIP and run `Windows/Ngo13.exe`. The executable and Unity project retain the original Vietnamese working title, *Ngõ 13*.

1. Find the security desk or press **F2** to go straight there. Press **E** to sit down.
2. Select **K04** with the arrow keys. Watch for a couple of seconds, then press **R** to record. Press **E** to leave the desk.
3. On the third floor, stand about a metre from apartment 302. Look down at the scratches beside the doorframe. Press **E** when the prompt appears.
4. Return to the desk and press **E** to compare the evidence with the recording.

You can keep exploring after the investigation. The footage and your progress last until you quit the game.

![A third-floor hallway at night](Screenshots/Hanh-lang.png)

## Controls

| Keys | Action |
| --- | --- |
| WASD, mouse, Shift | Walk, look around, sprint |
| Right mouse button, F | Zoom, toggle flashlight |
| E | Use a door, talk, pick up or drop an object |
| Space | Jump or enlarge a camera feed |
| R, Tab | Record or replay K04, switch desk views |
| Esc | Leave the desk or pause |
| F1, F9 | Toggle hints, change graphics quality |
| F2, F3, F4, F5 | Visit the desk, apartment 101, the mirror in 403 or the character gallery |

| Apartment 302 | Inside the kitchen |
| --- | --- |
| ![Floral bedding and a bedside lamp](Screenshots/Phong-ngu-302.png) | ![Kitchen shelves and cookware](Screenshots/Bep-302.png) |

## Build from source

Clone the repository and open the **Unity** subfolder in Unity Hub.

```sh
git clone https://github.com/CypherAli/The-Knock-at-302.git
```

- Use **Unity 6000.6.7f1** with Windows Build Support.
- Open `Assets/NgoHem/Scenes/HanoiMap08_Cast12.unity` and press Play.
- Choose **NgoHem → Build Windows - Ngo 13** to create the Windows folder alongside the Unity project.

The [asset notes](ASSET_PROVENANCE.md) and [B2.16 guide](B2_16.txt) credit the artwork, sound, materials and architectural references.
