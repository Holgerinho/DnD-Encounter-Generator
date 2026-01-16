# 🐉 DnD Encounter Generator v1.0

Welcome to **DnD Encounter Generator v1.0**, an application designed to help Dungeon Masters quickly generate balanced encounters for their Dungeons & Dragons campaigns.

An **encounter** is a combat scenario between player characters and enemies. Defeating enemies grants **experience points (XP)** and usually a **reward** consisting of coins and items.  
This tool automates that process while still allowing flexibility and customization.

---

## 📦 Installation & Running the Application
📦 How to Run the Application (Important)

This project is intended to be run from source using Visual Studio.
There is no installer and no executable included in the repository.
The source code is the intended submission format.

✅ Requirements

Windows
Visual Studio 2022
.NET Desktop Development workload installed
SQL Server LocalDB (automatically used by Entity Framework)

▶️ Running the Project

1. Clone or download the repository
2. Open Visual Studio 2022
3. Navigate to the folder where you saved the repostery and open the solution file: Dnd Encounter Generator.sln
4. In Visual Studio:
- Make sure Dnd Encounter Generator is set as the Startup Project
- Configuration should be Debug or Release
- Press F5 or click Start (▶)
The application will start normally.

On first run:
The database is created automatically
All monsters, loot, tags, and relations are seeded automatically
No manual database setup is required.

## 🌿 Branch Structure

This repository uses the following branch strategy:

- **`master`**
- Contains the **final, stable source code**
- Use this branch if you want to **review or grade the code**

- **`Dev`**
- Used for integration, testing, and merging features
- Not guaranteed to be stable at all times

- **`User-Henrik`**, **`User-Holge`**, **`User-Kallux`**
- Individual development branches for each team member

- **`submission`**
- Contains **only the standalone build**
- Intended for running and testing the application

> If you want to inspect the implementation, please use the **`master` branch**.

---

## 🎲 About the Application

The application is designed to be **intuitive and easy to use**, but a short guide is provided below to explain the different modes and features.

---

## 🛠 Admin Mode

In **Admin Mode**, you can create your own **monsters** and **loot items**.  
These custom entries will be available when generating encounters.

⚠️ **Important**
- Official D&D monsters and loot **cannot be edited or deleted**
- Only user-created content can be modified
- Future versions will support:
- Multiple rule sets
- Optional official expansions
- Rule selection during generation

---

## 👹 Monster Creation

Each monster has the following properties:

- **Name**  
The monster’s name

- **HP (Hit Points)**  
How much damage the monster can take before being defeated

- **AC (Armor Class)**  
How difficult it is to land a damaging hit on the monster

- **XP (Experience Points)**  
XP rewarded for defeating the monster

- **Description**  
A short description of the monster

- **Environment Tags**  
Where the monster can be found (forest, swamp, desert, etc.)

- **Monster Type Tags**  
What kind of creature it is  
*(A monster may have multiple types, e.g. Undead + Dragon)*

---

## 💎 Loot Creation

Each loot item has the following properties:

- **Name**  
Item name

- **Rarity**  
- Non-magical  
- Magical (Common → Legendary)

- **Value**  
Item value, used during loot generation

- **Description**  
Description of the item

- **Attunement Required**  
Whether a ritual is required before the item can be used

---

## ⚔️ Generator Mode

This is where encounters are generated.

You can configure:
- Party size
- Party level
- Difficulty
- Allowed environments
- Allowed monster types
- Loot rules (magic allowed / non-magical only)

### Suggested Testing Setup
To see the full range of the generator:
- Select **all environment and monster tags**
- Enable **magic items**
- Set party size and level to maximum
- Choose **Deadly** difficulty
**TIP:** If you are curious about the offical monsters, try looking them up in the offical Dungeons and Dragons webpage: https://www.dndbeyond.com/monsters
---

### Example Scenario
Our current D&D party:
- **3 players**
- **Level 3**
- **Ancient Greek–inspired setting (mediteranian, coastal, mountains)**
- Moderate experience level, **Medium → Hard** 
See if you can generate some realistic encounters and rewards based on this,
but also feel free to generate your own encounters to test the system!

---

## ⚠️ Known Issues

- Some monsters does apparently not have neither monster nor environment tags in the offical rules.
→ These monsters cannot currently be generated  
→ Will be fixed in future updates

- Party level slider is limited to levels **1–3**  
→ This was a design decision to simplify expansion later, but may be cumbersome to use in its current state.

---

## 🚀 Future Improvements

- Full support for higher player levels
- Better tag coverage for all monsters
- Multiple rule sets and official expansions
- Improved UX and validation feedback

---

## ❤️ Final Notes

This project was developed as part of a school assignment and represents a **Minimum Viable Product (MVP)** with room for future expansion.

Thank you for testing and reviewing our work!

Sincerly Henrik Nyström  - **Sweviceroy**
         Erik Holgersson - **Holgerino**
         Kalle Lindberg  - **Kallux**
