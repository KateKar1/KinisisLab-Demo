# KinisisLab

KinisisLab is a project I developed for my undergraduate thesis in Computer Science at the University of Crete (2026).

The aim of the project was to create an interactive rehabilitation application based on the Star Excursion Balance Test (SEBT), using Unity and a wearable micro:bit sensor.

## Features

- Real-time motion tracking
- Interactive rehabilitation exercises
- Movement detection and reach distance estimation
- Patient progress tracking
- Physiotherapist dashboard

## Technologies

- Unity
- C#
- BBC micro:bit
- Supabase

Through this project, I had the opportunity to work with motion sensors, game development and database integration, combining my interests in software development and embedded systems.

## Demo

https://github.com/user-attachments/assets/5dfa6f78-8f66-4eb0-b7c1-f34983ed5680

## Running the Demo

The application can be tested without a physical micro:bit sensor using keyboard input.

1. Open the project in Unity.
2. Open `Assets/Scenes/Game.unity`.
3. Select **GameManager** in the Hierarchy.
4. In the Inspector, enable **Use Keyboard** under the **Reach Detector** component.
5. Save the scene and open the MainMenu scene.
6. Enter Play Mode and start an exercise.

## Demo Database

This version uses a separate Supabase database populated with synthetic patient and session data.

The dashboard includes historical data for both legs, exercise types and difficulty levels.

The demo database is shared and publicly writable. Please do not enter real patient information.



