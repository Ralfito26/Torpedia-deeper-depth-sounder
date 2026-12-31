# Deeper Depth Sounder

A **Torpedia** mod that adds a bridge echo-sounder console and a hull-mounted keel transducer, unlocking a standalone, movable **Sub to Seabed** cockpit gauge.

![Sub to Seabed Gauge](preview.png)

## Features

- **Keel-Referenced Seabed Clearance:** Unlike the standard depth gauge (which measures distance from the water surface down to the hull), this system measures the exact vertical distance from the **Keel Depth Transducer** down to the seafloor or cave floor directly beneath your keel.
- **Standalone Cockpit Gauge (`:: SUB TO SEABED`):**
  - Freely movable HUD window styled to match the vanilla instruments.
  - High-contrast **red pointer needle with outer scale dot** and a **3-digit digital readout** in metres.
  - **Orange 10% shallow-water warning zone** (`0` to `10%` of the active scale).
- **Switchable Scale Ranges:** Click the range selector directly on the dial to cycle between **`100 m`**, **`200 m`**, **`500 m`**, and **`1000 m`**.

## Components

| Item | Size & Placement | Power | Crafting Cost |
| :--- | :--- | :--- | :--- |
| **Deeper Depth Console** | `1×1` Interior | `2 kW` | 3× Steel, 2× Electronics, 2× Wire |
| **Keel Depth Transducer** | `1×1` Exterior (directly beneath the keel) | `0 kW` (Passive) | 3× Steel, 2× Steel Screws, 1× Electronics, 2× Wire |

## How It Works

1. Install a **Deeper Depth Console** inside your submarine and mount a **Keel Depth Transducer** directly underneath the hull's keel.
2. While powered, the mod casts a vertical acoustic ray straight down from the transducer through the active terrain grid (`SonarTerrain` / voxel map) in 1-metre steps up to 1,000 metres until it hits solid terrain.
3. Both the analog dial needle and digital readout update continuously and adjust to your selected scale (`100 m` – `1000 m`).

## Requirements

- [TorpediaML](https://github.com) `0.6.0` or later (launch the game via `TorpediaML.exe`).

## Installation

1. Download the latest `deeper-depth-sounder-v1.0.0.zip` from the [Releases](../../releases) page.
2. Extract the `deeper-depth-sounder` folder into `Documents\My Games\Torpedia\Mods\`.
3. Launch `TorpediaML.exe` and enable **Deeper Depth Sounder** in the Mods menu.

## Credits

- Created by **Ralfito** (developed with assistance from Google Gemini & Nano Banana).
