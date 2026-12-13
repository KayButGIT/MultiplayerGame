using System.Collections;
using System.Linq;
using UnityEngine;

public sealed class ClassSelectionManager : MonoBehaviour
{
    [SerializeField] private ClassConfiguration[] classes;
    [SerializeField] private PlayerSpawner playerSpawner;
    [SerializeField] private CombatUIManager ui;
    [SerializeField, Min(1)] private int countdownSeconds = 3;
    private bool _selectionLocked;

    public void Configure(ClassConfiguration[] classConfigurations, PlayerSpawner spawner, CombatUIManager uiManager)
    {
        classes = classConfigurations;
        playerSpawner = spawner;
        ui = uiManager;
    }

    private void Start()
    {
        if (classes == null || classes.Length < 4)
        {
            classes = Resources.LoadAll<ClassConfiguration>("CombatClasses")
                .OrderBy(item => item.className)
                .Take(4)
                .ToArray();
        }

        if (classes.Length < 4 || classes.Any(item => item == null))
        {
            Debug.LogError("ClassSelectionManager requires four valid ClassConfiguration assets in Resources/CombatClasses.", this);
            enabled = false;
            return;
        }
        if (playerSpawner == null || ui == null)
        {
            Debug.LogError("ClassSelectionManager is missing its PlayerSpawner or CombatUIManager reference.", this);
            enabled = false;
            return;
        }

        ui.ShowClassSelection(SelectClass);
    }

    private void SelectClass(int index)
    {
        if (_selectionLocked || index < 0 || index >= classes.Length)
            return;
        _selectionLocked = true;
        ui.LockClassSelection();
        StartCoroutine(CountdownAndSpawn(classes[index]));
    }

    private IEnumerator CountdownAndSpawn(ClassConfiguration configuration)
    {
        for (int remaining = countdownSeconds; remaining > 0; remaining--)
        {
            ui.SetCountdown(remaining);
            yield return new WaitForSecondsRealtime(1f);
        }

        ui.SetCountdown(0);
        Combatant player = playerSpawner.Spawn(configuration);
        if (player == null)
        {
            Debug.LogError("PlayerSpawner did not create a player.", this);
            yield break;
        }
        ui.ShowPlayerHud(player);
    }
}
