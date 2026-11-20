# BunnyPet Development Guide

Modification for Vintage Story, for versions 1.22 and up.
Focuses on custom entity "Bunny" that is based on but distinct from vanila Hares.
Adds code and properties related to this entity.

## Project Layout

- `BunnyPet/src/`: C# mod code.
- `BunnyPet/assets/`: game assets, patches, translations, and handbook content.
- `BunnyPet/modinfo.json`: mod metadata and compatibility requirements.
- `CakeBuild/`: Cake Frosting build, validation, and packaging tasks.
- `CakeBuild/bin/Debug/VintagestoryAPI.xml`: local Vintage Story API documentation. Consult it before introducing or changing API calls.

Do not edit generated output in `BunnyPet/bin/`, `BunnyPet/obj/`, or `Releases/`.

# Guidlines
- If you unsure of how underlying code or api works, dont just say that you are unsure, instead spend resources on docs/code/web search 

## Prerequisites

- .NET 10 SDK.
- Vintage Story 1.22.0, with `VINTAGE_STORY` pointing at its installation directory.
- `BunnyPet/external/PetAI.dll` from Pet AI 5.1.1. This local dependency is intentionally ignored by Git.

The Vintage Story directory must provide `VintagestoryAPI.dll` and `Mods/VSSurvivalMod.dll`.

## Workflow
- Debugging is conducted with an help of a developer. Using build command, testing, generating logs is on dev side.
- Use @HANDOFF.md as a work log. After each response, edit it by adding new entry or edit last one and summarise what was done and what is the next step

## Change Guidelines

- Keep entity behavior property names aligned with the JSON asset definitions that reference them.
- Keep behavior logic safe on both client and server unless it is explicitly side-specific.
- Update `modinfo.json` dependencies when using APIs that require a newer game, Survival Mod, or Pet AI version.
- Keep JSON valid and retain existing translation keys when changing assets.
- Do not add game binaries or `external/PetAI.dll` to version control.
