---
name: add-enemy
description: Add a new enemy ship (or variant) to BLASTER 2: Enemy_SO data, prefab, pool entry and spawning. Use when asked to add, clone or tune an enemy, or to add a new pooled object type.
---

# Add an enemy

An enemy is made of four parts: **stats** (`Enemy_SO` asset), a **prefab** (`Enemy` component + movement + weapon), a **pool entry** (`PoolGameObjectType` + `EnemyPoolDatabase`), and **spawning** (`WaveManager`/`EnemySpawner` lists). Agents can do the code parts. The asset and prefab parts are Editor work for Petros, unless a running Editor can be driven through the Unity CLI.

## 1. Pool type (code)

Add the value to `enum PoolGameObjectType` in `Assets/Blaster2/Scripts/Core/Managers/PoolManager.cs`.
**Append it at the end of the enum.** Unity serializes enums as integers, so inserting in the middle silently changes every prefab, asset and scene that stores a later value. Never reorder or delete values either.

## 2. Stats (asset)

`Enemy_SO` (Create > New Enemy) has `baseHealth`, `baseSpeed` (10 to 140), `baseFireRate`, `baseDamage`, `ExplostionEffect` (a pool type) and `EnemyValue`. Duplicate the closest asset in `Assets/Blaster2/GameData/Ship/` (`Enemy1`–`Enemy8`) and rename it `Enemy9`. Duplicating in Unity gives a new GUID. Copying files outside Unity does not, so never copy the `.meta`.

New stat? Add a field to `Ship_SO`/`Enemy_SO` with a sensible default. Never rename an existing field without `[FormerlySerializedAs]`.

## 3. Prefab

Duplicate the closest prefab in `Assets/Blaster2/Prefabs/Ships/Enemies/` (in the Editor), then on the `Enemy` component set `enemy_SO` to the new asset and set the explosion pool type. Movement is chosen by component (`Ship/Movement/*EnemyMovement.cs`: dive bomb, follow path, strafe, laser...). Weapons are in `Ship/Weapons/Enemy*Weapon.cs` and use a `Weapon_SO` (projectile pool type, SFX, fire delay).
New behaviour goes in a new movement or weapon component that derives from `BaseEnemyMovement` or `EnemyWeapon`, not in `Enemy.cs`.

## 4. Pool and spawning

- `Assets/Blaster2/GameData/EnemyPoolDatabase.asset`: add an element with the new pool type, the prefab and an initial count. A type listed twice only logs a warning, so check for duplicates.
- Add the type to the spawn lists (`WaveData.enemyElements` on the WaveManager, and/or `EnemySpawner.gameObjectTypeList` in the Game scene).
- Enemies come from `PoolManager.Instance.GetObjectFromPool(type)` and go back with `SetActive(false)`. Never `Instantiate`/`Destroy` them. Reset per-spawn state in `OnEnable`, because pooled objects are reused.

## 5. Hand-off

In the PR, list the Editor steps exactly, for example: "Duplicate Enemy3.prefab → Enemy9.prefab. Set Enemy_SO = Enemy9. Add Enemy9 to EnemyPoolDatabase (count 5). Add Enemy9 to WaveManager › Wave Data › Enemy Elements." Then add a test if any new logic is pure, and run `run-unity-tests`.
