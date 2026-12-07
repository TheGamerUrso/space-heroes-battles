---
name: add-game-event
description: Add or use a typed game event on BLASTER 2's EventBus (publish/subscribe via IEventService). Use when one system needs to tell others that something happened, e.g. enemy killed, item picked up, wave started.
---

# Add a game event

Events are plain classes, keyed by type, sent through `IEventService` (EventManager → `EventBus` asset). First check `Assets/Blaster2/Scripts/Core/Events/`: reuse an event if one already fits.

## 1. Define the event

`Assets/Blaster2/Scripts/Core/Events/<Something>Event.cs`. Use a past-tense name, carry only data, and no logic:
```csharp
public class BossDefeatedEvent
{
    public int Wave;
    public int Reward;
}
```
Existing events are in the global namespace. Keep new ones there too for consistency.

## 2. Publish

```csharp
private IEventService eventService;
private void Start() => eventService = GameContext.Get<IEventService>();

private void OnBossDied() =>
    eventService?.Publish(new BossDefeatedEvent { Wave = wave, Reward = reward });
```
Hot path (fired many times per second, e.g. per projectile hit): cache one instance and reuse it rather than allocate a new event every time, provided no subscriber keeps the reference.

## 3. Subscribe, and always unsubscribe

```csharp
private void Start()
{
    eventService = GameContext.Get<IEventService>();
    eventService.Subscribe<BossDefeatedEvent>(OnBossDefeated);
}
private void OnDestroy() => eventService?.Unsubscribe<BossDefeatedEvent>(OnBossDefeated);
//====================================================================================================
private void OnBossDefeated(BossDefeatedEvent e) { /* ... */ }
```
- Pass a **method**, never a lambda: a lambda can't be unsubscribed and leaks.
- Pair Subscribe/Unsubscribe in the same lifecycle (`Start`/`OnDestroy`, or `OnEnable`/`OnDisable` for pooled objects, which are disabled rather than destroyed).
- A handler must not throw: one exception stops the remaining subscribers.

## 4. Test

Add a case to `Assets/Editor/Tests/EventBusTests.cs`, or a test for the subscriber's logic (see `run-unity-tests`).
