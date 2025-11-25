# Trash Heist

## Description

Trash Heist is a chaotic party game about raccoons working together to pull off the ultimate score. You’ll crack safes, evade guards, and execute clever plans with the elegance of a rodent-powered Rube Goldberg machine.

## Project Information

### Unity Version:

- Latest Unity 6000.0 LTS (**Current: 6000.0.40f1**)

### Plugins Used:

- Latest Stable Photon Quantum 3 Release (**Current: 3.0.3**)
- Odin Inspector

## FAQ & Tips and Tricks

### How do I test the game locally?

Clone a second instance of the project (make sure this is on the same branch and commit as your main editor).

Don't forget to go to the Player_WaitingRoom Scene and change the `Quantum -> QuantumMap`'s `Scene` value to point to Player_WaitingRoom.

You'll also want to go to `Player_MainMenu` and, in `Logic -> PMM -> Player_MainMenuController (Script)`, unfurl the `DEBUG` section and check `IsRandom`.

Then, once everything's finished, you can simulate up to four players on the player project by going to `Window -> Multiplayer -> Multiplayer Play Mode` and checking the boxes for other players.
