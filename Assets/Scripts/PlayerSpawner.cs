using UnityEngine;

public sealed class PlayerSpawner : MonoBehaviour
{
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private ThirdPersonCameraController cameraController;
    [SerializeField] private RuntimeAnimatorController animatorController;
    private Combatant _spawnedPlayer;

    public void Configure(Transform playerSpawnPoint, ThirdPersonCameraController thirdPersonCamera, RuntimeAnimatorController controller)
    {
        spawnPoint = playerSpawnPoint;
        cameraController = thirdPersonCamera;
        animatorController = controller;
    }

    public Combatant Spawn(ClassConfiguration configuration)
    {
        if (configuration == null)
        {
            Debug.LogError("Cannot spawn a player without a class configuration.", this);
            return null;
        }
        if (_spawnedPlayer != null)
            return _spawnedPlayer;

        Vector3 position = spawnPoint != null ? spawnPoint.position : Vector3.zero;
        Quaternion rotation = spawnPoint != null ? spawnPoint.rotation : Quaternion.identity;
        GameObject player = new GameObject("Player");
        player.transform.SetPositionAndRotation(position, rotation);

        CharacterController controller = player.AddComponent<CharacterController>();
        controller.height = 2f;
        controller.radius = 0.45f;
        controller.center = Vector3.up;
        controller.stepOffset = 0.3f;
        controller.slopeLimit = 45f;

        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        visual.name = "PlayerVisual";
        visual.transform.SetParent(player.transform, false);
        visual.transform.localPosition = Vector3.up;
        Collider visualCollider = visual.GetComponent<Collider>();
        if (visualCollider != null)
            Destroy(visualCollider);

        Animator animator = player.AddComponent<Animator>();
        animator.runtimeAnimatorController = animatorController;
        animator.applyRootMotion = false;

        player.AddComponent<PlayerSwordVisual>();
        player.AddComponent<PlayerKickVisual>();
        player.AddComponent<PlayerHealth>();
        player.AddComponent<ParrySystem>();
        player.AddComponent<DodgeSystem>();
        player.AddComponent<PlayerCombat>();
        Combatant combatant = player.AddComponent<Combatant>();
        player.AddComponent<PlayerController>();
        combatant.Initialize(configuration);
        _spawnedPlayer = combatant;

        if (cameraController == null && Camera.main != null)
            cameraController = Camera.main.GetComponent<ThirdPersonCameraController>();
        if (cameraController != null)
            cameraController.SetTarget(player.transform);

        CombatDummyAI[] dummies = FindObjectsByType<CombatDummyAI>(FindObjectsSortMode.None);
        for (int i = 0; i < dummies.Length; i++)
            dummies[i].SetTarget(combatant);

        return combatant;
    }
}
