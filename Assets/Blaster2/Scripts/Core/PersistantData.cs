using System;

using TheGamerUrso.Core;
using UnityEngine;
using UnityEngine.SceneManagement;


[Serializable]
[DefaultExecutionOrder(-100)]
public class PersistantData : ServiceComponent<IDataService>, IDataService
{
    public Player_SO[] Players;
    public PlayerData playerData;
    public GameSettings gameSettings;

    [Tooltip("Turn off to test with a fresh profile every time. Saves are not read or written.")]
    [SerializeField] private bool savingEnabled = true;

    protected override void Awake()
    {
        base.Awake();
        Load();
        SceneManager.activeSceneChanged += OnActiveSceneChanged;
    }

    protected override void OnDestroy()
    {
        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
        base.OnDestroy();
    }

    // Android can kill a backgrounded app without calling OnApplicationQuit, so save on pause too.
    private void OnApplicationPause(bool paused)
    {
        if (paused) Save();
    }

    private void OnApplicationQuit()
    {
        Save();
    }

    private void OnActiveSceneChanged(Scene previous, Scene next)
    {
        Save();
    }

    public void Load()
    {
        playerData = savingEnabled ? SaveSystem.Load(SaveSystem.DefaultPath, Players) : null;
        if (playerData == null)
        {
            playerData = new PlayerData(Players);
        }

        new GameSettings(
                 playerData.playerSettingsData.SFXVolume,
                 playerData.playerSettingsData.MusicVolume,
                 playerData.playerSettingsData.AutoAttack,
                 playerData.playerSettingsData.mute,
                 playerData.playerSettingsData.ControlScene);
    }

    public void Save()
    {
        if (!savingEnabled || playerData == null) return;
        SaveSystem.Save(playerData, SaveSystem.DefaultPath);
    }

    public PlayerData GetPlayerData()
    {
        return playerData;
    }
}
